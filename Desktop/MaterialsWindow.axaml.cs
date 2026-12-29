using Avalonia.Controls;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace PictureFrame;

public sealed record MaterialLine(StockRow Row, bool Active)
{
    public string Title => $"{Row.Item.Name}    ·    {Row.Item.Code}";
    public string Detail => $"{Row.Item.Supplier}    /    {Row.Item.Kind}    /    {Row.Item.Size}";
    public string Price => !Active ? "Discontinued" : $"{MaterialsWindow.Usd(Row.Cost)} / {Row.Item.Unit}";
}

public partial class MaterialsWindow : Window
{
    private readonly PracticeBook book;
    private SupplierCatalog catalog = new([], [], []);
    private List<CostChange> changes => catalog.Changes;
    private readonly Dictionary<StockKind, StockItem> chosen = PracticeBook.Samples.ToDictionary(i => i.Kind);
    private StockRow[] rows = [];
    private string? snapshot;
    private bool loaded;
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    public static string Usd(decimal amount) => amount.ToString("C2", Us);

    public MaterialsWindow() : this(PracticeBook.LocalFolder) { }

    public MaterialsWindow(string directory)
    {
        InitializeComponent();
        book = new(directory);
        AsOf.SelectedDate = Effective.SelectedDate = DateTime.Today;
        Search.TextChanged += (_, _) => Refresh();
        AsOf.SelectedDateChanged += (_, _) => Refresh();
        ItemsList.SelectionChanged += (_, _) => SelectItem();
        foreach (var box in new[] { OpeningW, OpeningH, Waste }) box.TextChanged += (_, _) => Calculate();
        Whole.IsCheckedChanged += (_, _) => Calculate();
        Record.Click += (_, _) => Guard(SaveCost);
        Freeze.Click += (_, _) => Guard(() =>
        {
            Calculate();
            if (snapshot == null) return;
            book.Save(snapshot, catalog.Version);
            Result.Text = "Saved a fixed copy. Open Saved comparisons to review it.";
        });
        Saved.Click += (_, _) => Guard(ShowSaved);
        UseItem.Click += (_, _) =>
        {
            if (ItemsList.SelectedItem is not MaterialLine { Active: true } line) return;
            chosen[line.Row.Item.Kind] = line.Row.Item;
            Calculate();
        };
        FileReview.Click += async (_, _) =>
        {
            var dialog = new PriceFileWindow(book, catalog);
            var saved = await dialog.ShowDialog<bool>(this);
            Guard(() =>
            {
                catalog = book.Read();
                if (saved) AsOf.SelectedDate = dialog.DateApplied;
                Refresh();
                if (saved) Notice.Text = "Saved changed costs. Viewing the file’s effective date.";
            });
        };
        Manage.Click += async (_, _) =>
        {
            var dialog = new SupplierWindow(book, catalog, (ItemsList.SelectedItem as MaterialLine)?.Row.Item,
                AsOf.SelectedDate ?? DateTime.Today);
            var saved = await dialog.ShowDialog<bool>(this);
            Guard(() =>
            {
                catalog = book.Read();
                if (saved) Search.Text = "";
                Refresh();
                if (!saved) return;
                if (dialog.ChangedKey != null)
                    ItemsList.SelectedItem = ItemsList.Items.OfType<MaterialLine>().FirstOrDefault(l => l.Row.Item.Key == dialog.ChangedKey)
                        ?? ItemsList.SelectedItem;
                Notice.Text = "Saved. Use View costs on to check the effective date.";
            });
        };
        Guard(() => { catalog = book.Read(); loaded = true; Refresh(); });
    }

    private void Guard(Action run)
    {
        try { run(); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or SqliteException or System.Text.Json.JsonException or ArgumentOutOfRangeException)
        {
            loaded = false;
            FileReview.IsEnabled = Manage.IsEnabled = UseItem.IsEnabled = Record.IsEnabled = Freeze.IsEnabled = false;
            Standard.Text = Suede.Text = "—";
            Difference.Text = Breakdown.Text = Result.Text = "";
            Notice.Text = "Could not verify the materials file. Reopen Materials and check the history.";
        }
    }

    private void Refresh()
    {
        if (!loaded) return;
        var previous = (ItemsList.SelectedItem as MaterialLine)?.Row.Item;
        var day = DateOnly.FromDateTime(AsOf.SelectedDate ?? DateTime.Today);
        rows = AsOf.SelectedDate is DateTime date ? catalog.Items.Where(i => catalog.Introduced(i) <= day).Select(i =>
            MaterialBook.AsOf(i, changes, DateOnly.FromDateTime(date))).ToArray() : [];
        var terms = (Search.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = rows.Select(r => new MaterialLine(r, catalog.Active(r.Item, day))).Where(line => terms.All(term =>
            (line.Title + " " + line.Detail).Replace(" × ", "x").Contains(term, StringComparison.OrdinalIgnoreCase))).ToList();
        ItemsList.ItemsSource = lines;
        ItemsList.SelectedItem = lines.Find(l => l.Row.Item == previous) ?? lines.FirstOrDefault();
        SelectItem();
        Calculate();
    }

    private void SelectItem()
    {
        Cost.Text = "";
        Notice.Text = "A new entry for the same date supersedes the earlier cost.";
        UseItem.IsEnabled = Record.IsEnabled = loaded && ItemsList.SelectedItem is MaterialLine { Active: true };
        if (ItemsList.SelectedItem is not MaterialLine line)
        {
            Selected.Text = rows.Length == 0 ? "Choose a comparison date" : "No matching materials";
            History.Text = Unit.Text = "";
            return;
        }
        var item = line.Row.Item;
        Selected.Text = $"{line.Title}    /    {item.Kind}";
        if (!line.Active) Notice.Text = "Unavailable on this date. Restore through Supplier changes.";
        Unit.Text = $"USD per {item.Unit}";
        History.Text = string.Join("\n", changes.Where(c => c.Key == item.Key)
            .Select(c => $"#{c.Number}    {c.Effective:MMM d, yyyy}    {Usd(c.Cost)}")
            .Append($"Starting cost    {Usd(item.Initial)}")
            .Concat(catalog.Events.Where(e => e.Key == item.Key).Select(e =>
                $"{e.Day:MMM d, yyyy}    {(e.Active ? "Active" : "Discontinued")}")));
    }

    private static bool Number(string? text, out decimal number) =>
        decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint, Us, out number);

