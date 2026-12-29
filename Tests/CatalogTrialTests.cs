using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PictureFrame;
using Xunit;
using static PictureFrame.CatalogField;
using static PictureFrame.ReviewChoice;

public class CatalogTrialTests
{
    [Fact]
    public void EqualLabelsAndFractionsCannotIdentifyAnEdition()
    {
        var t = new CatalogTrial();
        Assert.Equal(t.North.Copy.Key.Label, t.South.Copy.Key.Label);
        Assert.Equal(t.North.Copy.Inscription, t.South.Copy.Inscription);
        Assert.NotEqual(t.North.Copy.Key, t.South.Copy.Key);
        Assert.False(t.Link(t.North, "E-22"));
        Assert.False(t.Link(t.South, "E-21"));
        Assert.False(t.Link(new CatalogTrial().North, "E-21"));
        Assert.False(t.Link(t.North, "E-23"));
        Assert.Empty(t.North.History);
        Assert.True(t.Link(t.North, "E-21"));
        Assert.True(t.Link(t.South, "E-22"));
    }

    [Fact]
    public void EachGalleryReviewsIndividualFieldsAndRetainsThePhysicalRecord()
    {
        var t = new CatalogTrial();
        var north = t.North;
        var prior = north.Copy with { };
        t.Link(north, "E-21");
        t.Link(t.South, "E-22");
        Assert.False(t.Review(north, "E-21", Sheet, Accept));
        t.IssueRevision();
        Assert.False(t.Review(north, "E-22", Sheet, Accept));
        Assert.True(t.Review(north, "E-21", Sheet, Accept));
        Assert.True(t.Review(t.South, "E-22", Sheet, Defer));
        Assert.Equal("21 × 11", north.SavedSheet);
        Assert.Equal("20 × 10", north.Linked!.Sheet);
        Assert.Equal("30 × 15", t.South.SavedSheet);
        Assert.Equal(Pending, north.Decision(ReferenceImage));
        Assert.False(t.Review(north, "E-21", Run, Accept));
        Assert.True(t.Review(north, "E-21", Run, Dispute));
        Assert.Equal(60, north.Linked.Run);
        Assert.Equal(Pending, t.South.Decision(Run));
        Assert.True(t.Review(north, "E-21", ReferenceImage, Accept));
        Assert.Null(t.ListingImage(north));
        Assert.Equal("Study A", t.ListingImage(t.South));
        Assert.Equal(prior, north.Copy);
        t.Unlink(north);
        Assert.Null(north.Linked);
        Assert.Null(t.ListingImage(north));
        Assert.Equal(5, north.History.Count);
        Assert.True(t.Link(north, "E-21"));
        Assert.Equal(Pending, north.Decision(Sheet));
        Assert.Equal(Defer, t.South.Decision(Sheet));
    }

    [Fact]
    public void OfflineSnapshotRejectsChanges()
    {
        var t = new CatalogTrial();
        t.Link(t.North, "E-21");
        t.Offline = true;
        t.IssueRevision();
        Assert.False(t.Issued);
        t.Offline = false;
        t.IssueRevision();
        t.Offline = true;
        Assert.Null(t.ListingImage(t.North));
        t.Unlink(t.North);
        Assert.False(t.Link(t.South, "E-22"));
        Assert.False(t.Review(t.North, "E-21", Sheet, Accept));
        Assert.Equal("20 × 10", t.North.SavedSheet);
        Assert.Single(t.North.History);
    }

    [AvaloniaFact]
    public void GallerySwitchKeepsDecisionsAndLocalDetailsSeparate()
    {
        var w = new CatalogWindow();
        w.Show();
        try
        {
            T Get<T>(string name) where T : Control => w.FindControl<T>(name)!;
            void Click(Button b)
            {
                Assert.True(b.IsEffectivelyEnabled && b.IsEffectivelyVisible);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            Button Choice(string name) => Get<StackPanel>("Rows").GetVisualDescendants().OfType<Button>()
                .Single(b => Avalonia.Automation.AutomationProperties.GetName(b) == name);
            Click(Get<Button>("LinkCanvas"));
            Assert.Contains("mismatch", Get<TextBlock>("Hint").Text);
            Click(Get<Button>("LinkPaper"));
            Click(Get<Button>("Issue"));
            Click(Choice("Accept Sheet size"));
            Click(Choice("Accept Image"));
            Assert.False(Choice("Accept Run size").IsEnabled);
            Click(Choice("Dispute Run size"));
            Assert.Contains("withheld", Get<TextBlock>("Listing").Text);
            Assert.Contains("Internal only", Get<TextBlock>("Rights").Text);
            using var frame = w.CaptureRenderedFrame();
            Assert.NotNull(frame);
            if (Environment.GetEnvironmentVariable("PFS_HUB") is string path) frame.Save(path);
            Get<ComboBox>("Gallery").SelectedIndex = 1;
            Assert.DoesNotContain("Phone hold", Get<TextBlock>("Local").Text);
            Assert.Empty(Get<TextBlock>("Events").Text!);
            Click(Get<Button>("LinkCanvas"));
            Click(Choice("Defer Sheet size"));
            Assert.Contains("30 × 15", Get<TextBlock>("Step").Text);
            Get<ComboBox>("Gallery").SelectedIndex = 0;
            Assert.Contains("21 × 11", Get<TextBlock>("Step").Text);
            Assert.Contains("withheld", Get<TextBlock>("Listing").Text);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.False(Choice("Defer Sheet size").IsEnabled);
            var work = Get<ComboBox>("Work");
            work.SelectedIndex = 1;
            Assert.Contains("Original only", Get<TextBlock>("Description").Text);
            work.SelectedIndex = 2;
            Assert.Contains("E-23", Get<TextBlock>("Description").Text);
            Assert.Contains("AP 7/10", Get<TextBlock>("Inscription").Text);
            work.SelectedIndex = 3;
            Assert.Contains("Drawer 2", Get<TextBlock>("Observation").Text);
            Assert.False(Get<StackPanel>("Exercise").IsVisible);
        }
        finally { w.Close(); }
    }
}
