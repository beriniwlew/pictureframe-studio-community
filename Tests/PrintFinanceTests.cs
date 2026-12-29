using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;

public sealed class PrintFinanceTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    private static readonly CopyKey[] Keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
    private static readonly CopyKey Print = Keys[0];
    private static readonly PrintFinance Costs = new(80, 75, 2, 25, 5, null);
    private CopyJournal Journal => new(folder);
    public void Dispose() => Directory.Delete(folder, true);

    private CopyState Step(CopyAction action, PrintFinance? input = null, Outcome expected = Outcome.Applied)
    {
        var current = Journal.Read(Keys);
        var (next, result) = Journal.Apply(Keys, current, Print, action, figures: input);
        Assert.Equal(expected, result);
        var loaded = Journal.Read(Keys);
        Assert.Equal(next.History(Print), loaded.History(Print));
        Assert.Null(loaded.Read(Keys[2]).Figures);
        return loaded.Read(Print);
    }

    [Fact]
    public void CorrectionsAndResaleKeepTheOriginalSaleAndNeverAddRevisionsTwice()
    {
        Assert.Null(Step(RecordFigures, Costs).Figures!.Profit);
        Step(Verify);
        Step(PhoneHold);
        var sold = Step(Sell, Costs with { Sale = 350 }).Figures!;
        Assert.Equal(210, sold.Cost);
        Assert.Equal(140, sold.Profit);
        Assert.Equal(40, sold.Margin);
        var revised = Step(RecordFigures, sold with { Other = 15 }).Figures!;
        Assert.Equal(130, revised.Profit);
        var returned = Step(BuyerReturn);
        Assert.Null(returned.Figures!.Sale);
        Assert.Null(returned.Figures.Profit);
        Assert.Equal(220, returned.Figures.Cost);
        Step(Sell, sold, Outcome.InvalidStep);
        Step(Verify);
        Step(CounterHold);
        var resale = Step(Sell, returned.Figures with { Sale = 200 }).Figures!;
        Assert.Equal(-20, resale.Profit);
        Assert.Equal(-10, resale.Margin);
        Assert.Equal(new[] { resale, sold }, Journal.Read(Keys).History(Print)
            .Where(e => e.Action == Sell).Select(e => e.After.Figures));
    }

    [Fact]
    public void StalePriceCannotCompleteSaleAndBadInputsDoNotWrite()
    {
        Step(Verify);
        Step(CounterHold);
        var old = Journal.Read(Keys);
        Step(RecordFigures, Costs);
        Assert.Equal(Outcome.Changed, Journal.Apply(Keys, old, Print, Sell, figures: Costs with { Sale = 350 }).Result);
        Step(RecordFigures, Costs with { Sale = 350 }, Outcome.InvalidStep);
        Step(RecordFigures, Costs with { Hours = 1000 }, Outcome.InvalidStep);
        Step(RecordFigures, Costs with { HourlyCost = 0 }, Outcome.InvalidStep);
        Step(RecordFigures, Costs with { Materials = -.01m }, Outcome.InvalidStep);
        Step(RecordFigures, Costs with { Other = .001m }, Outcome.InvalidStep);
        Step(Sell, null, Outcome.InvalidStep);
        Step(Sell, Costs, Outcome.InvalidStep);
        Step(Sell, Costs with { Sale = -1 }, Outcome.InvalidStep);
        Assert.Equal(3, Journal.Read(Keys).History(Print).Length);
        Assert.Equal(Claim.Counter, Journal.Read(Keys).Read(Print).Commitment);
    }

    [Fact]
    public void RoundsLaborToCentsAndDistinguishesUnknownFromZeroPrice()
    {
        var f = Costs with { Hours = 1.5m, HourlyCost = 10.01m, Sale = 0 };
        Assert.Equal(15.02m, f.Labor);
        Assert.Equal(-175.02m, f.Profit);
        Assert.Null(f.Margin);
        var original = new CopyLedger(Keys);
        foreach (var action in new[] { Verify, PhoneHold, Sell })
            Assert.Equal(Outcome.Applied, original.TryApply(Print, action, false));
        var restored = CopyLedger.Restore(Keys, original.History(Print).Reverse());
        Assert.Null(restored.Read(Print).Figures);
        Assert.Equal(Outcome.Applied, restored.TryApply(Print, RecordFigures, false, figures: f));
        Assert.Equal(f, restored.Read(Print).Figures);
    }

    [Fact]
    public void StartingFrameRequiresReviewAndRetainsEarlierCosts()
    {
        Step(RecordFigures, Costs);
        Step(Verify);
        Step(CounterHold);
        var journal = Journal;
        journal.Apply(Keys, journal.Read(Keys), Print, Dispatch, Place.Workshop);
        journal.Apply(Keys, journal.Read(Keys), Print, Arrive, Place.Workshop, Print.Label);
        var order = new GalleryFrame(GalleryPrint.Samples[0], false, 33, 12, 8, 4, 1);
        journal.Apply(Keys, journal.Read(Keys), Print, StartFrame, frame: order);
        var state = journal.Read(Keys).Read(Print);
        Assert.True(state.NeedsFrameCosts);
        Assert.Equal(Costs, state.Figures);
        Assert.False(Step(RecordFigures, Costs).NeedsFrameCosts);
    }

    [AvaloniaFact]
    public void MaterialEstimateRequiresIntentAndLaborIsIndependentOfRetail()
    {
        var frame = new GalleryFrame(GalleryPrint.Samples[0], false, 33, 12, 8, 4, 1);
        var state = new CopyState(Place.Workshop, Claim.Phone, Inspection.Pending) { Frame = frame };
        var w = new PrintFinanceWindow(frame.Print, state, [], false);
        w.Show();
        try
        {
            Assert.False(w.FindControl<Button>("SaveFigures")!.IsEnabled);
            Click(w, "UseEstimate");
            Assert.Equal("58.00", w.FindControl<TextBox>("Materials")!.Text);
            w.FindControl<TextBox>("Hours")!.Text = "2";
            Dispatcher.UIThread.RunJobs();
            Assert.False(w.FindControl<Button>("SaveFigures")!.IsEnabled);
            w.FindControl<TextBox>("Rate")!.Text = "22.50";
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("$183.00", w.FindControl<TextBlock>("Total")!.Text);
            Assert.True(w.FindControl<Button>("SaveFigures")!.IsEnabled);
        }
        finally { w.Close(); }
    }

    private static void Click(Window w, string name)
    {
        var button = w.FindControl<Button>(name)!;
        Assert.True(button.IsEffectivelyEnabled && button.IsEffectivelyVisible, name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void SaleScreenSavesOnConfirmationOnlyAndHistoryShowsRefund()
    {
        Step(Verify);
        Step(PhoneHold);
        var w = new HoldPractice(false, Journal, new PracticeBook(folder));
        w.Show();
        PrintFinanceWindow Open(string button)
        {
            Click(w, button);
            return Assert.IsType<PrintFinanceWindow>(Assert.Single(w.OwnedWindows));
        }
        try
        {
            var costs = Open("Finances");
            costs.FindControl<TextBox>("Materials")!.Text = "75";
            costs.FindControl<TextBox>("Hours")!.Text = "2";
            costs.FindControl<TextBox>("Rate")!.Text = "25";
            costs.FindControl<TextBox>("Other")!.Text = "5";
            Dispatcher.UIThread.RunJobs();
            Click(costs, "SaveFigures");
            Assert.Equal(Costs, Journal.Read(Keys).Read(Print).Figures);
            var canceled = Open("Sell");
            Click(canceled, "Dismiss");
            Assert.Null(Journal.Read(Keys).Read(Print).Figures!.Sale);
            var dialog = Open("Sell");
            var price = dialog.FindControl<TextBox>("Price")!;
            price.Text = "-4";
            Dispatcher.UIThread.RunJobs();
            Assert.False(dialog.FindControl<Button>("SaveFigures")!.IsEnabled);
            price.Text = "350";
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("$140.00", dialog.FindControl<TextBlock>("Result")!.Text);
            Click(dialog, "SaveFigures");
            Assert.Equal(140, Journal.Read(Keys).Read(Print).Figures!.Profit);
            var review = Open("Finances");
            var inputs = review.FindControl<Border>("Inputs")!.Bounds;
            var summary = review.FindControl<Border>("Summary")!.Bounds;
            Assert.True(inputs.Width > 0 && summary.Width > 0 && summary.Left >= inputs.Right);
            if (Environment.GetEnvironmentVariable("PFS_FINANCE") is string path)
            {
                using var pass = review.CaptureRenderedFrame();
                using var image = review.CaptureRenderedFrame();
                image!.Save(path);
            }
            Click(review, "Dismiss");
            Click(w, "ReturnBuyer");
            var history = Open("Finances");
            Assert.Contains(history.FindControl<StackPanel>("Entries")!.Children.OfType<Border>(),
                b => ((TextBlock)b.Child!).Text!.Contains("Reversed $350.00"));
            Click(history, "Dismiss");
        }
        finally { w.Close(); }
    }
}
