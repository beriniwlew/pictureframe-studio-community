using Avalonia.Controls;
using Avalonia.Media;
using static PictureFrame.CopyAction;

namespace PictureFrame;

public partial class HoldPractice : Window
{
    private GalleryPrint[] Prints = [.. GalleryPrint.Samples];

    private static readonly CopyAction[] Problems = [ReportMissing, ReportWrongLabel, ReportDamage];

    private static readonly CopyKey[] InitialKeys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
    private static CopyLedger Start() => new(InitialKeys);
    private CopyLedger ledger = Start();
    private CopyKey Selected => Prints[Labels.SelectedIndex].Key;
    private readonly CopyJournal? journal;
    private IReadOnlyList<Interest> interests = [];
    private bool unavailable;
    private bool Stale => unavailable || Offline.IsChecked == true;

    public HoldPractice() : this(false) { }

    public HoldPractice(bool offline, CopyJournal? journal = null, PracticeBook? materials = null)
    {
        this.journal = journal;
        book = materials ?? new PracticeBook(PracticeBook.LocalFolder);
        InitializeComponent();
        Preview.Child = new Landscape(1);
        Labels.ItemsSource = Prints.Select(p => $"{p.Fraction}    ·    {p.Key.Label}").ToArray();
        Labels.SelectedIndex = 0;
        Offline.IsChecked = offline;
        Reason.ItemsSource = Problems.Select(Describe).ToArray();
        Reason.SelectionChanged += (_, _) => Report.IsEnabled = !Stale && Reason.SelectedIndex >= 0;
        Report.Click += (_, _) =>
        {
            if (Reason.SelectedIndex >= 0) Try(Problems[Reason.SelectedIndex]);
        };
        ResolveIssue.Click += (_, _) => Try(Resolve);
        Review.Click += (_, _) =>
        {
            for (int i = 1; i < Prints.Length; i++)
            {
                var index = (Labels.SelectedIndex + i) % Prints.Length;
                if (!ledger.Read(Prints[index].Key).NeedsReview) continue;
                Labels.SelectedIndex = index;
                break;
            }
        };
        Labels.SelectionChanged += (_, _) => Refresh();
        Offline.IsCheckedChanged += (_, _) => Reload();
        Verify.Click += (_, _) => Try(CopyAction.Verify);
        Phone.Click += (_, _) => Try(PhoneHold);
        Counter.Click += (_, _) => Try(CounterHold);
        Collectors.IsVisible = Purchasing.IsVisible = journal != null;
        Collectors.Click += async (_, _) =>
        {
            if (journal == null || Stale) return;
            var chosen = await new CollectorsWindow(journal, Prints[Labels.SelectedIndex]).ShowDialog<CopyKey?>(this);
            Reload();
            if (Stale || chosen == null) return;
            int index = Array.FindIndex(Prints, p => p.Key == chosen);
            if (index >= 0) Labels.SelectedIndex = index;
        };
        Purchasing.Click += async (_, _) =>
        {
            if (journal == null || Stale) return;
            var received = await new PurchaseWindow(journal).ShowDialog<CopyKey?>(this);
            Reload();
            if (Stale || received == null) return;
            int index = Array.FindIndex(Prints, p => p.Key == received);
            if (index >= 0) Labels.SelectedIndex = index;
        };
        SetupTransfers();
        SetupFraming();
        CancelHold.Click += (_, _) => Try(Cancel);
        Sell.Click += async (_, _) =>
        {
            if (journal == null) Try(CopyAction.Sell);
            else await ReviewFigures(true);
        };
        Finances.Click += async (_, _) => await ReviewFigures(false);
        Profitability.Click += async (_, _) =>
        {
            if (journal == null || Stale) return;
            Reload();
            if (Stale) return;
            var key = await new ProfitWindow(ledger).ShowDialog<CopyKey?>(this);
            if (key == null || Stale) return;
            Labels.SelectedIndex = Array.FindIndex(Prints, p => p.Key == key);
            await ReviewFigures(false);
        };
        ReturnBuyer.Click += (_, _) => Try(BuyerReturn);
        Restart.Click += (_, _) =>
        {
            if (journal != null) { Reload(); return; }
            ledger = Start();
            Labels.SelectedIndex = 0;
            Refresh();
        };
        Exit.Click += (_, _) => Close();
        if (journal != null)
        {
            Title = "PictureFrame Studio · Saved copy practice";
            Storage.Text = "Practice saved on this computer. Refresh to see other windows’ changes.";
            Restart.Content = "Refresh";
            Exit.Content = "Close";
        }
        Reload();
    }

