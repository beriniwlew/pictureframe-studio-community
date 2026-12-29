using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;
using static PictureFrame.Outcome;

public class CopyLedgerTests
{
    private static readonly CopyKey Print = new("Example", "SK-701");
    private static readonly CopyKey Proof = new("Example", "SK-703");
    private static readonly CopyKey Elsewhere = new("Other", Print.Label);
    private readonly CopyLedger ledger = new([Print, Proof, Elsewhere]);

    private void Apply(params CopyAction[] steps)
    {
        foreach (var action in steps) Assert.Equal(Applied, ledger.TryApply(Print, action, false));
    }

    private void Transfer(Place destination)
    {
        Assert.Equal(Applied, ledger.TryApply(Print, Dispatch, false, destination));
        Assert.Equal(Applied, ledger.TryApply(Print, Arrive, false, destination, Print.Label));
    }

    [Fact]
    public void CancelingAwayFromGalleryDoesNotReleaseStock()
    {
        Assert.Equal(CheckFirst, ledger.TryApply(Print, PhoneHold, false));
        Apply(Verify, PhoneHold);
        Transfer(Place.Workshop);
        Apply(Cancel);
        Assert.Equal(Place.Workshop, ledger.Read(Print).Location);
        Assert.Equal(Claim.None, ledger.Read(Print).Commitment);
        Assert.Equal(InvalidStep, ledger.TryApply(Print, Verify, false));
        Assert.Equal(CheckFirst, ledger.TryApply(Print, CounterHold, false));
        Transfer(Place.Gallery);
        Assert.Equal(CheckFirst, ledger.TryApply(Print, CounterHold, false));
        Apply(Verify, CounterHold);
        Assert.Equal(9, ledger.History(Print).Length);
    }

    [Fact]
    public void WorkshopReturnKeepsHoldAndBuyerReturnRequiresAnotherCheck()
    {
        Apply(Verify, CounterHold);
        Transfer(Place.Workshop);
        Transfer(Place.Gallery);
        Assert.Equal(Claim.Counter, ledger.Read(Print).Commitment);
        Assert.Equal(InvalidStep, ledger.TryApply(Print, Sell, false));
        Apply(Verify, Sell);
        Assert.Equal(AlreadyClaimed, ledger.TryApply(Print, PhoneHold, false));
        Assert.Equal(InvalidStep, ledger.TryApply(Print, Cancel, false));
        Apply(BuyerReturn);
        Assert.False(ledger.Read(Print).CanOffer);
        Apply(Verify);
        Assert.True(ledger.Read(Print).CanOffer);
    }

    [Fact]
    public void LabelsAndGalleriesStaySeparateAndOfflineChangesAreRejected()
    {
        Apply(Verify, PhoneHold);
        foreach (var key in new[] { Proof, Elsewhere })
        {
            Assert.Empty(ledger.History(key));
            Assert.Equal(Applied, ledger.TryApply(key, Verify, false));
            Assert.True(ledger.Read(key).CanOffer);
        }
        Assert.Equal(WrongCopy, ledger.TryApply(new("Missing", Print.Label), Verify, false));
        foreach (var action in Enum.GetValues<CopyAction>())
            Assert.Equal(Offline, ledger.TryApply(Print, action, true));
        Assert.Equal(Claim.Phone, ledger.Read(Print).Commitment);
        Assert.Equal(2, ledger.History(Print).Length);
    }

    [Fact]
    public async Task OnlyOneRequestCanWinWithinOneLedger()
    {
        Apply(Verify);
        var outcomes = await Task.WhenAll(
            Task.Run(() => ledger.TryApply(Print, CounterHold, false)),
            Task.Run(() => ledger.TryApply(Print, PhoneHold, false)));
        Assert.Single(outcomes, result => result == Applied);
        Assert.Single(outcomes, result => result == AlreadyClaimed);
        Assert.Equal(2, ledger.History(Print).Length);
    }

