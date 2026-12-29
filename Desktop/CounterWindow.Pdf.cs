using Avalonia;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

namespace PictureFrame;

public partial class CounterWindow
{
    private async void ExportCustomer(object? sender, RoutedEventArgs args) => await Export(false);
    private async void ExportWorkshop(object? sender, RoutedEventArgs args) => await Export(true);

    public byte[] CreatePdf(bool workshop)
    {
        var draft = Snapshot() ?? throw new InvalidOperationException("No current estimate.");
        UpdateLayout();
        // Render the artwork and frame alone. UI labels, saved prices and controls
        // never enter the image, including when the work order covers the preview.
        var scale = Math.Min(5, 1800 / Math.Max(Stage.Width, Stage.Height));
        using var target = new RenderTargetBitmap(
            new PixelSize((int)Math.Ceiling(Stage.Width * scale), (int)Math.Ceiling(Stage.Height * scale)),
            new Vector(96 * scale, 96 * scale));
        target.Render(Stage);
        using var preview = new MemoryStream();
        target.Save(preview);
        return CounterPdf.Render(draft, preview.ToArray(), workshop);
    }

    private async Task Export(bool workshop)
    {
        if (current == null) return;
        void Report(string message)
        {
            PdfStatus.Text = message;
            PdfStatus.IsVisible = true;
        }
        try
        {
            var bytes = CreatePdf(workshop);
            string kind = workshop ? "workshop" : "estimate";
            var result = await SaveLocalPdf(StorageProvider, bytes,
                workshop ? "Save workshop copy" : "Save customer estimate",
                $"practice-{kind}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");
            if (result != null) Report(result);
        }
        catch (Exception e) when (FileError(e) || e is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            Report("Could not save the PDF. Check the design, filename and folder.");
        }
    }

    internal static async Task<string?> SaveLocalPdf(IStorageProvider provider, byte[] bytes, string title, string filename)
    {
        using var file = await provider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = filename,
            DefaultExtension = "pdf",
            FileTypeChoices = [new FilePickerFileType("PDF document") { Patterns = ["*.pdf"] }]
        });
        if (file == null) return null;
        if (file.TryGetLocalPath() is not string path || !path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return "Choose a local file with a .pdf extension.";
        }
        if (File.Exists(path)) return "Choose a new name. The existing file is unchanged.";
        using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            stream.Write(bytes);
        return $"Saved {file.Name}. Open the PDF to print.";
    }
}
