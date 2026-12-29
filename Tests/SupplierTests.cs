using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Microsoft.Data.Sqlite;
using PictureFrame;
using Xunit;

public sealed class SupplierTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory();
    public void Dispose() => dir.Delete(true);
    private PracticeBook Book => new(dir.FullName);
    private static readonly DateOnly Day = new(2027, 2, 1);
    private static readonly StockItem NewBoard = new(StockKind.Suede, "Moon Bay", "I-01", "Blue", 36, 32, 40);

    [Theory]
    [InlineData("MISSING,sheet,USD,18")]
    [InlineData("i-01,sheet,USD,22")]
    [InlineData("IS-01,ft,USD,22")]
    [InlineData("IS-01,sheet,CAD,22")]
    [InlineData("IS-01,sheet,USD,22.005")]
    [InlineData("IS-01,sheet,USD,")]
    [InlineData("IS-01,sheet,USD,-1")]
    [InlineData("IS-01,sheet,USD,12,00")]
    public void BadSecondRowBlocksBoth(string bad)
    {
        Assert.Throws<InvalidDataException>(() => Book.Apply("Alder Paper", Day,
            "I-01,sheet,USD,18\n" + bad, 0));
        Assert.Empty(Book.Changes());
    }

    [Fact]
    public void UpdatedSupplierDoesNotChangeOtherSupplierOrMissingProducts()
    {
        Book.Add(NewBoard, Day, 0);
        Assert.Throws<InvalidDataException>(() => Book.Add(NewBoard with { Supplier = "moon bay" }, Day, 1));
        var before = Book.Read();
        Assert.False(before.Active(NewBoard, Day.AddDays(-1)));
        Assert.True(before.Active(NewBoard, Day));
        string rows = "I-01\tsheet\tUSD\t35.50\r\nIS-01,sheet,USD,46";
        Assert.True(before.Preview("Alder Paper", Day, rows)[0].Review);
        Book.Apply("Alder Paper", Day, rows, before.Version);
        var after = Book.Read();
        Assert.Equal(2, after.Changes.Count);
        Assert.Equal(36, MaterialBook.AsOf(NewBoard, after.Changes, Day).Cost);
        Assert.Equal(16, MaterialBook.AsOf(after.Items[0], after.Changes, Day.AddDays(-1)).Cost);
        Assert.Equal(35.50m, MaterialBook.AsOf(after.Items[0], after.Changes, Day).Cost);
        Assert.All(after.Items, i => Assert.True(after.Active(i, Day)));
        Assert.Throws<InvalidDataException>(() => Book.Apply("Alder Paper", Day, rows, after.Version));
        Assert.Throws<InvalidDataException>(() => Book.Apply("Alder Paper", Day.AddDays(-1), rows, after.Version));
        Assert.Throws<InvalidDataException>(() => Book.Apply("Alder Paper", Day.AddDays(1), rows, before.Version));
        Assert.Throws<InvalidDataException>(() => Book.Save("Stale", before.Version));
    }

    [Fact]
    public void DiscontinueAndRestorePreserveHistoricalDateAndCopies()
    {
        var item = PracticeBook.Samples[1];
        Book.Save("Prior", 0);
        Book.Status(item, Day, false, 0);
        var closed = Book.Read();
        Assert.True(closed.Active(item, Day.AddDays(-1)));
        Assert.False(closed.Active(item, Day));
        Assert.Throws<InvalidDataException>(() => Book.Record(item, Day, 90, 0));
        Assert.Throws<InvalidDataException>(() => Book.Apply("Alder Paper", Day, "IS-01,sheet,USD,91", closed.Version));
        Book.Status(item, Day.AddDays(1), true, closed.Version);
        var renewed = Book.Read();
        Assert.True(renewed.Active(item, Day.AddDays(1)));
        Assert.False(renewed.Active(item, Day));
        Assert.Contains("Prior", Assert.Single(Book.Saved()));
    }

    [Fact]
    public void InterruptedSecondWriteRollsBackFirstPrice()
    {
        var before = Book.Read();
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(dir.FullName, "materials-v2.db"), Pooling = false }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER stop_second BEFORE INSERT ON changes
            WHEN NEW.sku='Alder Paper/IS-01' BEGIN SELECT RAISE(ABORT,'interrupted'); END;
            """;
        cmd.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => Book.Apply("Alder Paper", Day,
            "I-01,sheet,USD,19\nIS-01,sheet,USD,40", before.Version));
        Assert.Empty(Book.Changes());
    }

    [Fact]
    public void FirstRunCopiesEarlierPracticeFileOnlyOnce()
    {
        var path = Path.Combine(dir.FullName, "materials-v1.db");
        using (var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE comparisons(id INTEGER PRIMARY KEY, body TEXT NOT NULL);
                INSERT INTO comparisons(body) VALUES ('Original cost');
                CREATE TABLE changes(id INTEGER PRIMARY KEY, sku TEXT NOT NULL, day INTEGER NOT NULL, cents INTEGER NOT NULL);
                INSERT INTO changes(sku,day,cents) VALUES ('Alder Paper/I-01',740000,1850);
                """;
            cmd.ExecuteNonQuery();
        }
        var original = File.ReadAllBytes(path);
        Assert.Equal(18.50m, Assert.Single(Book.Changes()).Cost);
        Book.Add(NewBoard, Day, 1);
        Assert.Contains("Original cost", Assert.Single(Book.Saved()));
        Assert.Contains(NewBoard, Book.Read().Items);
        Assert.Equal(original, File.ReadAllBytes(path));
    }

    [AvaloniaFact]
    public void ReviewBeforeSaveAndTryNewProduct()
    {
        var w = new MaterialsWindow(dir.FullName);
        static void Click(Window view, string name) =>
            view.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        static void Flush() => Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        static void Shot(Window view, string name)
        {
            if (Environment.GetEnvironmentVariable("PFS_SUPPLIERS") is not string path) return;
            using var pass = view.CaptureRenderedFrame();
            using var image = view.CaptureRenderedFrame();
            image!.Save(Path.Combine(path, name + ".png"));
        }
        w.Show();
        try
        {
            Flush();
            Click(w, "Manage");
            var dialog = Assert.IsType<SupplierWindow>(Assert.Single(w.OwnedWindows));
            Flush();
            Click(dialog, "Example");
            Click(dialog, "Preview");
            Flush();
            Assert.Empty(Book.Changes());
            Assert.True(dialog.FindControl<Button>("Commit")!.IsEnabled,dialog.FindControl<TextBlock>("Review")!.Text);
            Assert.True(dialog.FindControl<ComboBox>("Source")!.Bounds.Right <= dialog.FindControl<Button>("Example")!.Bounds.Left);
            Shot(dialog, "supplier-review");
            dialog.FindControl<TextBox>("Paste")!.Text = "bad";
            Assert.False(dialog.FindControl<Button>("Commit")!.IsEnabled);
            Click(dialog, "Example");
            Click(dialog, "Preview");
            Click(dialog, "Commit");
            Flush();
            Assert.Equal(2, Book.Changes().Count);
            Click(w, "Manage");
            dialog = Assert.IsType<SupplierWindow>(Assert.Single(w.OwnedWindows));
            Flush();
            dialog.FindControl<ComboBox>("Mode")!.SelectedIndex = 1;
            dialog.FindControl<ComboBox>("Kind")!.SelectedItem = StockKind.Suede;
            dialog.FindControl<TextBox>("Product")!.Text = "Midnight blue";
            dialog.FindControl<TextBox>("Code")!.Text = "MB-3";
            dialog.FindControl<TextBox>("Price")!.Text = "48";
            Click(dialog, "Preview");
            Flush();
            Shot(dialog, "supplier-add");
            Click(dialog, "Commit");
            Flush();
            Assert.Equal(7, Book.Read().Items.Count);
            Click(w, "UseItem");
            Flush();
            Assert.Contains("MB-3", w.FindControl<TextBlock>("SuedeLabel")!.Text);
            Assert.Equal("$93.89", w.FindControl<TextBlock>("Suede")!.Text);
            Shot(w, "supplier-main");
            Click(w, "Manage");
            dialog = Assert.IsType<SupplierWindow>(Assert.Single(w.OwnedWindows));
            Flush();
            dialog.FindControl<ComboBox>("Mode")!.SelectedIndex = 2;
            dialog.FindControl<CalendarDatePicker>("Day")!.SelectedDate = DateTime.Today.AddDays(1);
            Click(dialog, "Preview");
            Click(dialog, "Commit");
            Flush();
            w.FindControl<CalendarDatePicker>("AsOf")!.SelectedDate = DateTime.Today.AddDays(1);
            Flush();
            Assert.False(w.FindControl<Button>("Freeze")!.IsEnabled);
        }
        finally { w.Close(); }
    }
}
