using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PictureFrame;
using Xunit;

public class CounterTests
{
    [Theory]
    [InlineData("16 3/8")]
    [InlineData("16.375")]
    [InlineData("16⅜″")]
    [InlineData("16 ⅜")]
    public void ReadOpening(string text) => Assert.Equal(16.375m, CounterEstimate.Inches(text));

    [Theory]
    [InlineData("0")]
    [InlineData("2 1/0")]
    [InlineData("2 5/4")]
    [InlineData("60.1")]
    [InlineData("-2")]
    public void RejectBadOpening(string text) => Assert.Null(CounterEstimate.Inches(text));

    [Fact]
    public void EveryOptionIsCountedOnce()
    {
        var materials = new MaterialCost(new("A", 5), 8, 40, 24, 18,
            [new(new("B", 30, 32, 40), .5m, true, 15)]);
        var result = CounterEstimate.Practice(materials, Glazing.UV, true, 2, true, true, 2, 3);
        Assert.Equal(new CounterEstimate(112, 45, 37.50m, 120, 45, 38, 76), result);
        Assert.Equal(473.50m, result!.Total);
        Assert.Null(CounterEstimate.Practice(materials with { RailCost = null }, Glazing.UV, true, 2, true, true, 2, 3));
    }

    [AvaloniaFact]
    public void CounterAndWorkOrderAgree()
    {
        var dir = Directory.CreateTempSubdirectory();
        var w = new CounterWindow(new DraftFolder(dir.FullName));
        T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
        void Click(string name) => Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Shot(string file)
        {
            if (Environment.GetEnvironmentVariable("PFS_COUNTER") is not string folder) return;
            using var frame = w.CaptureRenderedFrame();
            frame!.Save(Path.Combine(folder, file + ".png"));
        }
        w.Show();
        try
        {
            var total = Find<TextBlock>("Total");
            var initial = total.Text;
            Assert.StartsWith("$", initial);
            Assert.False(Find<Border>("Groups").IsVisible);
            Assert.Equal(2m, Find<ComboBox>("Hours").SelectedItem);
            Shot("counter");
            Find<CheckBox>("Corners").IsChecked = true;
            Shot("counter-corners");
            Find<CheckBox>("Corners").IsChecked = false;
            Assert.Equal(initial, total.Text);
            Find<TextBox>("OpeningWidth").Text = "16 3/8";
            Find<ComboBox>("Profile").SelectedIndex = 1;
            Find<ComboBox>("Package").SelectedIndex = 4;
            Find<ComboBox>("Glass").SelectedIndex = 2;
            Find<CheckBox>("Groove").IsChecked = true;
            Find<CheckBox>("Corners").IsChecked = true;
            Find<ComboBox>("Openings").SelectedIndex = 2;
            Find<ComboBox>("Objects").SelectedIndex = 1;
            Assert.NotEqual(initial, total.Text);
            var selected = total.Text;
            Click("ShowGroups");
            Assert.Equal(selected, total.Text);
            var lines = Find<StackPanel>("OrderLines");
            Assert.Equal(7, lines.Children.Count);
            var texts = lines.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToArray();
            Assert.Equal(new[] { "Frame", "Glazing", "Mats", "Labor", "Brass corners",
                "Extra openings and cuts", "Mounting" }, texts.Where((_, i) => i % 3 == 0));
            var us = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            Assert.Equal(selected, texts.Where((_, i) => i % 3 == 2)
                .Sum(t => decimal.Parse(t!, System.Globalization.NumberStyles.Currency, us)).ToString("C2", us));
            Assert.True(Find<Border>("Groups").IsVisible);
            Shot("counter-order");
            Find<ComboBox>("Package").SelectedIndex = 0;
            Assert.False(Find<CheckBox>("Groove").IsChecked);
            Assert.Equal(0, Find<ComboBox>("Openings").SelectedIndex);
            Find<TextBox>("OpeningWidth").Text = "bad";
            Assert.Equal("—", total.Text);
            Assert.False(Find<Border>("Groups").IsVisible);
            Find<TextBox>("OpeningWidth").Text = "50";
            Find<ComboBox>("Package").SelectedIndex = 1;
            Assert.Equal("—", total.Text);
            Assert.Contains("larger sheet", Find<TextBlock>("Details").Text);
            Click("Reset");
            Assert.Equal(initial, total.Text);
        }
        finally { w.Close(); dir.Delete(true); }
    }
}