    [AvaloniaFact]
    public void PracticeWindowRejectsASecondHoldAndKeepsEachHistorySeparate()
    {
        var window = new HoldPractice();
        window.Show();
        try
        {
            T Get<T>(string name) where T : Control => window.FindControl<T>(name)!;
            void Click(string name)
            {
                var button = Get<Button>(name);
                Assert.True(button.IsEnabled);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            Click("Verify");
            Click("Phone");
            Click("Counter");
            Assert.Contains("refused", Get<TextBlock>("Hint").Text);
            Assert.Equal("Phone hold", Get<TextBlock>("Commitment").Text);
            var destination = Get<ComboBox>("Destination");
            destination.SelectedItem = destination.Items.Single(o => o?.ToString() == "Workshop");
            Click("Move");
            Get<TextBox>("Scan").Text = "SK-701";
            window.UpdateLayout();
            Click("Receive");
            Click("CancelHold");
            Assert.Equal("In workshop", Get<TextBlock>("Status").Text);
            Assert.False(Get<Button>("Verify").IsEnabled);
            using var shot = window.CaptureRenderedFrame();
            Assert.NotNull(shot);
            var history = Get<TextBlock>("HistoryTitle").TranslatePoint(default, window);
            var actions = Get<Button>("Verify").TranslatePoint(default, window);
            Assert.True(history?.X > actions?.X + Get<Button>("Verify").Bounds.Width);
            Assert.True(Get<TextBlock>("PracticeTitle").TranslatePoint(default, window)?.X >
                Get<Border>("Preview").TranslatePoint(default, window)?.X + Get<Border>("Preview").Bounds.Width);
            if (Environment.GetEnvironmentVariable("PFS_HOLD") is string path) shot.Save(path);
            Get<ComboBox>("Labels").SelectedIndex = 2;
            Assert.Single(Get<StackPanel>("History").Children);
            Get<ComboBox>("Labels").SelectedIndex = 0;
            Assert.Equal(6, Get<StackPanel>("History").Children.Count);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.False(Get<Button>("Receive").IsEnabled);
            Assert.Equal("Unverified", Get<TextBlock>("Status").Text);
            Get<CheckBox>("Offline").IsChecked = false;
            Click("Move");
            Get<TextBox>("Scan").Text = "SK-701";
            window.UpdateLayout();
            Click("Receive");
            Click("Verify");
            Assert.Equal("Available", Get<TextBlock>("Status").Text);
            Click("Restart");
            Assert.Equal("Needs confirmation", Get<TextBlock>("Status").Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void PracticeStartsOfflineWithExplorerAndLeavesCatalogAlone()
    {
        var explorer = new Explorer();
        explorer.Show();
        try
        {
            var search = explorer.FindControl<TextBox>("Query")!;
            search.Text = "SW-109";
            var offline = explorer.FindControl<CheckBox>("Offline")!;
            offline.IsChecked = true;
            explorer.FindControl<Button>("Practice")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var window = Assert.IsType<HoldPractice>(Assert.Single(explorer.OwnedWindows));
            var simulated = window.FindControl<CheckBox>("Offline")!;
            Assert.True(simulated.IsChecked);
            simulated.IsChecked = false;
            window.FindControl<Button>("Verify")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.FindControl<Button>("Phone")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.FindControl<Button>("Exit")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Empty(explorer.OwnedWindows);
            Assert.True(offline.IsChecked);
            Assert.Equal("SW-109", search.Text);
            Assert.Equal("Needs confirmation", explorer.FindControl<TextBlock>("Totals")!.Text);
        }
        finally { explorer.Close(); }
    }

    [Theory]
    [InlineData(ReportMissing, Inspection.Missing)]
    [InlineData(ReportWrongLabel, Inspection.WrongLabel)]
    [InlineData(ReportDamage, Inspection.Damaged)]
    public void AFailedCheckBlocksTheCopyWithoutCancelingTheHold(CopyAction report, Inspection check)
    {
        Apply(Verify, PhoneHold, report);
        var copy = ledger.Read(Print);
        Assert.Equal(check, copy.Check);
        Assert.True(copy.HasProblem);
        Assert.False(copy.Checked);
        Assert.Equal(Claim.Phone, copy.Commitment);
        Assert.False(copy.CanOffer);
        foreach (var action in new[] { Verify, Sell, Dispatch, Arrive, BuyerReturn, ReportDamage })
            Assert.Equal(InvalidStep, ledger.TryApply(Print, action, false));
        Assert.Equal(3, ledger.History(Print).Length);
        Assert.Equal(Offline, ledger.TryApply(Print, Resolve, true));
        Apply(Resolve);
        Assert.True(ledger.Read(Print).NeedsReview);
        Assert.Equal(InvalidStep, ledger.TryApply(Print, Sell, false));
        Apply(Verify);
        Assert.False(ledger.Read(Print).NeedsReview);
        Assert.Equal(Claim.Phone, ledger.Read(Print).Commitment);
        Assert.False(ledger.Read(Print).CanOffer);
        Apply(Sell);
        Assert.Equal(InvalidStep, ledger.TryApply(Print, report, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CancellationCannotClearAProblemOrSkipReinspection(bool cancelFirst)
    {
        Apply(Verify, CounterHold, ReportDamage);
        if (cancelFirst)
        {
            Apply(Cancel);
            Assert.True(ledger.Read(Print).HasProblem);
            Assert.Equal(InvalidStep, ledger.TryApply(Print, Verify, false));
            Apply(Resolve);
        }
        else Apply(Resolve, Cancel);
        Assert.Equal(Inspection.Recheck, ledger.Read(Print).Check);
        Assert.Equal(CheckFirst, ledger.TryApply(Print, PhoneHold, false));
        Apply(ReportMissing, Resolve, Verify);
        Assert.True(ledger.Read(Print).CanOffer);
        Assert.Empty(ledger.History(Proof));
    }

    [Fact]
    public void OnlyGalleryCopiesCanBeFlaggedInThisExercise()
    {
        Apply(ReportMissing, Resolve, Verify, PhoneHold);
        Transfer(Place.Workshop);
        Assert.Equal(InvalidStep, ledger.TryApply(Print, ReportDamage, false));
        Transfer(Place.Gallery);
        Apply(ReportWrongLabel);
        Assert.True(ledger.Read(Print).HasProblem);
        Assert.Equal(Claim.Phone, ledger.Read(Print).Commitment);
    }

    [AvaloniaFact]
    public void ReviewCyclesThroughFlaggedCopiesAndPendingRechecks()
    {
        var window = new HoldPractice();
        window.Show();
        try
        {
            T Get<T>(string name) where T : Control => window.FindControl<T>(name)!;
            void Click(string name)
            {
                var button = Get<Button>(name);
                Assert.True(button.IsEnabled && button.IsEffectivelyVisible);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            var reason = Get<ComboBox>("Reason");
            var labels = Get<ComboBox>("Labels");
            var review = Get<Button>("Review");
            Click("Verify");
            Click("Phone");
            reason.SelectedIndex = 2;
            Click("Report");
            Assert.Equal("Blocked", Get<TextBlock>("Status").Text);
            Assert.Equal("Phone hold", Get<TextBlock>("Commitment").Text);
            Assert.False(Get<Button>("Sell").IsEnabled);
            Assert.True(Get<TextBlock>("ReviewHere").IsVisible);
            Assert.False(review.IsVisible);
            using var image = window.CaptureRenderedFrame();
            Assert.NotNull(image);
            if (Environment.GetEnvironmentVariable("PFS_CHECK") is string path) image.Save(path);
            labels.SelectedIndex = 1;
            reason.SelectedIndex = 0;
            labels.SelectedIndex = 2;
            Assert.Equal(-1, reason.SelectedIndex);
            Assert.False(Get<Button>("Report").IsEnabled);
            reason.SelectedIndex = 1;
            Click("Report");
            Assert.Equal("Review 2 copies", review.Content);
            Click("Review");
            Assert.Equal(0, labels.SelectedIndex);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.False(Get<Button>("ResolveIssue").IsEnabled);
            Assert.Equal("Unverified", Get<TextBlock>("Status").Text);
            Get<CheckBox>("Offline").IsChecked = false;
            Click("CancelHold");
            Click("ResolveIssue");
            Assert.Equal("Review 2 copies", review.Content);
            Click("Verify");
            Assert.Equal("Review 1 copy", review.Content);
            Click("Review");
            Assert.Equal(2, labels.SelectedIndex);
            Assert.Equal("Label mismatch", Get<TextBlock>("Checked").Text);
            Click("Restart");
            Assert.False(review.IsVisible);
        }
        finally { window.Close(); }
    }
}
