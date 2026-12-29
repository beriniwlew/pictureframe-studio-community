using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Microsoft.Data.Sqlite;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class PriceFileWindow : Window
{
    private readonly PracticeBook book;
    private readonly SupplierCatalog catalog;
    private string? reviewed;
    public DateTime? DateApplied { get; private set; }

    public PriceFileWindow() : this(new PracticeBook(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PictureFrameStudio", "PracticeMaterials"))) { }
    private PriceFileWindow(PracticeBook book) : this(book, book.Read()) { }

    public PriceFileWindow(PracticeBook book, SupplierCatalog catalog)
    {
        InitializeComponent();
        this.book = book;
        this.catalog = catalog;
        Errors.Click += (_, _) => Example("price-mismatch.csv");
        Sample.Click += (_, _) => Example("price-sample.csv");
        OpenCsv.Click += async (_, _) => await Pick();
        Cancel.Click += (_, _) => Close(false);
        Checked.IsCheckedChanged += (_, _) => Apply.IsEnabled = reviewed != null && Checked.IsChecked == true;
        Apply.Click += (_, _) =>
        {
            if (reviewed == null || Checked.IsChecked != true) return;
            try
            {
                book.ApplyFile(reviewed, catalog.Version);
                Close(true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or SqliteException or InvalidDataException)
            {
                Reset("Could not save. Close the review and check the latest catalog before trying again.");
            }
        };
        Reset("Choose a sample or open a fictional CSV file. Nothing is saved until you confirm.");
        Example("price-mismatch.csv");
    }

    private void Reset(string message)
    {
        reviewed = null;
        DateApplied = null;
        Apply.IsEnabled = Checked.IsEnabled = false;
        Checked.IsChecked = false;
        Status.Text = message;
        Source.Text = "No file selected";
        Counts.Text = "";
        Rows.Children.Clear();
        Scroller.Offset = Vector.Zero;
    }

    private void Example(string name)
    {
        using var stream = typeof(PriceFileWindow).Assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        ShowFile(reader.ReadToEnd(), name);
    }

    private async Task Pick()
    {
        Reset("Choose a UTF-8 practice CSV.");
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                Title = "Open a fictional Studio price file", AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }]
            });
            if (files.Count == 0) return;
            using var file = files[0];
            await using var input = await file.OpenReadAsync();
            var bytes = new byte[65537];
            var size = await input.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false);
            if (size == bytes.Length) { Reset("Use a file up to 64 KiB."); return; }
            ShowFile(new UTF8Encoding(false, true).GetString(bytes, 0, size), file.Name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or DecoderFallbackException or NotSupportedException)
        {
            Reset("Cannot read this file. Choose a UTF-8 CSV using the Studio sample headings.");
        }
    }

    private void ShowFile(string input, string name)
    {
        Reset("");
        PriceFile file;
        try { file = PriceFile.Read(catalog, input); }
        catch (InvalidDataException e) { Reset(e.Message); return; }
        Source.Text = $"{file.Supplier}   /   {file.Effective:MMM d, yyyy}";
        Counts.Text = $"{file.Updates} proposed    {file.Lines.Count - file.Updates - file.Issues} unchanged    {file.Issues} blocked";
        Rows.Children.Add(new TextBlock { Text = name, FontSize = 12, Margin = new(0, 0, 0, 6) });
        foreach (var row in file.Lines)
        {
            var grid = new Grid { ColumnDefinitions = new("66,*,132,96,96,100"), Margin = new(0, 10, 18, 10) };
            void Cell(int column, string text, bool emphasis = false)
            {
                var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap,
                    FontWeight = emphasis ? FontWeight.SemiBold : FontWeight.Normal };
                Grid.SetColumn(block, column);
                grid.Children.Add(block);
            }
            Cell(0, row.Number.ToString());
            Cell(1, $"{row.Code}\n{row.Detail}");
            if (row.Price is { } p)
            {
                Cell(2, $"{row.Basis}\nUSD / {p.Item.Unit}");
                Cell(3, Usd(p.Previous));
                Cell(4, Usd(p.Next), true);
                Cell(5, row.Delta, true);
            }
            Rows.Children.Add(grid);
            if (row.Problem != null || row.Price?.Review == true)
                Rows.Children.Add(new TextBlock { Text = row.Problem ?? "Check this unusual price before saving.",
                    Foreground = Brush.Parse("#8C391B"), FontWeight = FontWeight.SemiBold, Margin = new(66,0,0,10) });
            Rows.Children.Add(new Border { Height = 1, Background = Brush.Parse("#DAE4DF") });
        }
        if (!file.CanApply)
        {
            Status.Text = file.Issues > 0 ? "File blocked. Correct all issues or choose Load sample. No costs saved." :
                "No changed costs to save.";
            return;
        }
        Status.Text = "Only changed costs will be saved. Existing comparisons keep their original amounts.";
        reviewed = input;
        DateApplied = file.Effective.ToDateTime(TimeOnly.MinValue);
        Checked.IsEnabled = true;
    }
}
