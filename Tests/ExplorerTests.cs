using Avalonia.VisualTree;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using PictureFrame;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(ExplorerTests))]

public class ExplorerTests
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    [Fact]
    public async Task ProofAndNumberedCopyHaveSeparateIdentityAndAvailability()
    {
        var works = await new Demo().LoadAsync();
        var result = Assert.Single(Inventory.Search(works, "stillwater 3/", false, false));
        var ed = result.Art.Edition;
        Assert.Equal(2, result.Matches.Count);
        Assert.Equal("3/50", ed.Label(result.Matches[0]));
        Assert.Equal(Condition.Sold, result.Matches[0].Status);
        Assert.Equal("AP 3/5", ed.Label(result.Matches[1]));
        Assert.Equal(Condition.Available, result.Matches[1].Status);
        Assert.Equal("Flat file A2", result.Matches[1].Location);
        Assert.Equal(0, result.Available(Kind.Numbered));
        Assert.Equal(1, result.Available(Kind.Proof));
        var all = works.SelectMany(a => a.Edition.Copies).ToList();
        Assert.Equal(all.Count, all.DistinctBy(c => c.Id).Count());
    }

    [Fact]
    public async Task AvailabilityRequiresFreshData()
    {
        var works = await new Demo().LoadAsync();
        Assert.Empty(Inventory.Search(works, "", true, true));
        Assert.Empty(Inventory.Search(works, "sw-104", true, false));
        Assert.Empty(Inventory.Search(works, "SW-115", true, false));
        Assert.Single(Inventory.Search(works, "A2 Mercer", true, false));
    }

    [AvaloniaFact]
    public void ScanResetFilterAndDisconnect()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            T Get<T>(string name) where T : Control => window.FindControl<T>(name)!;
            var copies = Get<ListBox>("Copies");
            var query = Get<TextBox>("Query");
            Assert.Equal(4, copies.ItemCount);
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            if (Environment.GetEnvironmentVariable("PFS_SCREENSHOT") is string path) frame.Save(path);
            query.Focus();
            window.KeyTextInput("NP-271");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal("The Northern Pass", Get<TextBlock>("TitleText").Text);
            Assert.Single(copies.Items);
            Assert.Contains("NP-271", Get<TextBlock>("HistoryLabel").Text);
            Assert.True(copies.IsKeyboardFocusWithin);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Assert.Equal(4, Get<ListBox>("Works").ItemCount);
            query.Text = "Stillwater";
            Get<CheckBox>("OnlyAvailable").IsChecked = true;
            Assert.Equal(2, copies.ItemCount);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.Equal("Needs confirmation", Get<TextBlock>("Totals").Text);
            Assert.False(Get<CheckBox>("OnlyAvailable").IsEnabled);
            Assert.Equal(4, copies.ItemCount);
            query.Text = "missing";
            Assert.False(Get<StackPanel>("Details").IsVisible);
        }
        finally { window.Close(); }
    }

    [Fact]
    public async Task CompleteFractionsMatchBothNumbersExactly()
    {
        var works = await new Demo().LoadAsync();
        string[] Labels(string term) => Inventory.Search(works, term, false, false)
            .SelectMany(r => r.Matches).Select(c => c.Id).ToArray();

        Assert.Empty(Labels("9/50"));
        Assert.Equal(["AR-301"], Labels("1/30"));
        Assert.Equal(["SW-109"], Labels("3/5"));
        Assert.Equal(["SW-104"], Labels("Stillwater 3/50"));
        Assert.Equal(["SW-104", "SW-109"], Labels("3/"));
        Assert.Empty(Labels("AP 3/50"));
    }

    [AvaloniaFact]
    public void NextScanReplacesPreviousLabelEvenAfterAMiss()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            var query = window.FindControl<TextBox>("Query")!;
            void Scan(string id)
            {
                foreach (var c in id) window.KeyTextInput(c.ToString());
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Assert.Equal(id, query.Text);
            }

            query.Focus();
            Scan("SW-109");
            Scan("SW-104");
            Assert.Contains("SW-104", window.FindControl<TextBlock>("HistoryLabel")!.Text);
            Scan("ZZ-000");
            Assert.False(window.FindControl<StackPanel>("Details")!.IsVisible);
            Scan("NP-271");
            Assert.Contains("NP-271", window.FindControl<TextBlock>("HistoryLabel")!.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SameCopyStaysSelectedWhenRowPositionsChange()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            var copies = window.FindControl<ListBox>("Copies")!;
            var offline = window.FindControl<CheckBox>("Offline")!;
            copies.SelectedIndex = 3;
            window.FindControl<CheckBox>("OnlyAvailable")!.IsChecked = true;
            Assert.Equal(1, copies.SelectedIndex);
            offline.IsChecked = true;
            Assert.Equal(3, copies.SelectedIndex);
            offline.IsChecked = false;
            Assert.Contains("SW-118", window.FindControl<TextBlock>("HistoryLabel")!.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SummaryDescribesOnlyVisibleCopies()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            var query = window.FindControl<TextBox>("Query")!;
            var totals = window.FindControl<TextBlock>("Totals")!;
            query.Text = "SW-104";
            Assert.Equal("Sold", totals.Text);
            query.Text = "SW-115";
            Assert.Equal("Reserved", totals.Text);
            query.Text = "SW-109";
            Assert.Equal("Available", totals.Text);
            query.Text = "3/";
            Assert.Equal("0 numbered  ·  1 AP", totals.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DetailsFollowTheSelectedCopyAndKeepSearchAndFocus()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            T Get<T>(string name) where T : Control => window.FindControl<T>(name)!;
            var copies = Get<ListBox>("Copies");
            var query = Get<TextBox>("Query");
            query.Focus();
            window.KeyTextInput("3/");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal(1, copies.SelectedIndex);
            window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
            Assert.True(Get<StackPanel>("RecordPanel").IsVisible);
            Assert.True(copies.IsKeyboardFocusWithin);
            Assert.Contains("SW-109", Get<TextBlock>("HistoryLabel").Text);
            Assert.Contains("AP 3/5", Get<TextBlock>("HistoryLabel").Text);
            Assert.Contains("P-03", Get<TextBlock>("SourceRecord").Text);
            Assert.Contains("50 numbered", Get<TextBlock>("EditionText").Text);
            Assert.Contains("Artist signed", Get<TextBlock>("Earlier").Text);
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            if (Environment.GetEnvironmentVariable("PFS_DETAILS") is string path) frame.Save(path);

            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.Contains("SW-104", Get<TextBlock>("HistoryLabel").Text);
            Assert.Contains("packing list", Get<TextBlock>("SourceRecord").Text);
            window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
            Assert.False(Get<StackPanel>("RecordPanel").IsVisible);
            Assert.Equal("3/", query.Text);
            Assert.Equal(0, copies.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ScanningFromDetailButtonReplacesEvidenceAndRespectsOfflineMode()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            T Get<T>(string name) where T : Control => window.FindControl<T>(name)!;
            var toggle = Get<Avalonia.Controls.Primitives.ToggleButton>("RecordToggle");
            toggle.IsChecked = true;
            toggle.Focus();
            window.KeyTextInput("NP-271");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Contains("NP-271", Get<TextBlock>("HistoryLabel").Text);
            Assert.Contains("missing", Get<TextBlock>("SourceRecord").Text);
            Assert.Contains("2021", Get<TextBlock>("Process").Text);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.Equal("Needs confirmation", Get<TextBlock>("Totals").Text);
            Assert.True(Get<Border>("Warning").IsVisible);
            Get<TextBox>("Query").Text = "no match";
            Assert.False(Get<StackPanel>("RecordPanel").IsEffectivelyVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CompareKeepsCopySearchAndOfflineState()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            T Get<T>(string name) where T : Control => window.FindControl<T>(name)!;
            var query = Get<TextBox>("Query");
            query.Focus();
            window.KeyTextInput("3/");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            Assert.True(Get<StackPanel>("Comparison").IsVisible);
            var left = Get<FrameChoice>("LeftChoice");
            var right = Get<FrameChoice>("RightChoice");
            Assert.Contains("32 × 20", left.FindControl<TextBlock>("Measurements")!.Text);
            Assert.Contains("30 × 18", right.FindControl<TextBlock>("Measurements")!.Text);
            right.FindControl<ComboBox>("StylesList")!.SelectedIndex = 2;
            Assert.Contains("33 × 21", right.FindControl<TextBlock>("Measurements")!.Text);
            Assert.Contains("32 × 20", left.FindControl<TextBlock>("Measurements")!.Text);
            Assert.Equal(left.FindControl<Grid>("Stage")!.Width, right.FindControl<Grid>("Stage")!.Width);
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            if (Environment.GetEnvironmentVariable("PFS_FRAMING") is string path) frame.Save(path);

            window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
            Assert.Contains("Full edition 50 numbered", Get<TextBlock>("Process").Text);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.Contains("Needs confirmation", Get<TextBlock>("ComparisonSummary").Text);
            Assert.Contains("SW-109", Get<TextBlock>("HistoryLabel").Text);
            Assert.Equal(2, right.FindControl<ComboBox>("StylesList")!.SelectedIndex);
            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            Assert.False(Get<StackPanel>("Comparison").IsVisible);
            Assert.Equal("3/", query.Text);
            Assert.Equal("Walnut", Get<TextBlock>("Frame").Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EveryArtworkHasFourMatchingFrameSamples()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            var left = window.FindControl<FrameChoice>("LeftChoice")!;
            var options = left.FindControl<ComboBox>("StylesList")!;
            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            foreach (var id in new[] { "SW-118", "NP-256", "AR-301", "BT-455" })
            {
                window.FindControl<TextBox>("Query")!.Text = id;
                Assert.StartsWith(window.FindControl<TextBlock>("Frame")!.Text!, options.SelectedItem!.ToString());
                Assert.Equal(4, options.ItemCount);
                for (int i = 0; i < options.ItemCount; i++)
                {
                    options.SelectedIndex = i;
                    var image = left.FindControl<Image>("Surround")!.Source!;
                    var stage = left.FindControl<Grid>("Stage")!;
                    Assert.Equal(stage.Width / stage.Height, image.Size.Width / image.Size.Height, 5);
                }
            }
        }
        finally { window.Close(); }
    }

    [Theory]
    [InlineData(0, 27, 15)]
    [InlineData(1, 32, 20)]
    [InlineData(2, 32, 20)]
    [InlineData(3, 32, 20)]
    public void MatLayersShareTheTotalBorder(int layers, int width, int height)
    {
        var layout = new FrameLayout(24, 12, 1.5m, 2.5m, layers);
        Assert.Equal(width, layout.OutsideWidth);
        Assert.Equal(height, layout.OutsideHeight);
    }

    [Fact]
    public void RejectImpossibleOrClippedLayouts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameLayout(24, 12, 1, .75m, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameLayout(24, 12, 2, 4, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameLayout(24, 12, 1, 2, 4));
    }

    [AvaloniaFact]
    public void DesignChangesOnlyOnePreviewAndResetsWithoutInventoryEdits()
    {
        var window = new Explorer();
        window.Show();
        try
        {
            window.FindControl<TextBox>("Query")!.Text = "SW-109";
            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            var left = window.FindControl<FrameChoice>("LeftChoice")!;
            var right = window.FindControl<FrameChoice>("RightChoice")!;
            T Field<T>(string name) where T : Control => right.FindControl<T>(name)!;
            var before = left.FindControl<TextBlock>("Measurements")!.Text;
            var toggle = Field<Avalonia.Controls.Primitives.ToggleButton>("Design");
            toggle.IsChecked = true;
            Field<ComboBox>("Moulding").SelectedIndex = 2;
            Field<ComboBox>("Rail").SelectedIndex = 4;
            Field<ComboBox>("MatWidth").SelectedIndex = 8;
            var layers = Field<ComboBox>("Layers");
            layers.SelectedIndex = 3;
            var colors = Field<StackPanel>("Colors");
            ComboBox Picker(int index) => (ComboBox)((Grid)colors.Children[index]).Children[1];
            Picker(0).SelectedIndex = 2;
            Picker(1).SelectedIndex = 4;
            Picker(2).SelectedIndex = 0;
            Assert.True(colors.Children[2].IsVisible);
            Assert.True(Field<FrameSurface>("Custom").IsVisible);
            Assert.Contains("33.5 × 21.5", Field<TextBlock>("Measurements").Text);
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            var header = Field<ComboBox>("StylesList");
            Assert.Contains(header.GetVisualDescendants().OfType<TextBlock>(),
                text => text.Text == "Custom · Natural oak · Navy");
            if (Environment.GetEnvironmentVariable("PFS_DESIGN") is string path) frame.Save(path);

            toggle.IsChecked = false;
            Assert.False(Field<StackPanel>("Editor").IsVisible);
            Assert.True(Field<FrameSurface>("Custom").IsVisible);
            window.FindControl<CheckBox>("Offline")!.IsChecked = true;
            Assert.Contains("Needs confirmation", window.FindControl<TextBlock>("ComparisonSummary")!.Text);
            Assert.Equal(3, layers.SelectedIndex);
            toggle.IsChecked = true;
            layers.SelectedIndex = 0;
            Assert.False(Field<ComboBox>("MatWidth").IsEnabled);
            Assert.False(colors.Children[0].IsVisible);
            Assert.Contains("27.5 × 15.5", Field<TextBlock>("Measurements").Text);
            Assert.Equal(before, left.FindControl<TextBlock>("Measurements")!.Text);
            Field<Button>("Reset").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.False(Field<FrameSurface>("Custom").IsVisible);
            Assert.Null(header.SelectionBoxItemTemplate);
            Assert.Contains("30 × 18", Field<TextBlock>("Measurements").Text);
            Assert.Contains("SW-109", window.FindControl<TextBlock>("HistoryLabel")!.Text);
            Assert.Equal("Walnut", window.FindControl<TextBlock>("Frame")!.Text);
            layers.SelectedIndex = 1;
            window.FindControl<TextBox>("Query")!.Text = "NP-271";
            Assert.False(Field<FrameSurface>("Custom").IsVisible);
            Assert.Equal(2, layers.SelectedIndex);
            Assert.Equal("Walnut", Field<ComboBox>("Moulding").SelectedItem);
        }
        finally { window.Close(); }
    }
}