    public Task OpenHistory() => ReviewFigures(false);

    private async Task ReviewFigures(bool selling)
    {
        if (journal == null || Stale) return;
        var print = Prints[Labels.SelectedIndex];
        var previous = ledger.History(print.Key);
        Reload();
        if (Stale) return;
        if (!previous.SequenceEqual(ledger.History(print.Key)))
        {
            Refresh(Outcome.Changed);
            return;
        }
        var state = ledger.Read(print.Key);
        if (selling && !state.Allows(CopyAction.Sell)) return;
        var dialog = new PrintFinanceWindow(print, state, previous, selling);
        var figures = await dialog.ShowDialog<PrintFinance?>(this);
        if (figures == null || Stale || Selected != print.Key) return;
        if (!previous.SequenceEqual(ledger.History(print.Key))) { Refresh(Outcome.Changed); return; }
        Update(selling ? CopyAction.Sell : RecordFigures, figures: figures);
    }

    private void ShowFinances(CopyState copy)
    {
        FinancePanel.IsVisible = journal != null && !unavailable;
        if (!FinancePanel.IsVisible) return;
        Finances.IsEnabled = Profitability.IsEnabled = !Stale;
        Sell.Content = "Review sale…";
        ReturnBuyer.Content = copy.Figures?.Sale is decimal price
            ? $"Return and reverse {MaterialsWindow.Usd(price)}" : "Receive buyer return";
        var figures = copy.Figures;
        FinanceSummary.Text = copy.NeedsFrameCosts && figures != null ? "Framing started · Review the earlier costs" : figures == null
            ? copy.Commitment == Claim.Sold ? "Earlier sale · Price unknown" :
                $"Sample acquisition {MaterialsWindow.Usd(Prints[Labels.SelectedIndex].Acquisition)} · Costs unconfirmed"
            : $"Cost {MaterialsWindow.Usd(figures.Cost)}" + (figures.Sale is decimal sale
                ? $"   ·   Sold {MaterialsWindow.Usd(sale)}   ·   " + (figures.Profit < 0
                    ? $"Direct loss {MaterialsWindow.Usd(-figures.Profit.Value)}"
                    : $"Direct profit {MaterialsWindow.Usd(figures.Profit!.Value)}")
                : "   ·   Awaiting sale");
    }

    public bool SelectCopy(CopyKey key)
    {
        int index = Array.FindIndex(Prints, p => p.Key == key);
        if (Stale || index < 0) return false;
        Labels.SelectedIndex = index;
        return true;
    }

    private void Reload() => Update(null);

    private void Try(CopyAction action, Place? destination = null, string? scan = null)
    {
        if (!Stale) Update(action, destination, scan);
    }

