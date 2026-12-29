using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Headless;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;

public sealed class GalleryFrameTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    private static readonly GalleryPrint Print = GalleryPrint.Samples[0];
    private static readonly CopyKey[] Keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
    private CopyJournal Journal => new(folder);
    private PracticeBook Book => new(folder);
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public void Dispose() => Directory.Delete(folder, true);

    private CopyLedger Step(CopyAction action, Place? place = null, GalleryFrame? frame = null,
        Outcome expected = Outcome.Applied)
    {
        var (ledger, result) = Journal.Apply(Keys, Journal.Read(Keys), Print.Key, action, place, Print.Key.Label, frame,
            action == Sell ? new(80, 70, 2, 25, 0, 325) : null);
        Assert.Equal(expected, result);
        Assert.Empty(ledger.History(Keys[2]));
        return ledger;
    }

    private CopyLedger Receive()
    {
        Step(Verify);
        Step(PhoneHold);
        Step(Dispatch, Place.Workshop);
        return Step(Arrive, Place.Workshop);
    }

    [Fact]
    public void OnlyReceivedCopyCanStartAndOnlyInspectedCopyCanLeave()
    {
        var frame = PracticeBook.PreviewFrame(Book.Read(), Today, Print, true)!;
        Step(StartFrame, frame: frame, expected: Outcome.InvalidStep);
        var old = Receive();
        Step(StartFrame, frame: frame with { Print = GalleryPrint.Samples[2] }, expected: Outcome.InvalidStep);
        Step(StartFrame, frame: frame);
        Assert.Equal(Outcome.Changed, Journal.Apply(Keys, old, Print.Key, Dispatch, Place.Gallery).Result);
        Step(StartFrame, frame: frame, expected: Outcome.InvalidStep);
        Step(Dispatch, Place.Gallery, expected: Outcome.InvalidStep);
        Step(PassFrame, expected: Outcome.InvalidStep);
        Step(FinishFrame);
        Step(RejectFrame);
        Step(Dispatch, Place.Gallery, expected: Outcome.InvalidStep);
        Step(FinishFrame);
        Step(PassFrame);
        Step(Dispatch, Place.Gallery);
        Step(Arrive, Place.Gallery);
        Step(Sell, expected: Outcome.InvalidStep);
        Step(Verify);
        Step(Sell);
        Step(BuyerReturn);
        var copy = Journal.Read(Keys).Read(Print.Key);
        Assert.False(copy.CanOffer);
        Assert.Equal(frame with { Stage = WorkAction.Pass }, copy.Frame);
        Assert.Single(Journal.Read(Keys).History(Print.Key), e => e.Action == StartFrame);
    }

    [Fact]
    public void CancelingHoldDoesNotReleaseUnfinishedWork()
    {
        Receive();
        Step(StartFrame, frame: PracticeBook.PreviewFrame(Book.Read(), Today, Print, false));
        Step(Cancel);
        Step(Dispatch, Place.Gallery, expected: Outcome.InvalidStep);
        Step(FinishFrame);
        Step(PassFrame);
        Step(Dispatch, Place.Gallery);
        Step(Arrive, Place.Gallery);
        Assert.True(Step(Verify).Read(Print.Key).CanOffer);
    }

    [Fact]
    public void RetiredSuedeDoesNotBlockIvory()
    {
        var catalog = Book.Read();
        catalog.Events.Add(new(PracticeBook.Samples.Single(i => i.Kind == StockKind.Suede).Key, Today, false));
        Assert.Null(PracticeBook.PreviewFrame(catalog, Today, Print, true));
        Assert.NotNull(PracticeBook.PreviewFrame(catalog, Today, Print, false));
    }

    [Fact]
    public void FirstOpenCopiesPreviousJournalOnce()
    {
        Step(Verify);
        Step(PhoneHold);
        var prior = Path.Combine(folder, "copies-v1.db");
        File.Move(Path.Combine(folder, "copies-v6.db"), prior);
        var bytes = File.ReadAllBytes(prior);
        Assert.Equal(Claim.Phone, Journal.Read(Keys).Read(Print.Key).Commitment);
        Step(Cancel);
        Assert.Equal(Claim.None, Journal.Read(Keys).Read(Print.Key).Commitment);
        Assert.Equal(bytes, File.ReadAllBytes(prior));
    }

    [AvaloniaFact]
    public void ChangedCostsRequireAnotherClickThenStayFixedAfterReopen()
    {
        Receive();
        var w = new HoldPractice(false, Journal, Book);
        static void Click(HoldPractice window, string name)
        {
            var b = window.FindControl<Button>(name)!;
            Assert.True(b.IsEffectivelyEnabled && b.IsEffectivelyVisible);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        w.Show();
        var item = PracticeBook.Samples.Single(i => i.Kind == StockKind.Suede);
        try
        {
            Book.Record(item, Today.AddDays(-1), 48, 0);
            Click(w, "SuedeOrder");
            Assert.Null(Journal.Read(Keys).Read(Print.Key).Frame);
            Assert.Contains("changed", w.FindControl<TextBlock>("Hint")!.Text);
            Click(w, "SuedeOrder");
            Click(w, "FinishOrder");
            if (Environment.GetEnvironmentVariable("PFS_GALLERY_FRAME") is string output)
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                using var pass = w.CaptureRenderedFrame();
                using var image = w.CaptureRenderedFrame();
                image!.Save(output);
            }
            Click(w, "FailOrder");
            Assert.False(w.FindControl<Button>("Move")!.IsEnabled);
        }
        finally { w.Close(); }
        var saved = Journal.Read(Keys).Read(Print.Key).Frame!;
        Assert.True(saved.Suede);
        Assert.Equal(14.85m, saved.Mat);
        Book.Record(item, Today, 96, 1);
        var next = new HoldPractice(false, Journal, Book);
        next.Show();
        try
        {
            Assert.Contains("Rework", next.FindControl<TextBlock>("FrameTitle")!.Text);
            Assert.Contains("$14.85", next.FindControl<TextBlock>("FrameSpec")!.Text);
            Click(next, "FinishOrder");
            Click(next, "PassOrder");
            Assert.True(next.FindControl<Button>("Move")!.IsEnabled);
            next.FindControl<ComboBox>("Labels")!.SelectedIndex = 2;
            Assert.False(next.FindControl<Border>("FramePanel")!.IsVisible);
        }
        finally { next.Close(); }
    }
}
