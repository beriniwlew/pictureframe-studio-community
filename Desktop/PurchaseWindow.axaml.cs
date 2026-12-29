using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Data.Sqlite;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class PurchaseWindow : Window
{
    private readonly CopyJournal journal;
    private PurchaseReview? review;
    private PrintPurchase[] pending = [];
    private PrintPurchase? Selected => OpenOrders.SelectedIndex is int i && i >= 0 && i < pending.Length ? pending[i] : null;
    private Kind CurrentRun => (Kind)Run.SelectedIndex;
    private bool confirmingCancel;
    private CopyKey? received;

    public PurchaseWindow() : this(CopyJournal.Local()) { }
    public PurchaseWindow(CopyJournal journal)
    {
        this.journal = journal;
        InitializeComponent();
        Supplier.ItemsSource = PrintPurchase.Suppliers;
        Supplier.SelectedIndex = 0;
        Run.SelectedIndex = 0;
        Target.ItemsSource = Enumerable.Range(1, 10).ToArray();
        Target.SelectedIndex = 1;
        Run.SelectionChanged += (_, _) => { Number.Clear(); ShowTarget(); };
        Target.SelectionChanged += (_, _) => ShowTarget();
        OpenOrders.SelectionChanged += (_, _) => ClearReceipt();
        Actual.TextChanged += (_, _) => ShowVariance();
        Mark.TextChanged += (_, _) =>
        {
            ResetCancel();
            if (Selected is not PrintPurchase order || string.IsNullOrWhiteSpace(Mark.Text)) return;
            var matches = string.Equals(Mark.Text.Trim(), order.Fraction, StringComparison.OrdinalIgnoreCase);
            Notice(matches ? "Marking matches. Check the invoice amount before receiving." :
                "The marking does not match. Check the print and order.", !matches);
        };
        RefreshOrders.Click += (_, _) =>
        {
            var id = Selected?.Id;
            if (Refresh() && id.HasValue && !SelectOrder(id.Value))
                Notice("That order is no longer open. Check its history.", true);
        };
        Done.Click += (_, _) => Close(received);
        OpenPrint.Click += (_, _) => Close(received);
        Order.Click += (_, _) => Execute(() =>
        {
            if (!int.TryParse(Number.Text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int n))
                throw new InvalidOperationException("Enter only the number of the print.");
            return journal.Order(CurrentRun, n, (string)Supplier.SelectedItem!, Amount(Expected));
        });
        Receive.Click += (_, _) =>
        {
            if (Selected is PrintPurchase order)
                Execute(() => journal.Receive(order, Mark.Text ?? "", Amount(Actual)));
        };
        Cancel.Click += (_, _) =>
        {
            if (Selected is not PrintPurchase order) return;
            if (confirmingCancel) Execute(() => journal.CancelOrder(order));
            else
            {
                confirmingCancel = true;
                Cancel.Content = "Confirm cancel";
                Notice($"Cancel {order.Reference} for {order.Fraction}? Choose Confirm cancel or refresh to keep it.", true);
            }
        };
        Refresh();
    }

    private static decimal Amount(TextBox input) =>
        decimal.TryParse(input.Text?.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cost)
        && cost > 0 && OrderCheck.ValidMoney(cost) ? cost : 0;

    private void Notice(string text, bool warning = false)
    {
        Message.Text = text;
        Message.Foreground = Brush.Parse(warning ? "#923A24" : "#115748");
    }

    private void ResetCancel()
    {
        confirmingCancel = false;
        Cancel.Content = "Cancel order";
    }

    private void ClearReceipt()
    {
        Actual.Clear();
        Mark.Clear();
        Mark.IsEnabled = Actual.IsEnabled = Receive.IsEnabled = Cancel.IsEnabled = Selected != null;
        ShowVariance();
    }

    private void ShowVariance()
    {
        ResetCancel();
        var cost = Amount(Actual);
        Variance.Text = Selected == null ? "" : cost == 0 ? $"Expected {Usd(Selected.Expected)} · Enter the invoice amount." :
            cost == Selected.Expected ? "Invoice matches expected cost." :
            $"{Usd(Math.Abs(cost - Selected.Expected))} {(cost > Selected.Expected ? "above" : "below")} expected. Verify before receiving.";
    }

    private void ShowTarget()
    {
        if (review == null) return;
        var tally = review.Review(CurrentRun, Target.SelectedIndex + 1);
        OrderRun.Text = CurrentRun == Kind.Numbered ? "Numbered print · 1 to 60" : "Artist’s proof · 1 to 10";
        Counts.Text = $"{tally.Available} available     ·     {tally.PendingCheck} awaiting a check     ·     {tally.Ordered} on order";
        Advice.Text = tally.Shortfall > 0 ? $"Review ordering {tally.Shortfall} more" :
            tally.Available >= Target.SelectedIndex + 1 ? "Target met" : "Check pending stock first";
    }

    private void Execute(Func<PrintPurchase> change)
    {
        PrintPurchase order;
        try { order = change(); }
        catch (InvalidOperationException e) { ResetCancel(); Notice(e.Message, true); return; }
        catch (Exception e) when (StorageError(e)) { Block(); return; }
        if (order.Status == PurchaseStatus.OnOrder) { Number.Clear(); Expected.Clear(); }
        if (!Refresh()) return;
        if (order.Status == PurchaseStatus.Received)
        {
            received = order.Key;
            OpenPrint.Content = $"Check {order.Key.Label}";
            OpenPrint.IsVisible = true;
            Notice($"Received {order.Fraction} at {Usd(order.Actual!.Value)}. Check the label, location and condition next.");
        }
        else Notice($"{order.Reference} · {order.Fraction} {(order.Status == PurchaseStatus.Canceled ? "canceled" : "on order")}.");
    }

    private static bool StorageError(Exception e) => e is SqliteException or UnauthorizedAccessException
        or IOException or InvalidDataException or System.Text.Json.JsonException;
    private void Block()
    {
        Workspace.IsEnabled = OpenPrint.IsVisible = false;
        Notice("Purchase history unavailable. Refresh and check the records before trying again.", true);
    }

    public bool SelectOrder(long id)
    {
        OpenOrders.SelectedIndex = Array.FindIndex(pending, order => order.Id == id);
        return Selected != null;
    }

    private bool Refresh()
    {
        try { review = journal.ReviewPurchases(); }
        catch (Exception e) when (StorageError(e)) { Block(); return false; }
        Workspace.IsEnabled = true;
        ShowTarget();
        pending = review.Orders.Reverse().Where(p => p.Status == PurchaseStatus.OnOrder).ToArray();
        OpenOrders.ItemsSource = pending.Select(p => $"{p.Reference}   ·   {p.Fraction}   ·   {p.Supplier}").ToArray();
        OpenOrders.SelectedIndex = pending.Length == 0 ? -1 : 0;
        ClearReceipt();
        Rows.Children.Clear();
        if (review.Orders.Count == 0)
            Rows.Children.Add(new TextBlock { Text = "No orders yet. Try a numbered print such as 9/60." });
        foreach (var p in review.Orders.Reverse())
        {
            string status = p.Status switch
            {
                PurchaseStatus.Canceled => "Canceled",
                PurchaseStatus.OnOrder => "On order",
                _ => $"Received {p.Received:MMM d, yyyy} · {p.Key.Label} · Invoice {Usd(p.Actual!.Value)}"
            };
            Rows.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap,
                Text = $"{p.Reference}    {p.Fraction}    ·    {p.Supplier}    ·    Expected {Usd(p.Expected)}    /    {status}" });
        }
        Notice("The target is a practice setting for this window. Ordering never makes a print available.");
        return true;
    }
}
