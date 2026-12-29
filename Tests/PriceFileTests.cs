using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public sealed class PriceFileTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory();
    public void Dispose() => dir.Delete(true);
    private PracticeBook Book => new(dir.FullName);
    private const string Rail = "Fox Mill,2027-02-01,W-100,Moulding,2,,ft,USD,,4.50,7.50,220,18";
    private const string Kit = "Fox Mill,2027-02-01,K-11,Hardware,,,kit,USD,3.50,,,,9";
    private const string Input = PriceFile.Columns + "\n" + Rail + "\n" + Kit;
    private static readonly DateOnly Day = new(2027, 2, 1);

    [Fact]
    public void ReorderedColumnsAndQuotedCodesStillSelectLengthCost()
    {
        string Reverse(string row) => string.Join(",", row.Split(',').Reverse());
        var input = "\uFEFF" + Reverse(PriceFile.Columns) + "\r\n" + Reverse(Rail).Replace("W-100", "\"W-100\"");
        var line = Assert.Single(PriceFile.Read(Book.Read(), input).Lines);
        Assert.Equal("LengthCost", line.Basis);
        Assert.Equal(4.50m, line.Price!.Next);
        Assert.Equal("+12.5%", line.Delta);
    }

    [Theory]
    [InlineData("4.50", "")]
    [InlineData("4.50", "=5+5")]
    [InlineData("ft", "m")]
    [InlineData("USD", "CAD")]
    [InlineData("2,,ft", "3,,ft")]
    [InlineData("Moulding", "Suede")]
    [InlineData("W-100", "W-200")]
    [InlineData("4.50", "\"4,50\"")]
    public void InvalidRowBlocksEvenValidChanges(string oldValue, string newValue)
    {
        var input = PriceFile.Columns + "\n" + Rail.Replace(oldValue, newValue) + "\n" + Kit.Replace("3.50","5");
        var result = PriceFile.Read(Book.Read(), input);
        Assert.Equal(1, result.Issues);
        Assert.Equal(1, result.Updates);
        Assert.False(result.CanApply);
        Assert.Throws<InvalidDataException>(() => Book.ApplyFile(input, 0));
        Assert.Empty(Book.Changes());
    }

    [Fact]
    public void HeaderAndSupplierBoundariesAreStrict()
    {
        foreach (var input in new[] { Input.Replace("LengthCost","ChopCost"), Input.Replace("Retail","Extra"),
            Input + "\n" + Kit.Replace("Fox Mill","Alder Paper"), Input + "\n" + Kit.Replace("02-01","03-01"),
            Input + "\n\"broken", Input + ",extra", PriceFile.Columns, new string('x', 65537) })
            Assert.Throws<InvalidDataException>(() => PriceFile.Read(Book.Read(), input));
        Assert.False(PriceFile.Read(Book.Read(), Input + "\n" + Rail).CanApply);
    }

    [Fact]
    public void ChangesOnlyWithDateAndVersionChecks()
    {
        var before = Book.Read();
        var result = PriceFile.Read(before, Input);
        Assert.Single(result.Lines, l => l.Changed);
        Assert.Empty(Book.Changes());
        Book.ApplyFile(Input, before.Version);
        var changed = Book.Read();
        var revision = Assert.Single(changed.Changes);
        Assert.Equal("Fox Mill/W-100", revision.Key);
        Assert.Equal(Day, revision.Effective);
        Assert.Equal(4.50m, revision.Cost);
        Assert.Throws<InvalidDataException>(() => Book.ApplyFile(Input.Replace("02-01","03-01"), before.Version));
        Assert.False(PriceFile.Read(changed, Input).CanApply);
        Assert.False(PriceFile.Read(changed, PriceFile.Columns + "\n" + Kit).CanApply);
    }

    [AvaloniaFact]
    public void FileReviewRequiresFreshConfirmation()
    {
        var main = new MaterialsWindow(dir.FullName);
        static void Click(Window w, string name) => w.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        static void Flush() => Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        static void Shot(Window w, string key)
        {
            if (Environment.GetEnvironmentVariable("PFS_PRICE_FILE") is not string path) return;
            using var first = w.CaptureRenderedFrame();
            using var second = w.CaptureRenderedFrame();
            second!.Save(Path.Combine(path, key + ".png"));
        }
        main.Show();
        try
        {
            Flush();
            Shot(main,"price-main");
            Click(main,"FileReview");
            Flush();
            var w = Assert.IsType<PriceFileWindow>(Assert.Single(main.OwnedWindows));
            var apply = w.FindControl<Button>("Apply")!;
            var check = w.FindControl<CheckBox>("Checked")!;
            Assert.False(apply.IsEnabled);
            Assert.Contains("2 blocked", w.FindControl<TextBlock>("Counts")!.Text);
            Shot(w,"price-blocked");
            Click(w,"Sample");
            Flush();
            Assert.False(apply.IsEnabled);
            check.IsChecked = true;
            Assert.True(apply.IsEnabled);
            Click(w,"Errors");
            Assert.False(apply.IsEnabled);
            Assert.False(check.IsChecked);
            Click(w,"Sample");
            Flush();
            Assert.Empty(Book.Changes());
            Shot(w,"price-clean");
            check.IsChecked = true;
            Click(w,"Apply");
            Flush();
            Assert.Equal(2, Book.Changes().Count);
            Assert.Equal(Day.ToDateTime(TimeOnly.MinValue), main.FindControl<CalendarDatePicker>("AsOf")!.SelectedDate);
        }
        finally { main.Close(); }
    }
}
