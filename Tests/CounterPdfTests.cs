using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public class CounterPdfTests
{
    [AvaloniaFact]
    public void BothCopiesRenderFromAnUnsavedDesignAndInvalidSizesPreventExport()
    {
        var dir = Directory.CreateTempSubdirectory();
        var w = new CounterWindow(new DraftFolder(dir.FullName));
        T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
        void Export(bool workshop, string name)
        {
            var bytes = w.CreatePdf(workshop);
            Assert.True(bytes.AsSpan().StartsWith("%PDF-"u8));
            Assert.Contains("%%EOF", System.Text.Encoding.ASCII.GetString(bytes[^32..]));
            if (Environment.GetEnvironmentVariable("PFS_PDF") is string path)
                File.WriteAllBytes(Path.Combine(path, name + ".pdf"), bytes);
        }
        w.Show();
        try
        {
            Find<TextBox>("OpeningWidth").Text = "16 3/8";
            Find<ComboBox>("Package").SelectedIndex = 4;
            Find<ComboBox>("Glass").SelectedIndex = 2;
            Find<ComboBox>("Mount").SelectedIndex = 1;
            Find<CheckBox>("Corners").IsChecked = true;
            Find<CheckBox>("Groove").IsChecked = true;
            Find<ComboBox>("Openings").SelectedIndex = 2;
            Find<ComboBox>("Objects").SelectedIndex = 1;
            var price = Find<TextBlock>("Total").Text;
            Export(false, "Customer-estimate");
            Find<Button>("ShowGroups").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Export(true, "Workshop-copy");
            Assert.Equal(price, Find<TextBlock>("Total").Text);
            Assert.Empty(dir.GetFileSystemInfos());
            Find<ComboBox>("Package").SelectedIndex = 0;
            Find<TextBox>("OpeningWidth").Text = "9";
            Find<TextBox>("OpeningHeight").Text = "24";
            Export(true, "Portrait");
            Find<TextBox>("OpeningHeight").Text = "";
            Assert.False(Find<Button>("ExportPdf").IsEnabled);
            Assert.Throws<InvalidOperationException>(() => w.CreatePdf(false));
        }
        finally { w.Close(); dir.Delete(true); }
    }
}