    private void SaveCost()
    {
        if (!loaded || ItemsList.SelectedItem is not MaterialLine line) return;
        if (!Number(Cost.Text, out var cost) || !MaterialBook.ValidCost(cost) || Effective.SelectedDate is not DateTime day)
        {
            Notice.Text = "Enter a date and a cost from 0 to 9,999.99 with at most two decimal places.";
            return;
        }
        if (!catalog.Active(line.Row.Item, DateOnly.FromDateTime(day)))
        {
            Notice.Text = "This product is unavailable on the effective date.";
            return;
        }
        book.Record(line.Row.Item, DateOnly.FromDateTime(day), cost, changes.FirstOrDefault()?.Number ?? 0);
        catalog = book.Read();
        Refresh();
        Notice.Text = $"Saved {line.Row.Item.Code} at {Usd(cost)} from {day:MMM d, yyyy}. Check View costs on above.";
    }

    private void Calculate()
    {
        if (!loaded) return;
        Freeze.IsEnabled = false;
        snapshot = null;
        Standard.Text = Suede.Text = "—";
        Breakdown.Text = Result.Text = "";
        if (rows.Length == 0 || CounterEstimate.Inches(OpeningW.Text) is not decimal w ||
            CounterEstimate.Inches(OpeningH.Text) is not decimal h || !Number(Waste.Text, out var waste) || waste > 100)
        {
            Difference.Text = "Check the date, 1–60 inch opening and 0–100% waste.";
            return;
        }
        var selected = rows.Where(r => chosen[r.Item.Kind] == r.Item).ToArray();
        var day = DateOnly.FromDateTime(AsOf.SelectedDate!.Value);
        StandardLabel.Text = $"STANDARD    {chosen[StockKind.Standard].Key}";
        SuedeLabel.Text = $"SUEDE    {chosen[StockKind.Suede].Key}";
        var rail = chosen[StockKind.Moulding];
        Recipe.Text = $"One mat · 3 in border · {rail.Size}\n" +
            string.Join("   /   ", new[] { rail, chosen[StockKind.Glazing], chosen[StockKind.Backing], chosen[StockKind.Hardware] }
                .Select(i => $"{i.Name} {i.Code}"));
        var missing = chosen.Values.FirstOrDefault(i => !catalog.Active(i, day));
        if (missing != null)
        {
            Difference.Text = $"{missing.Key} unavailable. Select another {missing.Kind} product and choose Use in comparison.";
            return;
        }
        var whole = Whole.IsChecked == true;
        Comparison c;
        try { c = MaterialBook.Compare(selected, w, h, waste, whole); }
        catch (InvalidDataException e) { Difference.Text = e.Message; return; }
        Standard.Text = Usd(c.StandardTotal);
        Suede.Text = Usd(c.SuedeTotal);
        var delta = c.SuedeTotal - c.StandardTotal;
        Difference.Text = delta == 0 ? "Same material cost" :
            $"Suede costs {Usd(Math.Abs(delta))} {(delta > 0 ? "more" : "less")}";
        Breakdown.Text = $"{c.BlankWidth} × {c.BlankHeight} in blank    ·    {(whole ? "Whole sheets" : $"{c.Share * 100:0.##}% of standard mat sheet")}\n" +
            $"Moulding    {c.Feet:0.##} ft including waste    {Usd(c.Rail)}\n" +
            $"Glazing    {Usd(c.Glass)}     /     Backing    {Usd(c.Backing)}\nHardware    {Usd(c.Hardware)}\n" +
            $"Standard mat    {Usd(c.Standard)}     /     Suede mat    {Usd(c.Suede)}";
        snapshot = $"Practice costs on {AsOf.SelectedDate:MMM d, yyyy}    ·    Opening {w} × {h} in    ·    {waste}% waste\n" +
            $"3 in border · One mat · {(whole ? "Full sheets" : "Area allocation")}\n" +
            $"Standard {Standard.Text}    /    Suede {Suede.Text}\n{Breakdown.Text}\n\n" +
            string.Join("\n", selected.Select(r => $"{r.Item.Key}   {r.Item.Name}   {r.Item.Kind}   {r.Item.Size}   {Usd(r.Cost)}/{r.Item.Unit}   {r.Since}"));
        Freeze.IsEnabled = true;
    }

    private void ShowSaved()
    {
        var saved = book.Saved();
        var list = new StackPanel { Margin = new(22), Spacing = 18 };
        list.Children.Add(new TextBlock { Text = saved.Count == 0 ? "No comparisons saved yet." : "Fixed copies · Newest first", FontSize = 20 });
        foreach (var body in saved) list.Children.Add(new TextBlock { Text = body, LineHeight = 22,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        _ = new Window { Title = "Saved material comparisons", Width = 695, Height = 560,
            Content = new ScrollViewer { Content = list } }.ShowDialog(this);
    }
}
