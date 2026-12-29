using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PictureFrame;
using Xunit;

public class CounterDraftTests
{
    [AvaloniaFact]
    public async Task ReopenAtCurrentRatesWithoutReplacingSavedTotalsOrMaterials()
    {
        var dir = Directory.CreateTempSubdirectory();
        var folder = new DraftFolder(dir.FullName);
        var w = new CounterWindow(folder);
        T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
        void Click(string name) => Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Shot(string name)
        {
            if (Environment.GetEnvironmentVariable("PFS_LIBRARY") is not string path) return;
            using var frame = w.CaptureRenderedFrame();
            frame!.Save(Path.Combine(path, name + ".png"));
        }
        try
        {
            w.Show();
            Click("Browse");
            Assert.False(Find<Button>("OpenDesign").IsEnabled);
            Click("CancelOpen");
            Find<TextBox>("OpeningWidth").Text = "16 3/8";
            Find<ComboBox>("Package").SelectedIndex = 4;
            Find<ComboBox>("Glass").SelectedIndex = 2;
            Find<ComboBox>("Mount").SelectedIndex = 1;
            Find<ComboBox>("Hours").SelectedIndex = 5;
            Find<CheckBox>("Groove").IsChecked = true;
            Find<CheckBox>("Corners").IsChecked = true;
            Find<ComboBox>("Objects").SelectedIndex = 2;
            Find<ComboBox>("Openings").SelectedIndex = 1;
            var price = Find<TextBlock>("Total").Text;
            Click("SaveDesign");
            var first = Assert.Single(folder.ReadCounter(null, out _));
            var edition = EditionKey.From((await new Demo().LoadAsync())[0]);
            Assert.Empty(folder.ReadCounter(edition, out _));
            Assert.Empty(folder.Read(edition, out _));
            w.Close();

            var rates = folder.LatestRates();
            rates.Mouldings["Walnut"] = new("W-100", 6);
            folder.SaveRates(rates);
            w = new CounterWindow(folder);
            w.Show();
            Click("Browse");
            Click("OpenDesign");
            Assert.False(Find<Border>("Library").IsVisible);
            Assert.Equal("16 3/8", Find<TextBox>("OpeningWidth").Text);
            Assert.Equal(4, Find<ComboBox>("Package").SelectedIndex);
            Assert.Equal(2, Find<ComboBox>("Glass").SelectedIndex);
            Assert.Equal(1, Find<ComboBox>("Mount").SelectedIndex);
            Assert.Equal(2.5m, Find<ComboBox>("Hours").SelectedItem);
            Assert.Equal(1, Find<ComboBox>("Openings").SelectedIndex);
            Assert.Equal(2, Find<ComboBox>("Objects").SelectedIndex);
            Assert.True(Find<CheckBox>("Corners").IsChecked);
            Assert.True(Find<CheckBox>("Groove").IsChecked);
            Assert.NotEqual(price, Find<TextBlock>("Total").Text);
            Assert.Contains(price!, Find<TextBlock>("SaveNote").Text);
            Assert.Contains("higher", Find<TextBlock>("SaveNote").Text);
            Shot("counter-reopened");
            Click("ShowGroups");
            Assert.Single(Find<StackPanel>("OrderLines").GetVisualDescendants().OfType<TextBlock>(),
                t => t.Text?.Contains("Saved $") == true);
            Click("ShowGroups");
            Find<ComboBox>("Glass").SelectedIndex = 1;
            Click("SaveDesign");
            Assert.Equal(first.Estimate, folder.ReadCounter(null, out _)[1].Estimate);
            Find<ComboBox>("Package").SelectedIndex = 1;
            Click("Browse");
            Assert.Equal(2, Find<ListBox>("SavedList").ItemCount);
            Shot("counter-saved");
            Click("OpenDesign");
            Assert.Contains("unsaved", Find<TextBlock>("OpenNote").Text);
            Click("CancelOpen");
            Assert.Equal(1, Find<ComboBox>("Package").SelectedIndex);
            Click("Browse");
            Click("OpenDesign");
            Click("OpenDesign");
            Assert.Equal(4, Find<ComboBox>("Package").SelectedIndex);

            File.WriteAllText(Path.Combine(dir.FullName, "Counter", "broken.json"), "{");
            var rateFile = Directory.GetFiles(Path.Combine(dir.FullName, "Rates")).Single();
            File.SetLastWriteTimeUtc(rateFile, DateTime.UtcNow.AddDays(-1));
            rates.Boards["Navy"] = new("changed", 15, 32, 40);
            folder.SaveRates(rates);
            Click("Browse");
            Assert.Contains("Skipped 1", Find<TextBlock>("LibraryNote").Text);
            Click("OpenDesign");
            Assert.Contains("product codes", Find<TextBlock>("OpenNote").Text);
            Assert.True(Find<Border>("Library").IsVisible);
            Click("CancelOpen");
            Find<TextBox>("OpeningHeight").Text = "";
            Assert.False(Find<Button>("SaveDesign").IsEnabled);
            Click("SaveDesign");
            Assert.Equal(2, folder.ReadCounter(null, out _).Length);
        }
        finally { w.Close(); dir.Delete(true); }
    }
}