    private void Update(CopyAction? action, Place? destination = null, string? scan = null, GalleryFrame? frame = null,
        PrintFinance? figures = null)
    {
        Outcome? result = null;
        try
        {
            if (journal != null)
            {
                if (action is CopyAction change)
                    (ledger, result) = journal.Apply(InitialKeys, ledger, Selected, change, destination, scan, frame, figures);
                if (action == null || action == CopyAction.Sell)
                {
                    var book = journal.Collectors();
                    ledger = book.Stock.Ledger;
                    interests = book.Interests;
                }
                if (!ledger.Prints.SequenceEqual(Prints))
                {
                    var previous = Selected;
                    Prints = [.. ledger.Prints];
                    Labels.ItemsSource = Prints.Select(p => $"{p.Fraction}    ·    {p.Key.Label}").ToArray();
                    Labels.SelectedIndex = Math.Max(0, Array.FindIndex(Prints, p => p.Key == previous));
                }
                unavailable = false;
            }
            else if (action.HasValue)
                result = ledger.TryApply(Selected, action.Value, Stale, destination, scan);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or
            InvalidDataException or Microsoft.Data.Sqlite.SqliteException or System.Text.Json.JsonException)
        {
            unavailable = true;
        }
        Refresh(result);
    }

    private void Refresh(Outcome? result = null)
    {
        if (Labels.SelectedIndex < 0) return;
        var copy = ledger.Read(Selected);
        Status.Text = Stale ? "Unverified" : copy.Availability;
        Status.Foreground = Brush.Parse(!Stale && copy.CanOffer ? "#106250" : "#884712");
        Location.Text = NameOf(copy.Location);
        ShowTransfer(copy);
        Commitment.Text = copy.Commitment switch
        {
            Claim.Phone => "Phone hold",
            Claim.Counter => "Counter hold",
            Claim.Sold => "Sold",
            _ => "None"
        };
        if (Collector.Find(copy.CollectorId) is Collector holder)
            Commitment.Text += $" · {holder.Alias}";
        int requests = interests.Count(i => i.Item == Prints[Labels.SelectedIndex].Fraction);
        Collectors.Content = requests == 0 || Stale ? "Collectors" : $"Collectors · {requests} request{(requests == 1 ? "" : "s")}";
        Collectors.IsEnabled = !Stale;
        Checked.Text = copy.Check switch
        {
            Inspection.Missing => "Not found",
            Inspection.WrongLabel => "Label mismatch",
            Inspection.Damaged => "Damage found",
            Inspection.Recheck => "Recheck needed",
            _ when Stale => "Recheck online",
            Inspection.Passed => "Confirmed",
            _ when copy.InTransit => "After arrival",
            _ when !copy.OnSite => "On return",
            _ => "Needed"
        };

        // Never carry a draft reason across copies or across a connectivity change.
        Reason.SelectedIndex = -1;
        Report.IsEnabled = false;
        ReportRow.IsVisible = copy.Allows(ReportMissing);
        Reason.IsEnabled = !Stale;
        ResolveIssue.IsVisible = copy.HasProblem;
        ResolveIssue.IsEnabled = !Stale;
        var pending = Prints.Count(p => ledger.Read(p.Key).NeedsReview);
        ReviewHere.IsVisible = pending == 1 && copy.NeedsReview;
        Review.IsVisible = pending > 0 && !ReviewHere.IsVisible;
        Review.Content = pending == 1 ? "Review 1 copy" : $"Review {pending} copies";

        // Leave rival requests enabled to demonstrate rejection without changing a hold.
        Phone.IsEnabled = Counter.IsEnabled = !Stale;
        Verify.IsEnabled = !Stale && copy.Allows(CopyAction.Verify);
        ReturnBuyer.IsVisible = copy.Allows(BuyerReturn);
        ReturnBuyer.IsEnabled = !Stale;
        CancelHold.IsEnabled = !Stale && copy.Allows(Cancel);
        Sell.IsEnabled = !Stale && copy.Allows(CopyAction.Sell);

        var blocked = result is Outcome.Changed or Outcome.AlreadyClaimed or Outcome.CheckFirst or Outcome.LabelMismatch or Outcome.InvalidStep;
        Advice.Background = Brush.Parse(Stale || blocked || copy.NeedsReview ? "#FCE8BC" : "#E1EEE8");
        Hint.Text = unavailable ? "Saved history unavailable. Do not promise this copy. Check storage and refresh." :
            result == Outcome.Changed ? "This copy changed in another window. Your request was skipped. Review the updated history." :
            Stale ? "Offline · These are saved details. Reconnect before making a new promise." :
            result == Outcome.LabelMismatch ? $"Wrong label. {Selected.Label} is still in transit. Check the physical label before receiving it." :
            blocked ? $"Request refused for {Selected.Label}. " + Explain(copy) : Explain(copy);

        Purchasing.IsEnabled = !Stale;
        ShowFinances(copy);
        ShowFrame(copy, result);
        HistoryTitle.Text = $"Copy history   /   {Selected.Label}";
        HistoryScroll.Offset = default;
        History.Children.Clear();
        if (unavailable)
        {
            Location.Text = Commitment.Text = Checked.Text = Route.Text = "Unknown";
            return;
        }
        var events = ledger.History(Selected);
        for (int i = 0; i < events.Length; i++)
        {
            var entry = events[i];
            History.Children.Add(new TextBlock
            {
                Text = $"{entry.RecordedAt.ToLocalTime():MMM d yyyy HH:mm:ss}    {EventText(entry)}",
                TextWrapping = TextWrapping.Wrap
            });
        }
        var print = Prints[Labels.SelectedIndex];
        History.Children.Add(new TextBlock
        {
            Text = print.PurchaseSource == null ? "On file  ·  Gallery  ·  Physical check pending" :
                $"Received · {print.PurchaseSource} · {MaterialsWindow.Usd(print.Acquisition)}",
            TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#52686B")
        });
    }

