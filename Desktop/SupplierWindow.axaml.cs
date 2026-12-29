using Avalonia.Controls;
using Microsoft.Data.Sqlite;
using System.Globalization;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class SupplierWindow : Window
{
    private readonly PracticeBook book;
    private readonly SupplierCatalog catalog;
    private readonly StockItem? target;
    private string? reviewed;
    public string? ChangedKey { get; private set; }

    public SupplierWindow() : this(new PracticeBook(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PictureFrameStudio", "PracticeMaterials"))) { }
    private SupplierWindow(PracticeBook book) : this(book, book.Read(), null, DateTime.Today) { }

    public SupplierWindow(PracticeBook book, SupplierCatalog catalog, StockItem? target, DateTime day)
    {
        InitializeComponent();
        this.book = book;
        this.catalog = catalog;
        this.target = target;
        Day.SelectedDate = day;
        Source.ItemsSource = catalog.Items.Select(i => i.Supplier).Distinct().ToArray();
        Source.SelectedItem = target?.Supplier ?? catalog.Items[0].Supplier;
        Supplier.Text = target?.Supplier;
        Target.Text = target == null ? "No material selected" : $"{target.Supplier}   /   {target.Code}    {target.Name}";
        Kind.ItemsSource = Enum.GetValues<StockKind>();
        Kind.SelectedItem = StockKind.Standard;
        Mode.SelectionChanged += (_, _) => Sync();
        Kind.SelectionChanged += (_, _) =>
        {
            Wide.Text = Kind.SelectedItem is StockKind.Moulding ? "2" : "32";
            Sync();
        };
        Source.SelectionChanged += (_, _) => { Paste.Text = ""; Reset(); };
        Day.SelectedDateChanged += (_, _) => Reset();
        foreach (var field in new[] { Supplier, Code, Product, Price, Wide, High, Paste })
            field.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Reset(); };
        Example.Click += (_, _) =>
        {
            Source.SelectedItem = "Alder Paper";
            Paste.Text = "I-01,sheet,USD,18.00\nIS-01,sheet,USD,46.00";
        };
        Preview.Click += (_, _) => Check(false);
        Commit.Click += (_, _) => Check(true);
        Cancel.Click += (_, _) => Close();
        Sync();
    }

    private void Sync()
    {
        Batch.IsVisible = Mode.SelectedIndex == 0;
        NewItem.IsVisible = Mode.SelectedIndex == 1;
        Lifecycle.IsVisible = Mode.SelectedIndex == 2;
        var kind = (StockKind)Kind.SelectedItem!;
        WidthField.IsVisible = kind != StockKind.Hardware;
        HeightField.IsVisible = kind is not (StockKind.Moulding or StockKind.Hardware);
        WidthLabel.Text = kind == StockKind.Moulding ? "Face width (in)" : "Width (in)";
        CostLabel.Text = kind switch { StockKind.Hardware => "USD per kit", StockKind.Moulding => "USD per ft", _ => "USD per sheet" };
        Reset();
    }

    private void Reset()
    {
        reviewed = null;
        Commit.IsEnabled = false;
        Review.Text = "Review the date, products and costs before saving. No changes yet.";
    }

    private StockItem NewStock()
    {
        if (!decimal.TryParse(Price.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cost))
            throw new InvalidDataException("Enter a cost in USD.");
        var kind = (StockKind)Kind.SelectedItem!;
        int.TryParse(Wide.Text, out var width);
        int.TryParse(High.Text, out var height);
        return catalog.ValidateNew(new(kind, Supplier.Text?.Trim() ?? "", Code.Text?.Trim() ?? "",
            Product.Text?.Trim() ?? "", cost, HeightField.IsVisible ? width : 0, HeightField.IsVisible ? height : 0,
            kind == StockKind.Moulding ? CounterEstimate.Inches(Wide.Text) ?? 0 : 0));
    }

    private void Check(bool save)
    {
        try
        {
            if (Day.SelectedDate == null) throw new InvalidDataException("Select the effective date.");
            var date = DateOnly.FromDateTime(Day.SelectedDate.Value);
            string summary = $"Effective {date:MMM d, yyyy}\n";
            Action apply;
            string? key = null;
            if (Mode.SelectedIndex == 0)
            {
                var source = (string)Source.SelectedItem!;
                var text = Paste.Text ?? "";
                var prices = catalog.Preview(source, date, text);
                summary += $"{source}    ·    {prices.Count} rows\n" + string.Join("\n", prices.Select(p =>
                    $"{p.Item.Code}   {p.Item.Name}    {Usd(p.Previous)} → {Usd(p.Next)} / {p.Item.Unit}" +
                    (p.Review ? "    Check unusual cost" : "")));
                apply = () => book.Apply(source, date, text, catalog.Version);
            }
            else if (Mode.SelectedIndex == 1)
            {
                var item = NewStock();
                key = item.Key;
                summary += $"Add {key}    {item.Name}    {item.Kind}    {item.Size}    {Usd(item.Initial)} / {item.Unit}";
                apply = () => book.Add(item, date, catalog.Version);
            }
            else
            {
                if (target == null || catalog.Events.Any(e => e.Key == target.Key && e.Day >= date))
                    throw new InvalidDataException("Select an item and choose a date after its last status change.");
                bool restore = !catalog.Active(target, date);
                summary += $"{(restore ? "Restore" : "Discontinue")} {target.Key}    {target.Name}";
                apply = () => book.Status(target, date, restore, catalog.Version);
            }
            if (save && reviewed == summary)
            {
                apply();
                ChangedKey = key;
                Close(true);
                return;
            }
            Review.Text = reviewed = summary;
            Commit.IsEnabled = true;
        }
        catch (Exception e) when (e is InvalidDataException or IOException or SqliteException or UnauthorizedAccessException)
        {
            Reset();
            Review.Text = e is InvalidDataException ? e.Message : "Save failed. Reopen the catalog and check the history.";
        }
    }
}
