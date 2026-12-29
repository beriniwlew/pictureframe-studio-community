using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public sealed class MaterialBookTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory();
    public void Dispose() => dir.Delete(true);
    private static readonly DateOnly Day = new(2027, 1, 1);
    private static StockRow[] Rows(params CostChange[] changes) =>
        PracticeBook.Samples.Select(i => MaterialBook.AsOf(i, changes, Day)).ToArray();

    [Fact]
    public void SurfaceAndSupplierAreDistinctAcrossEffectiveDates()
    {
        var item = PracticeBook.Samples[1];
        var changes = new[] { new CostChange(1, item.Key, Day, 45), new CostChange(2, item.Key, Day.AddDays(-2), 39) };
        Assert.Equal(39, MaterialBook.AsOf(item, changes, Day.AddDays(-1)).Cost);
        Assert.Equal(45, MaterialBook.AsOf(item, changes, Day).Cost);
        Assert.Equal(45, MaterialBook.AsOf(item, changes, Day.AddDays(1)).Cost);
        Assert.Equal(38, MaterialBook.AsOf(item with { Supplier = "Other Mill" }, changes, Day).Cost);
        Assert.Equal(16, Rows(changes)[0].Cost);
    }

    [Fact]
    public void WasteAndSheetBasisAreSeparateAndOversizeFailsClosed()
    {
        var c = MaterialBook.Compare(Rows(), 20, 14, 10, false);
        Assert.Equal(9.9m, c.Feet);
        Assert.Equal(39.60m, c.Rail);
        Assert.Equal(6.50m, c.Standard);
        Assert.Equal(15.44m, c.Suede);
        Assert.Equal(26.41m, c.Glass);
        Assert.Equal(4.88m, c.Backing);
        Assert.Equal(80.89m, c.StandardTotal);
        Assert.Equal(89.83m, c.SuedeTotal);
        var full = MaterialBook.Compare(Rows(), 34, 26, 0, true);
        Assert.Equal(22m, full.SuedeTotal - full.StandardTotal);
        Assert.Throws<InvalidDataException>(() => MaterialBook.Compare(Rows(), 35, 26, 0, true));
    }

    [Fact]
    public void CorrectionsSurviveReopenAndStaleWindowsCannotOverwrite()
    {
        var book = new PracticeBook(dir.FullName);
        var item = PracticeBook.Samples[1];
        book.Record(item, Day, 45, 0);
        Assert.Throws<InvalidDataException>(() => book.Record(item, Day, 60, 0));
        Assert.Throws<ArgumentException>(() => book.Record(item, Day, 3.111m, 1));
        book.Record(item, Day, 46, 1);
        var changes = new PracticeBook(dir.FullName).Changes();
        Assert.Equal(2, changes.Count);
        Assert.Equal(45, changes[1].Cost);
        Assert.Equal(46, MaterialBook.AsOf(item, changes, Day).Cost);
    }

    [AvaloniaFact]
    public void TwoIvoriesAndFrozenComparisonAfterChangeAndRestore()
    {
        var w = new MaterialsWindow(dir.FullName);
        T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
        void Click(string name) => Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Flush() => Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        w.Show();
        try
        {
            Flush();
            if (Environment.GetEnvironmentVariable("PFS_MATERIALS") is string path)
            {
                using var image = w.CaptureRenderedFrame();
                image!.Save(Path.Combine(path, "materials.png"));
            }
            Find<TextBox>("Search").Text = "Ivory 32x40";
            Flush();
            var list = Find<ListBox>("ItemsList");
            Assert.Equal(2, list.ItemCount);
            list.SelectedIndex = 1;
            Find<CalendarDatePicker>("AsOf").SelectedDate = Day.AddDays(-1).ToDateTime(TimeOnly.MinValue);
            Find<CalendarDatePicker>("Effective").SelectedDate = Day.ToDateTime(TimeOnly.MinValue);
            Flush();
            Click("Freeze");
            Find<TextBox>("Cost").Text = "48";
            Click("Record");
            Assert.Equal("$89.83", Find<TextBlock>("Suede").Text);
            Find<CalendarDatePicker>("AsOf").SelectedDate = Day.ToDateTime(TimeOnly.MinValue);
            Flush();
            Assert.Equal("$93.89", Find<TextBlock>("Suede").Text);
            Assert.Equal("$80.89", Find<TextBlock>("Standard").Text);
            Find<TextBox>("OpeningW").Text = "40";
            Flush();
            Assert.False(Find<Button>("Freeze").IsEnabled);
        }
        finally { w.Close(); }
        var copy = dir.CreateSubdirectory("copy");
        File.Copy(Path.Combine(dir.FullName, "materials-v2.db"), Path.Combine(copy.FullName, "materials-v2.db"));
        var restored = new PracticeBook(copy.FullName);
        Assert.Equal(48, Assert.Single(restored.Changes()).Cost);
        var snapshot = Assert.Single(restored.Saved());
        Assert.Contains("$89.83", snapshot);
        Assert.Contains("IS-01", snapshot);
        Assert.DoesNotContain("$93.89", snapshot);
    }
}
