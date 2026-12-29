using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public class MaterialTests
{
    [Fact]
    public void AllowWasteRotateBlanksAndCountEveryLayer()
    {
        var prices = new MaterialRates(default, 10, false,
            new() { ["Rail"] = new("A", 3) }, new() { ["Mat"] = new("B", 20, 16, 32) });
        var layout = new FrameLayout(20, 12, 1, 2, 2);
        var cost = prices.Calculate(layout, "Rail", ["Mat", "Mat"]);
        Assert.Equal(26, layout.OutsideWidth);
        Assert.Equal(18, layout.OutsideHeight);
        Assert.Equal(24.20m, cost.RailCost);
        Assert.All(cost.Mats, m => Assert.Equal(15, m.Amount));
        Assert.Equal(54.20m, cost.Total);
        Assert.Equal(64.20m, (prices with { WholeSheets = true }).Calculate(layout, "Rail", ["Mat", "Mat"]).Total);
        prices.Boards["Mat"] = new("B", 20, 15, 40);
        Assert.Null(prices.Calculate(layout, "Rail", ["Mat", "Mat"]).Total);
        prices.Boards["Mat"] = new("B", null, 16, 32);
        Assert.Null(prices.Calculate(layout, "Rail", ["Mat", "Mat"]).Total);
        var bare = new FrameLayout(20, 12, 1, 2, 0);
        Assert.Equal(19.80m, prices.Calculate(bare, "Rail", []).Total);
        prices.Mouldings["Rail"] = new("A", null);
        Assert.Null(prices.Calculate(bare, "Rail", []).Total);
        prices.Mouldings["Rail"] = new("A", 0);
        Assert.Equal(0, prices.Calculate(bare, "Rail", []).Total);
    }

    [AvaloniaFact]
    public async Task RepriceOnlyWhenRequested()
    {
        var dir = Directory.CreateTempSubdirectory();
        var folder = new DraftFolder(dir.FullName);
        var key = EditionKey.From((await new Demo().LoadAsync())[0]);
        var plan = new FramePlan("Walnut", "Walnut", 1.5m, 2.5m, 2,
            ["#F5EEDD", "#917554", "#F7F6F2"], new(30, 44, 20, 100, 150));
        folder.Save(new(1, "Legacy", DateTimeOffset.UtcNow, key, plan, plan));
        var w = new Explorer(new Demo(), folder);
        void Click(string id) => w.FindControl<Button>(id)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        try
        {
            w.Show();
            w.FindControl<TextBox>("Query")!.Text = "SW-109";
            w.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            var a = w.FindControl<FrameChoice>("LeftChoice")!;
            var b = w.FindControl<FrameChoice>("RightChoice")!;
            var amount = a.FindControl<TextBox>("Materials")!;
            if (Environment.GetEnvironmentVariable("PFS_COSTS") is string path)
            {
                w.Height = 1240;
                foreach (var choice in new[] { a, b })
                    choice.GetVisualDescendants().OfType<Expander>().Single().IsExpanded = true;
                using var frame = w.CaptureRenderedFrame();
                frame!.Save(path);
            }
            Click("OpenDraft");
            Assert.False(amount.IsReadOnly);
            Assert.Equal("44.00", amount.Text);
            Click("RefreshRates");
            Assert.True(amount.IsReadOnly);
            Assert.Equal("49.30", amount.Text);
            Click("SaveDraft");
            Click("EditRates");
            var row = (Grid)w.FindControl<StackPanel>("RailRows")!.Children[0];
            var price = (TextBox)row.Children[2];
            price.Text = "-1";
            Click("ApplyRates");
            Assert.Equal("49.30", amount.Text);
            Assert.True(w.FindControl<StackPanel>("RateEditor")!.IsVisible);
            price.Text = "6";
            w.FindControl<CheckBox>("FullSheet")!.IsChecked = true;
            Click("ApplyRates");
            Assert.Equal("90.00", amount.Text);
            Assert.Equal("90.00", b.FindControl<TextBox>("Materials")!.Text);
            Click("OpenDraft");
            Click("ReplacePair");
            Assert.Equal("49.30", amount.Text);
            Click("RefreshRates");
            Assert.Equal("90.00", amount.Text);
            a.FindControl<ComboBox>("Moulding")!.SelectedIndex = 1;
            Assert.Equal("66.17", amount.Text);
            var colors = a.FindControl<StackPanel>("Colors")!;
            ((ComboBox)((Grid)colors.Children[0]).Children[1]).SelectedIndex = 1;
            Assert.Equal("74.17", amount.Text);
            Assert.Equal("90.00", b.FindControl<TextBox>("Materials")!.Text);
        }
        finally { w.Close(); dir.Delete(true); }
    }
}
