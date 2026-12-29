using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public class OrderTests
{
    [Fact]
    public void FractionalBordersAreCumulative()
    {
        var order = new OrderCheck(12.25m, 9.125m, [2, 2.25m, 2.5m],
            17.25m, 14.125m, 21.25m, 18.125m, 7, [20, 30], 50, 3, 53);
        Assert.True(order.Valid);
        Assert.True(order.GlassMatches);
        Assert.Equal(2m, order.InferredRail);
        Assert.Equal(5.25m, order.DifferenceInches);
        Assert.Equal(6.5625m, order.Layout(2).Feet(0));
        Assert.Equal(7.21875m, order.Layout(2).Feet(10));
        Assert.Null((order with { OuterWidth = 22 }).InferredRail);
        Assert.False((order with { GlassHeight = 15 }).GlassMatches);
        Assert.False((order with { Borders = [2, 1] }).Valid);
        Assert.False((order with { Borders = [.5m, .6m] }).Valid);
        Assert.Null(OrderCheck.Line(2, null));
        Assert.Equal(1.01m, OrderCheck.Line(1.005m, 1));
    }

    [Fact]
    public void PartialComparisonKeepsZeroAndUnknownSeparate()
    {
        var order = new OrderCheck(12, 8, [2], 16, 12, 18, 14, 6, [30, 20, 0, 10], 60, 0, 60);
        var result = order.CompareLines([24, 23, 0, null]);
        Assert.Equal(47m, result.Partial);
        Assert.Equal(1, result.Missing);
        Assert.Equal(2, result.Changed);
        Assert.Equal(0, result.Largest);
        Assert.Equal(-6m, result.Deltas[0]);
        Assert.Equal(3m, result.Deltas[1]);
        Assert.Null(result.Deltas[3]);
        Assert.Throws<ArgumentException>(() => order.CompareLines([10]));
    }

    [AvaloniaFact]
    public void HistoricalChargesDoNotSetTrialRates()
    {
        var w = new OrderWindow();
        void Click(string name) => w.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        string? Read(string name) => w.FindControl<TextBlock>(name)!.Text;
        TextBox Field(string group, int row, int column) =>
            (TextBox)((Grid)w.FindControl<StackPanel>(group)!.Children[row]).Children[column];
        w.Show();
        try
        {
            var paste = w.FindControl<TextBox>("Paste")!;
            paste.Text = "16 12 2 2.25 0 20.5 16.5 23.5 19.5 8\n120 40 0 10 15 35 0 5 0 100 0 325 20 345";
            Click("Import");
            Assert.Contains("$345.00", Read("Reconcile"));
            Assert.Contains("unavailable", Read("Result"));
            Field("Trial", 1, 1).Text = "1.5";
            string[] inputs = ["18", "20", "0", "10", "15", "35", "0", "5", "0", "50", "0"];
            for (int i = 0; i < inputs.Length; i++) Field("Lines", i + 1, 3).Text = inputs[i];
            Assert.Contains("$334.00", Read("Result"));
            Assert.Contains("$9.00", Read("Result"));
            Field("Lines", 1, 1).Text = "100";
            Assert.Contains("difference", Read("Reconcile"));
            Assert.Contains("$334.00", Read("Result"));
            Field("Lines", 1, 1).Text = "120";
            if (Environment.GetEnvironmentVariable("PFS_ORDER") is string path)
            {
                w.Height = 920;
                using var frame = w.CaptureRenderedFrame();
                frame!.Save(path);
            }
            Assert.Contains("Moulding +$9.00", Read("Review"));
            Field("Lines", 6, 3).Text = "26";
            Assert.Contains("Same subtotal, different charges", Read("Result"));
            Assert.Contains("2 of 11", Read("Review"));
            Field("Lines", 6, 3).Text = "35";
            Field("Trial", 1, 3).Text = "3";
            Assert.Contains("$384.00", Read("Result"));
            Field("Lines", 1, 3).Text = "-5";
            Assert.Contains("unavailable", Read("Result"));
            paste.Text = "invalid";
            Click("Import");
            Assert.Contains("unchanged", Read("ImportError"));
            Assert.Contains("$345.00", Read("Reconcile"));
            Click("Clear");
            Assert.DoesNotContain("$345.00", Read("Reconcile"));
            Assert.True(string.IsNullOrEmpty(paste.Text));
            Click("Example");
            Assert.Contains("$334.00", Read("Result"));
            Assert.Contains("Moulding +$9.00", Read("Review"));
        }
        finally { w.Close(); }
    }
}