    private static string Explain(CopyState copy) => copy switch
    {
        { InTransit: true } =>
            "The destination is pending. Confirm arrival only when the label on the print matches the expected copy.",
        { Location: Place.TravelingShow } =>
            "This print is at the show. Send it back to the gallery and confirm receipt before offering it here.",
        { Check: Inspection.Missing } =>
            "The last location is only a lead. Find this exact print before resolving the flag. Canceling a hold will not clear it.",
        { Check: Inspection.WrongLabel } =>
            "Stop and compare the item ID, edition and proof markings. Keep the other copy separate until the mismatch is resolved.",
        { Check: Inspection.Damaged } =>
            "Set the piece aside for a condition review. An existing hold stays in place until separately canceled.",
        { Check: Inspection.Recheck } =>
            "Resolution alone does not clear this copy. Confirm its label, location and condition again, or flag the remaining problem.",
        { Commitment: Claim.Sold } => "The buyer took this copy. Try receiving it back. A return still needs inspection.",
        { Location: Place.Workshop, Commitment: Claim.None } =>
            "The hold was canceled, but the print is still at the workshop. Send it back and confirm arrival before inspection.",
        { Location: Place.Workshop } => "The hold traveled with the print. Cancel it while the print is away, or send the finished piece back.",
        { Checked: false, Commitment: Claim.Phone or Claim.Counter } =>
            "The original hold still applies. Check the piece before handing it to the buyer.",
        { Commitment: Claim.Phone or Claim.Counter } =>
            "This copy is spoken for. Try a second hold, send it to the workshop or complete the original sale.",
        { Checked: false } =>
            "A record alone cannot confirm availability. Check the exact label, location and condition before promising this copy.",
        _ => "Choose a destination to move this copy, or place a hold to send it to the workshop."
    };

    private static string Describe(CopyAction action) => action switch
    {
        RecordFigures => "Financial record saved",
        StartFrame => "Gallery work order started",
        FinishFrame => "Ready for inspection",
        RejectFrame => "Inspection failed · Rework needed",
        PassFrame => "Framing inspection passed",
        ReportMissing => "Print not found",
        ReportWrongLabel => "Label mismatch",
        ReportDamage => "Damage found",
        Resolve => "Issue resolved",
        CopyAction.Verify => "Physical check passed",
        PhoneHold => "Phone hold placed",
        CounterHold => "Counter hold placed",
        Cancel => "Hold canceled",
        BuyerReturn => "Buyer return received",
        CopyAction.Sell => "Handed to buyer",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };
}
