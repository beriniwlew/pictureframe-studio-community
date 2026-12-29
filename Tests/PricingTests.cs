using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public class PricingTests
{
    [Fact]
    public void MarkupsAreIndependentAndExtrasApplyOnce()
    {
        var rules = new PricingRules(100, 25, 7, 4, 9, 12, 50, 1.5m, 30, 5, 8, 10, 22, 9);
        var materials = new MaterialCost(new("A", 5), 8, 40, 24, 18,
            [new(new("B", 30, 32, 40), .5m, true, 15)]);
        var result = CounterEstimate.Practice(materials, Glazing.MuseumAcrylic, true, rules.DefaultHours,
            true, true, 2, 3, rules);
        Assert.Equal(new CounterEstimate(87, 36, 18.75m, 75, 30, 21, 49), result);
        Assert.False((rules with { DefaultHours = 1.25m }).Valid);
        Assert.False((rules with { Hardware = -.5m }).Valid);
        Assert.False((rules with { FrameMarkup = 1001 }).Valid);
        Assert.False((rules with { Opening = .001m }).Valid);
    }

    [Fact]
    public void AnotherSaveCannotOverwriteTheFirstRevision()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var folder = new DraftFolder(dir.FullName);
            var rules = PricingRules.Sample with { Hourly = 75 };
            var first = folder.SavePricing(0, rules);
            Assert.Throws<IOException>(() => folder.SavePricing(0, PricingRules.Sample));
            Assert.Throws<InvalidDataException>(() => folder.SavePricing(1, rules with { UVGlass = -1 }));
            Assert.Equal(first, folder.LatestPricing());
            Assert.Equal(2, folder.SavePricing(1, PricingRules.Sample).Revision);
            Assert.Equal(first, folder.PricingRevision(1));
            Assert.Equal(2, Directory.GetFiles(Path.Combine(dir.FullName, "Pricing")).Length);
        }
        finally { dir.Delete(true); }
    }

    [AvaloniaFact]
    public void PreviewIsLocalUntilSavedAndReopenedDesignKeepsHours()
    {
        var dir = Directory.CreateTempSubdirectory();
        var folder = new DraftFolder(dir.FullName);
        var manager = new PricingWindow(folder);
        var counter = new CounterWindow(folder);
        TextBox Labor(int i) => (TextBox)((Grid)manager.FindControl<StackPanel>("LaborFields")!.Children[i]).Children[2];
        static void Click(Window w, string name) => w.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Shot(string name)
        {
            if (Environment.GetEnvironmentVariable("PFS_PRICING") is not string path) return;
            using var shot = manager.CaptureRenderedFrame();
            shot!.Save(Path.Combine(path, name + ".png"));
        }
        manager.Show();
        counter.Show();
        try
        {
            var total = counter.FindControl<TextBlock>("Total")!;
            Assert.Equal("$315.06", total.Text);
            Click(counter, "SaveDesign");
            Labor(0).Text = "";
            Assert.False(manager.FindControl<Button>("Save")!.IsEnabled);
            Click(manager, "Save");
            Assert.Equal(0, folder.LatestPricing().Revision);
            Click(manager, "Revert");
            Labor(0).Text = "80";
            Labor(1).Text = "2.5";
            Assert.Contains("$80.00 higher", manager.FindControl<TextBlock>("Difference")!.Text);
            Shot("pricing");
            manager.FindControl<ComboBox>("Example")!.SelectedIndex = 2;
            Assert.Equal(0, folder.LatestPricing().Revision);
            Click(manager, "Save");
            Assert.Equal(80, folder.LatestPricing().Rules.Hourly);
            Assert.Equal("$315.06", total.Text);
            Click(counter, "Reset");
            Assert.Equal("$395.06", total.Text);
            Click(counter, "Browse");
            Click(counter, "OpenDesign");
            Assert.Equal("$355.06", total.Text);
            Assert.Equal(2m, counter.FindControl<ComboBox>("Hours")!.SelectedItem);
            Assert.Contains("$315.06", counter.FindControl<TextBlock>("SaveNote")!.Text);
            if (Environment.GetEnvironmentVariable("PFS_PRICING") is string path)
            {
                File.WriteAllBytes(Path.Combine(path, "updated.pdf"), counter.CreatePdf(false));
                File.WriteAllBytes(Path.Combine(path, "updated-shop.pdf"), counter.CreatePdf(true));
            }
            Click(manager, "Defaults");
            Assert.Equal(80, folder.LatestPricing().Rules.Hourly);
            Click(manager, "Revert");
            Click(manager, "Previous");
            Assert.Equal("60", Labor(0).Text);
            Assert.Equal(1, folder.LatestPricing().Revision);
            Click(manager, "Save");
            Assert.Equal(2, folder.LatestPricing().Revision);
            Assert.Equal(PricingRules.Sample, folder.LatestPricing().Rules);
            Assert.Equal(80, folder.PricingRevision(1).Rules.Hourly);
            File.WriteAllText(Path.Combine(dir.FullName, "Pricing", "00000003.json"), "{");
            Click(counter, "Reset");
            Assert.Equal("—", total.Text);
            Assert.False(counter.FindControl<Button>("ExportPdf")!.IsEnabled);
        }
        finally { counter.Close(); manager.Close(); dir.Delete(true); }
    }
}
