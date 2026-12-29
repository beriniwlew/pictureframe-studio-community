using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;

public class ProfitReportTests
{
    private static readonly CopyKey[] Keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
    private static readonly GalleryPrint First = GalleryPrint.Samples[0];
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);
    private static readonly PrintFinance Cost = new(80, 75, 2, 25, 5, null) { Acquired = Today.AddDays(-90) };

    [Fact]
    public void SeparateGalleryReconcilesAndSortsByTheRightMeasure()
    {
        var report = ProfitReport.Example();
        var all = report.Total;
        Assert.Equal(1510, all.Revenue);
        Assert.Equal(950, all.SoldCosts);
        Assert.Equal(560, all.Profit);
        Assert.Equal(37.1m, all.Margin);
        Assert.Equal(805, all.StockCost);
        Assert.Equal("EX-08", report.Copies[0].Key.Label);
        Assert.Equal(217, report.Copies[0].Days(report.Day));
        var artists = report.Groups(ProfitView.Artist);
        Assert.Equal("Eden Lake", artists[0].Name);
        Assert.Equal(-25, artists[^1].Profit);
        var editions = report.Groups(ProfitView.Edition);
        Assert.StartsWith("West Pier", editions[0].Name);
        Assert.Equal(12, editions[0].AverageDays);
        Assert.Equal(2, editions[0].Dated);
        var formats = report.Groups(ProfitView.Presentation);
        Assert.Equal(355, formats.Single(g => g.Name == "Framed").Profit);
        Assert.Equal(205, formats.Single(g => g.Name == "Unframed").Profit);
        Assert.Throws<InvalidDataException>(() => new ProfitReport([report.Copies[0],report.Copies[0]], report.Day));
    }

    [Fact]
    public void SaleAndRevisionCountOnceAndReturnMovesCostBackToStock()
    {
        var ledger = new CopyLedger(Keys);
        ProfitReport Report() => new(GalleryPrint.Samples.Select(p => ProfitRow.From(p, ledger)), Today);
        void Step(CopyAction a, PrintFinance? f = null) =>
            Assert.Equal(Outcome.Applied, ledger.TryApply(First.Key, a, false, figures: f));

        Step(RecordFigures, Cost);
        Step(Verify);
        Step(PhoneHold);
        Assert.Equal(210, Report().Total.StockCost);
        Step(Sell, Cost with { Sale = 350 });
        Step(RecordFigures, Cost with { Sale = 350, Other = 15 });
        Assert.Equal(130, Report().Total.Profit);
        Assert.Equal(90, Report().Total.AverageDays);
        Step(BuyerReturn);
        Assert.Equal(0, Report().Total.Sold);
        Assert.Equal(220, Report().Total.StockCost);
        Assert.Equal(1, Report().Total.Costed);
        Assert.Equal(3, Report().Total.Unsold);
        Step(Verify);
        Step(CounterHold);
        Step(Sell, Cost with { Sale = 0, Other = 15 });
        Assert.Equal(-220, Report().Total.Profit);
        Assert.Null(Report().Total.Margin);
        Assert.Equal(1, Report().Total.Priced);
        Assert.Equal(0, Report().Total.StockCost);
    }

    [Fact]
    public void SalesWithoutOrdersRequireExplicitFormatAndReturnsClearIt()
    {
        var ledger = new CopyLedger(Keys);
        void Step(CopyAction action, PrintFinance? f = null) =>
            Assert.Equal(Outcome.Applied, ledger.TryApply(First.Key, action, false, figures: f));
        Step(Verify);
        Step(PhoneHold);
        Step(Sell, Cost with { Sale = 450 });
        Assert.Equal("Unknown", ProfitRow.From(First, ledger).Presentation);
        Step(RecordFigures, Cost with { Sale = 450, Format = SaleFormat.Framed });
        Assert.Equal("Framed", ProfitRow.From(First, ledger).Presentation);
        Step(BuyerReturn);
        Assert.Equal(SaleFormat.Unknown, ledger.Read(First.Key).Figures!.Format);
        Step(Verify);
        Step(PhoneHold);
        Step(Sell, Cost with { Sale = 210, Format = SaleFormat.Unframed });
        Assert.Equal("Unframed", ProfitRow.From(First, ledger).Presentation);
        Assert.Equal("Unframed", ProfitRow.From(First, CopyLedger.Restore(Keys, ledger.History(First.Key).Reverse())).Presentation);
    }

    [Fact]
    public void UnknownSalesAndUnreviewedFramesDoNotInventAmountsOrDates()
    {
        var ledger = new CopyLedger(Keys);
        foreach (var action in new[] { Verify, PhoneHold, Sell })
            ledger.TryApply(First.Key, action, false);
        var other = Keys[1];
        ledger.TryApply(other, RecordFigures, false, figures: Cost);
        ledger.TryApply(other, Verify, false);
        ledger.TryApply(other, PhoneHold, false);
        ledger.TryApply(other, Dispatch, false, Place.Workshop);
        ledger.TryApply(other, Arrive, false, Place.Workshop, other.Label);
        ledger.TryApply(other, StartFrame, false, frame: new(GalleryPrint.Samples[1], false, 35, 12, 8, 4, 1));
        var report = new ProfitReport(GalleryPrint.Samples.Select(p => ProfitRow.From(p, ledger)), Today);
        Assert.Equal(1, report.Total.Sold);
        Assert.Equal(0, report.Total.Priced);
        Assert.Equal(0, report.Total.Costed);
        Assert.Null(report.Total.AverageDays);
        Assert.Equal("Review frame costs", report.Copies[0].Status);
    }

    private static void Click(Button b)
    {
        Assert.True(b.IsEffectivelyEnabled && b.IsEffectivelyVisible);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Shot(Window w, string name)
    {
        if (Environment.GetEnvironmentVariable("PFS_PROFIT") is not string path) return;
        Dispatcher.UIThread.RunJobs();
        using var pass = w.CaptureRenderedFrame();
        using var image = w.CaptureRenderedFrame();
        image!.Save(Path.Combine(path, name + ".png"));
    }

    [AvaloniaFact]
    public void SavedDashboardCanOpenTheRightPrintWithoutMixingInTheExample()
    {
        var directory = Directory.CreateTempSubdirectory();
        var journal = new CopyJournal(directory.FullName);
        var w = new HoldPractice(false, journal, new PracticeBook(directory.FullName));
        w.Show();
        try
        {
            Click(w.FindControl<Button>("Profitability")!);
            var report = Assert.IsType<ProfitWindow>(Assert.Single(w.OwnedWindows));
            Assert.Equal("—", report.FindControl<TextBlock>("Stock")!.Text);
            Shot(report, "saved");
            Click(report.FindControl<Button>("Switch")!);
            Assert.Equal("$560.00", report.FindControl<TextBlock>("Profit")!.Text);
            Shot(report, "artists");
            report.FindControl<ComboBox>("Group")!.SelectedIndex = 1;
            Shot(report, "editions");
            report.FindControl<ComboBox>("Group")!.SelectedIndex = 2;
            Assert.Equal(3, report.FindControl<StackPanel>("Groups")!.Children.Count);
            Click(report.FindControl<Button>("Switch")!);
            Assert.Equal("—", report.FindControl<TextBlock>("Stock")!.Text);
            var grid = report.FindControl<StackPanel>("Lines")!.Children.OfType<Grid>()
                .Single(g => g.Children.OfType<Button>().Any(b => b.Content!.ToString()!.Contains("SK-703")));
            Click(Assert.Single(grid.Children.OfType<Button>()));
            var finance = Assert.IsType<PrintFinanceWindow>(Assert.Single(w.OwnedWindows));
            Assert.Contains("AP 7/10", finance.FindControl<TextBlock>("Heading")!.Text);
            var date = finance.FindControl<TextBox>("Acquired")!;
            date.Text = "2099-15-01";
            Dispatcher.UIThread.RunJobs();
            Assert.False(finance.FindControl<Button>("SaveFigures")!.IsEnabled);
            date.Text = "2025-03-12";
            Dispatcher.UIThread.RunJobs();
            Click(finance.FindControl<Button>("SaveFigures")!);
            var ledger = journal.Read(Keys);
            Assert.Equal(new DateOnly(2025,3,12), ledger.Read(Keys[2]).Figures!.Acquired);
            Assert.Empty(ledger.History(Keys[0]));
            Assert.Empty(ledger.History(Keys[1]));
        }
        finally { w.Close(); directory.Delete(true); }
    }
}
