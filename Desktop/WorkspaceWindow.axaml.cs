using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.Data.Sqlite;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class WorkspaceWindow : Window
{
    private enum Area { Home, Sales, Inventory, People, Buying, Production, Finance, Settings }
    private static readonly string[] Titles = ["Today", "Sales counter", "Artwork & inventory", "Customers",
        "Purchasing", "Framing & production", "Financial performance", "Settings & suppliers"];
    private static readonly string[] Hints = ["", "Design estimates, receive customer artwork and handle pickup.",
        "Saved gallery copies of Invented Sky by Eden Lake. Check the label before offering a print.",
        "Check the directory reference before opening a profile. Two people can share an alias.",
        "Order numbered prints and proofs. Check the marking and invoice before receipt.",
        "Customer tickets and gallery framing orders follow separate procedures.",
        "Gallery prints only. Missing figures are excluded from the totals.",
        "Local practice prices and materials. Check the source before using a cost."];
    private readonly CopyJournal journal;
    private readonly DraftFolder drafts;
    private readonly string materials;
    private Area area;
    private CollectorBook? book;
    private IReadOnlyList<WorkshopTicket> tickets = [];
    private readonly List<string> warnings = [];
    private bool jobsComplete;
    private bool editing;
    private Func<Task>? primaryAction;
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    private static readonly IBrush Ink = Brush.Parse("#14373C"), Muted = Brush.Parse("#516867"),
        Green = Brush.Parse("#17695F"), Gold = Brush.Parse("#F5D199");

    public WorkspaceWindow() : this(CopyJournal.Local(), DraftFolder.Local(), PracticeBook.LocalFolder) { }

    public WorkspaceWindow(CopyJournal journal, DraftFolder drafts, string materials)
    {
        this.journal = journal;
        this.drafts = drafts;
        this.materials = materials;
        InitializeComponent();
        Preview.Child = new Landscape(1);
        foreach (var section in Enum.GetValues<Area>())
        {
            var n = (int)section + 1;
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            panel.Children.Add(Label($"{n:00}", 12, Gold, true));
            panel.Children.Add(Label(Titles[n - 1], 13, Brushes.White, true));
            var button = new Button { Content = panel, Padding = new Thickness(11, 12),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
            button.Classes.Add("rail");
            ToolTip.SetTip(button, $"Ctrl+{n}   {Titles[n - 1]}");
            Avalonia.Automation.AutomationProperties.SetName(button, Titles[n - 1]);
            button.Click += (_, _) => Navigate(section);
            Nav.Children.Add(button);
        }
        Glossary.Click += async (_, _) => await Edit(() => new GlossaryWindow().ShowDialog(this));
        Guide.Click += async (_, _) => await Edit(() => new GuideWindow().ShowDialog(this));
        Primary.Click += async (_, _) => { if (primaryAction != null) await Edit(primaryAction); };
        ReloadButton.Click += (_, _) => Reload();
        Search.TextChanged += (_, _) => { profile = null; Body.Offset = default; Draw(); };
        Activated += (_, _) =>
        {
            if (!editing && !Warning.IsVisible) Reload();
        };
        AddHandler(KeyDownEvent, Shortcut, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Navigate(Area.Home);
    }

    private void Shortcut(object? sender, KeyEventArgs e)
    {
        if (editing) return;
        if (e.Key == Key.F5) Reload();
        else if (e.Key == Key.Escape && profile != null) BackToList();
        else if (e.Key == Key.Escape && Search.Text?.Length > 0) Search.Clear();
        else if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.F) { Search.Focus(); Search.SelectAll(); }
        else if (e.KeyModifiers == KeyModifiers.Control && e.Key is >= Key.D1 and <= Key.D8)
            Navigate((Area)(e.Key - Key.D1));
        else if (e.KeyModifiers == KeyModifiers.Control && e.Key is >= Key.NumPad1 and <= Key.NumPad8)
            Navigate((Area)(e.Key - Key.NumPad1));
        else return;
        e.Handled = true;
    }

    private void Navigate(Area section)
    {
        profile = null;
        area = section;
        Search.Clear();
        Body.Offset = default;
        for (int i = 0; i < Nav.Children.Count; i++)
            ((Button)Nav.Children[i]).Background = i == (int)area ? Brush.Parse("#2C575C") : Brushes.Transparent;
        Reload();
    }

    private static bool ReadError(Exception e) => e is IOException or InvalidDataException or UnauthorizedAccessException
        or SqliteException or System.Text.Json.JsonException or FormatException or OverflowException;

    private void Reload(string? notice = null)
    {
        var focused = Rows.Children.OfType<Button>().FirstOrDefault(b => b.IsFocused)?.Tag;
        warnings.Clear();
        if (notice != null) warnings.Add(notice);
        book = null;
        tickets = [];
        jobsComplete = false;
        try { book = journal.Collectors(); }
        catch (Exception e) when (ReadError(e)) { warnings.Add("Gallery records unavailable. Check the local files and refresh."); }
        try
        {
            tickets = drafts.Jobs.Workshop(out var errors);
            jobsComplete = errors.Count == 0;
            if (!jobsComplete) warnings.Add("Unreadable jobs · " + string.Join(", ", errors.Select(n => $"J-{n:D5}")));
        }
        catch (Exception e) when (ReadError(e)) { warnings.Add("Customer jobs unavailable. Check the local files and refresh."); }
        Warning.Text = string.Join("\n", warnings);
        Warning.IsVisible = warnings.Count > 0;
        StatusLine.Text = $"Ctrl+1–8   Sections      /      {(warnings.Count > 0 ? "Check warnings" : "Refreshed")}   {DateTime.Now:h:mm tt}";
        Draw();
        if (focused != null) Rows.Children.OfType<Button>().FirstOrDefault(b => Equals(b.Tag, focused))?.Focus();
    }

    private async Task Edit(Func<Task> action)
    {
        if (editing) return;
        editing = true;
        string? error = null;
        try { await action(); }
        catch (Exception e) when (ReadError(e)) { error = "Could not open that record. Refresh and check your selection."; }
        finally { editing = false; Reload(error); }
    }

    private async Task Copy(CopyKey key, bool finance = false)
    {
        var editor = new HoldPractice(false, journal, new PracticeBook(materials));
        if (!editor.SelectCopy(key)) throw new InvalidDataException();
        if (finance) editor.Opened += async (_, _) => await editor.OpenHistory();
        await editor.ShowDialog(this);
    }

    private async Task Follow(Window picker)
    {
        if (await picker.ShowDialog<CopyKey?>(this) is CopyKey key) await Copy(key, picker is ProfitWindow);
    }

    private Task Purchase(long? id = null)
    {
        var picker = new PurchaseWindow(journal);
        if (id.HasValue && !picker.SelectOrder(id.Value)) throw new InvalidDataException();
        return Follow(picker);
    }

    private Task Estimate() => new CounterWindow(drafts, protectChanges: true).ShowDialog(this);
    private Task Jobs() => new JobsWindow(drafts).ShowDialog(this);
    private Task Workshop() => new WorkshopWindow(drafts.Jobs, null).ShowDialog(this);
    private Task Profit() => Follow(new ProfitWindow(journal.Collectors().Stock.Ledger));
    private Task Prices() => new PricingWindow(drafts, protectChanges: true).ShowDialog(this);
    private Task Materials() => new MaterialsWindow(materials).ShowDialog(this);

    private static TextBlock Label(string text, int size, IBrush color, bool bold = false) =>
        new() { Text = text, FontSize = size, Foreground = color, TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal };

    private static Button Tile(Control content, string name)
    {
        var b = new Button { Content = content, Tag = name, HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = Brushes.White,
            Padding = new Thickness(15, 12), BorderBrush = Brush.Parse("#DDE5E0") };
        b.Classes.Add("tile");
        Avalonia.Automation.AutomationProperties.SetName(b, name);
        return b;
    }

    private void Metric(string title, int? count, string caption, Area target)
    {
        var panel = new StackPanel { Spacing = 4 };
        var value = count?.ToString() ?? "—";
        panel.Children.Add(Label(title, 14, Ink, true));
        panel.Children.Add(Label(value, 28, Green, true));
        panel.Children.Add(Label(caption, 12, Muted));
        var b = Tile(panel, $"{title} {value} {caption}");
        b.Margin = new Thickness(5, 0);
        b.Click += (_, _) => Navigate(target);
        Totals.Children.Add(b);
    }

    private void Row(string title, string detail, Func<Task> open, string action = "›", StackPanel? host = null)
    {
        var grid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        var text = new StackPanel { Spacing = 4 };
        text.Children.Add(Label(title, 14, Ink, true));
        if (detail.Length > 0) text.Children.Add(Label(detail, 13, Muted));
        grid.Children.Add(text);
        var link = Label(action, action == "›" ? 19 : 12, Green, true);
        Grid.SetColumn(link, 1);
        grid.Children.Add(link);
        var b = Tile(grid, $"{title} {detail} {action}");
        if (host != null) b.Padding = new Thickness(10, 7);
        b.Click += async (_, _) => await Edit(open);
        (host ?? Rows).Children.Add(b);
    }

    private void Draw()
    {
        Rows.Children.Clear();
        Totals.Children.Clear();
        Marks.Children.Clear();
        if (profile != null)
        {
            ShowProfile(profile);
            return;
        }
        string query = Search.Text?.Trim() ?? "";
        bool finding = query.Length > 0;
        bool home = !finding && area == Area.Home;
        bool Matches(string text) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
        var ledger = book?.Stock.Ledger;
        var stock = ledger?.Prints.Select(p => (Print: p, State: ledger.Read(p.Key))).ToArray() ?? [];
        var orders = book?.Stock.Orders.Where(o => o.Status == PurchaseStatus.OnOrder).ToArray() ?? [];
        var open = tickets.Where(t => !t.Completed).ToArray();
        var held = stock.Where(x => x.State.Commitment is Claim.Phone or Claim.Counter).ToArray();
        var workshop = stock.Where(x => x.State.Location == Place.Workshop || x.State.Destination == Place.Workshop).ToArray();
        Heading.Text = finding ? "Search results" : Titles[(int)area];
        Subheading.Text = finding ? "Across saved records and open orders   ·   Esc to return" :
            home ? $"{DateTime.Today:dddd, MMMM d, yyyy}    /    Gallery and workshop" : Hints[(int)area];
        Totals.IsVisible = home;
        Spotlight.IsVisible = home && book != null;
        ListTitle.Text = finding ? "Matching records" : area switch
        {
            Area.Home => "Work queue", Area.Sales => "Counter & pickup", Area.Inventory => "Saved prints",
            Area.People => "Customers & collectors", Area.Buying => "Open orders", Area.Production => "Work in progress",
            Area.Finance => "Print performance", _ => "Practice settings"
        };
        (string label, Func<Task> run) command = area switch
        {
            Area.Sales => ("Open jobs", Jobs), Area.Buying => ("Manage orders", () => Purchase()),
            Area.Production => ("Open workshop", Workshop), Area.Finance => ("Profit report", Profit),
            Area.Settings => ("Material costs", Materials), _ => ("+  New estimate", Estimate)
        };
        Primary.IsVisible = !finding && (book != null || area is not (Area.Buying or Area.Finance));
        Primary.Content = command.label;
        primaryAction = command.run;
        if (home)
        {
            Metric("Saved prints", book == null ? null : stock.Length,
                book == null ? "Unavailable" : $"{stock.Count(x => x.State.CanOffer)} available", Area.Inventory);
            Metric("Print holds", book == null ? null : held.Length, "See inventory", Area.Inventory);
            Metric("Open orders", book == null ? null : orders.Length, "Purchasing", Area.Buying);
            Metric("Customer jobs", jobsComplete ? open.Length : null, jobsComplete ? $"{open.Count(t => t.PickupReady)} for pickup" : "Incomplete", Area.Production);
            foreach (var (print, state) in stock.Take(3))
                Row(print.Fraction, "", () => Copy(print.Key), state.Availability, Marks);
            if (stock.Length > 3)
            {
                var all = Tile(Label($"View all {stock.Length} prints  →", 13, Green, true), "View all prints");
                all.Click += (_, _) => Navigate(Area.Inventory);
                Marks.Children.Add(all);
            }
        }
        if (finding || area == Area.People) DirectoryRows(query);
        if (!finding && area == Area.Sales)
            Row("Design a frame", "Start an estimate or reopen a saved design.", Estimate);
        if (finding || area is Area.Home or Area.Sales or Area.Production)
            foreach (var t in (finding ? tickets : open).OrderBy(Priority))
                if (Matches($"{t.Job.Ticket} {t.Job.Tag} {t.Job.Request.CustomerLabel} {t.Job.Request.Piece} {t.Status}")) TicketRow(t);

        if (book != null && (finding || area is Area.Home or Area.Production or Area.Inventory or Area.Finance))
        {
            if (!finding && area == Area.Finance)
            {
                var total = new ProfitReport(stock.Select(x => ProfitRow.From(x.Print, ledger!)), Today).Total;
                var profit = total.Priced == 0 ? "No priced sales" : $"Profit   {Usd(total.Profit)}";
                Row(profit, $"{total.Priced} of {total.Sold} sales priced   ·   {total.Costed} of {total.Unsold} unsold copies costed", Profit, "Report");
            }
            var list = finding ? stock : area == Area.Production ? workshop : stock;
            foreach (var (p, s) in list.OrderByDescending(x => x.State.NeedsReview))
            {
                var who = Collector.Find(s.CollectorId)?.Alias;
                var waiting = book.Waiting(p.Fraction).ToArray();
                if (home && (s.Commitment == Claim.Sold ||
                    !(s.NeedsReview || s.InTransit || s.Allows(CopyAction.Verify) || s.Location == Place.Workshop ||
                      s.Commitment is Claim.Phone or Claim.Counter || s.CanOffer && waiting.Length > 0))) continue;
                var title = $"Invented Sky   ·   {p.Fraction}";
                if (!Matches($"Invented Sky Eden Lake {p.Fraction} {p.Key.Label} {who} {p.PurchaseSource} {s.Frame?.Print.Order}")) continue;
                var info = $"Gallery   ·   {p.Key.Label}   ·   {s.Availability}";
                if (who != null) info += $"   ·   {who}";
                if (waiting.Length > 0) info += $"   ·   Requests {waiting.Length}";
                if (s.Frame != null) info += $"   ·   {p.Order}   ·   {s.Frame.Stage}";
                if (!finding && area == Area.Finance)
                {
                    var row = ProfitRow.From(p, ledger!);
                    info = $"{p.Key.Label}   ·   {row.Status}   ·   " + (row.Figures == null ? "Costs pending" :
                        row.Sold ? row.Figures.Profit is decimal amount ? $"Direct profit {Usd(amount)}" : "Price missing" :
                        $"Direct cost {Usd(row.Figures.Cost)}");
                    Row(title, info, () => Copy(p.Key, true), "History");
                }
                else Row(title, info, () => Copy(p.Key), s.NeedsReview ? "Review" :
                    s.Allows(CopyAction.Verify) ? "Check print" : s.InTransit ? "Arrival" : "Open");
            }
        }
        if (finding || area is Area.Buying or Area.Home)
            foreach (var o in orders)
                if (Matches($"{o.Reference} {o.Supplier} {o.Fraction} Invented Sky"))
                    Row($"{o.Reference}   ·   Invented Sky   ·   {o.Fraction}", $"{o.Supplier}   ·   On order", () => Purchase(o.Id), "Review");
        if (!finding && area == Area.Inventory)
            Row("Explore the sample catalog", "Separate examples. Practice holds here disappear on close.", () => new Explorer(new Demo(), drafts).ShowDialog(this));
        if (!finding && area == Area.Settings)
        {
            Row("Materials & suppliers", "Review practice material costs and supplier changes.", Materials);
            Row("Retail pricing", "Review labor rates, markup and additional charges.", Prices);
        }
        if (Rows.Children.Count == 0)
            Rows.Children.Add(Label(warnings.Count > 0 ? "Some records could not be checked." : finding ?
                "No matches. Try a label like SK-701 or a ticket number." : area == Area.Buying ?
                "No open orders. Choose Manage orders to start one." : "No outstanding work here.", 15, Muted));
    }

    private static int Priority(WorkshopTicket t) => t.Completed ? 6 : t.Job.Request.Promised < Today ? 0 :
        t.Short || t.Disputed || t.OpenRework != null || t.NeedsResume || t.Intake.State.Condition == IntakeCondition.Concern ? 1 : t.AwaitingInspection ? 2 :
        t.AwaitingTransfer ? 3 : t.PickupReady ? 4 : 5;

    private void TicketRow(WorkshopTicket t)
    {
        bool counter = t.Completed || t.PickupReady || t.AwaitingTransfer || !t.Intake.State.ChecksMet;
        var due = t.Job.Request.Promised;
        string when = t.Completed ? "Closed" : due == Today ? "Due today" :
            due < Today ? $"Overdue {due:MMM d}" : $"Due {due:MMM d}";
        Row($"{t.Job.Ticket}   ·   {t.Job.Request.Piece}", $"{t.Job.Request.CustomerLabel}   ·   {when}   ·   {t.Status}",
            () => counter ? new JobsWindow(drafts, selected: t.Job.Number).ShowDialog(this)
                : new WorkshopWindow(drafts.Jobs, t.Job.Number).ShowDialog(this), counter ? "Jobs" : "Workshop");
    }
}
