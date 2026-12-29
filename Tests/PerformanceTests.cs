using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using PictureFrame;
using Xunit;

public class PerformanceTests
{
    [Fact]
    public void WindowsAreInclusiveDisjointAndFilteredConsistently()
    {
        var end = new DateOnly(2026, 1, 3);
        Traffic Sample(int offset) => new(end.AddDays(offset), "A", "Title", "Social", null, 10, 6, 1, 42.50m);
        Traffic[] rows = [Sample(-14), Sample(-13), Sample(-7), Sample(-6), Sample(0), Sample(1),
            Sample(0) with { Artist = "B" }, Sample(-8) with { Source = "Email" },
            Sample(0) with { Link = "Preview" }];
        var report = new ArtistReport(rows, "A", end, 7, "Social");
        Assert.Equal(new PerformanceTotals(30, 18, 3, 127.50m), report.Total);
        Assert.Equal(new PerformanceTotals(20, 12, 2, 85m), report.Previous);
        Assert.Equal(.1m, report.Total.OrderRate);
        Assert.Equal(.6m, report.Total.MobileShare);
        Assert.Single(report.Current, r => r.Link != null);
        var empty = new ArtistReport(rows, "C", end, 7);
        Assert.Null(empty.Total.MobileShare);
        Assert.Null(empty.Previous.OrderRate);
    }

    [AvaloniaFact]
    public void CompactReportKeepsAllDaysAndSelectedArtist()
    {
        var window = new PerformanceWindow("Hollis Vale") { Width = 920 };
        window.Show();
        try
        {
            window.FindControl<ComboBox>("Period")!.SelectedIndex = 1;
            using var frame = window.CaptureRenderedFrame();
            if (Environment.GetEnvironmentVariable("PFS_COMPACT") is string path) frame!.Save(path);
            Assert.Equal("Hollis Vale", window.FindControl<ComboBox>("Artists")!.SelectedItem);
            var chart = window.FindControl<Grid>("Chart")!;
            Assert.Equal(14, chart.Children.Count);
            Assert.All(chart.Children, c => Assert.InRange(c.Bounds.Right, 1, chart.Bounds.Width));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DashboardChangesArtistPeriodAndSourceWithoutKeepingOldFigures()
    {
        var window = new PerformanceWindow("Ada Mercer");
        window.Show();
        try
        {
            T Find<T>(string name) where T : Control => window.FindControl<T>(name)!;
            Assert.Equal(7, Find<Grid>("Chart").Children.Count);
            Assert.Equal(2, Find<StackPanel>("Prints").Children.Count);
            if (Environment.GetEnvironmentVariable("PFS_PERFORMANCE") is string path)
            {
                using var frame = window.CaptureRenderedFrame();
                frame!.Save(path);
            }
            Find<ComboBox>("Sources").SelectedItem = "Social";
            Assert.Equal(3, Find<StackPanel>("Breakdown").Children.Count);
            Find<ComboBox>("Period").SelectedIndex = 1;
            Assert.Equal(14, Find<Grid>("Chart").Children.Count);
            Find<ComboBox>("Artists").SelectedItem = "Mira Bell";
            Assert.Single(Find<StackPanel>("Prints").Children);
            Assert.Equal(2, Find<StackPanel>("Breakdown").Children.Count);
            var sales = (Border)Find<Grid>("Metrics").Children.Last();
            Assert.Equal("$0", ((TextBlock)((StackPanel)sales.Child!).Children[1]).Text);
        }
        finally { window.Close(); }
    }
}
