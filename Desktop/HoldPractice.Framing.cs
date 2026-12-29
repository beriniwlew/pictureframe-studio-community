using Microsoft.Data.Sqlite;
using static PictureFrame.CopyAction;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class HoldPractice
{
    private readonly PracticeBook book;
    private GalleryFrame? standard, suede;

    private void SetupFraming()
    {
        StandardOrder.Click += (_, _) => StartOrder(standard);
        SuedeOrder.Click += (_, _) => StartOrder(suede);
        FinishOrder.Click += (_, _) => Try(FinishFrame);
        PassOrder.Click += (_, _) => Try(PassFrame);
        FailOrder.Click += (_, _) => Try(RejectFrame);
    }

    private void StartOrder(GalleryFrame? preview)
    {
        if (Stale || preview == null || preview.Print.Key != Selected) return;
        LoadPrices();
        if (preview != (preview.Suede ? suede : standard))
        {
            Reload();
            if (!unavailable) Hint.Text = "Material choices changed. Review the refreshed costs before starting.";
            return;
        }
        Update(StartFrame, frame: preview);
    }

    private void LoadPrices()
    {
        var print = Prints[Labels.SelectedIndex];
        standard = suede = null;
        try
        {
            var catalog = book.Read();
            var day = DateOnly.FromDateTime(DateTime.Today);
            standard = PracticeBook.PreviewFrame(catalog, day, print, false);
            suede = PracticeBook.PreviewFrame(catalog, day, print, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException
            or SqliteException or System.Text.Json.JsonException or ArgumentException)
        {
            standard = suede = null;
        }
    }

    private void ShowFrame(CopyState copy, Outcome? result)
    {
        var print = Prints[Labels.SelectedIndex];
        var frame = copy.Frame;
        bool offer = copy.Allows(StartFrame);
        FramePanel.IsVisible = journal != null && !unavailable && (offer || frame != null);
        if (!FramePanel.IsVisible) return;
        StandardOrder.IsVisible = SuedeOrder.IsVisible = offer;
        FinishOrder.IsVisible = copy.Allows(FinishFrame);
        PassOrder.IsVisible = FailOrder.IsVisible = copy.Allows(PassFrame);
        FramePanel.IsEnabled = !Stale;
        var title = $"Gallery order {print.Order}   ·   {print.Fraction}   /   {print.Key.Label}";
        const string spec = "16 × 12 in opening · 3 in mat · Walnut W-100 · UV G-20 · Backing B-14 · Kit K-11";
        if (frame == null)
        {
            LoadPrices();
            FrameTitle.Text = $"Frame gallery stock   ·   {print.Fraction}   /   {print.Key.Label}";
            FrameSpec.Text = spec;
            FrameCost.Text = "Choose estimated materials below. Labor excluded.";
            StandardOrder.IsEnabled = standard != null;
            SuedeOrder.IsEnabled = suede != null;
            StandardOrder.Content = standard == null ? "Ivory unavailable" : $"Start ivory I-01 · {Usd(standard.Materials)}";
            SuedeOrder.Content = suede == null ? "Suede unavailable" : $"Start suede IS-01 · {Usd(suede.Materials)}";
            if (!Stale && result is null or Outcome.Applied)
                Hint.Text = "Start one practice order or send the loose print back. Refresh to check material costs.";
            return;
        }

        var stage = frame.Stage switch
        {
            WorkAction.Start => "In progress",
            WorkAction.Finish => "Inspect frame",
            WorkAction.Fail => "Rework needed",
            _ => "Inspection passed"
        };
        FrameTitle.Text = $"{title}   ·   {stage}";
        FrameSpec.Text = $"{spec} · {(frame.Suede ? "Suede IS-01" : "Ivory I-01")}\n" +
            $"Frame {Usd(frame.Rail)} · Mat {Usd(frame.Mat)} · Glass {Usd(frame.Glass)} · Backing {Usd(frame.Backing)} · Kit {Usd(frame.Hardware)}";
        FrameCost.Text = $"Original material estimate {Usd(frame.Materials)} · Check recorded costs in Financial history";
        if (Stale || result is not (null or Outcome.Applied) || copy.Location != Place.Workshop || copy.InTransit) return;
        Hint.Text = frame.Stage switch
        {
            WorkAction.Pass => "Send this framed copy back to the gallery. Confirm its label and condition again on arrival.",
            WorkAction.Finish => "Inspect this copy and its frame before returning it to the gallery.",
            WorkAction.Fail => "Fix the issue and submit the same order for inspection again.",
            _ => "The selected material estimate is saved. Finish framing, then submit the work for inspection."
        };
    }
}
