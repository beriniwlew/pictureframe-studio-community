using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;
using static PictureFrame.Outcome;

public class TransferTests
{
    private static readonly CopyKey Print = new("Practice", "SK-701");
    private static readonly CopyKey Proof = new("Practice", "SK-703");
    private readonly CopyLedger ledger = new([Print, Proof]);

    private Outcome Do(CopyAction action, Place? to = null, string? label = null) =>
        ledger.TryApply(Print, action, false, to, label);

    [Theory]
    [InlineData(Place.CabinetA2)]
    [InlineData(Place.CabinetB4)]
    [InlineData(Place.TravelingShow)]
    public void RequireTheCorrectDestinationAndThePhysicalLabel(Place destination)
    {
        Assert.Equal(InvalidStep, Do(Dispatch, destination));
        Assert.Equal(Applied, Do(Verify));
        Assert.Equal(Offline, ledger.TryApply(Print, Dispatch, true, destination));
        Assert.Equal(Applied, Do(Dispatch, destination));
        var sent = ledger.Read(Print);
        Assert.Equal(Place.Gallery, sent.Location);
        Assert.Equal(destination, sent.Destination);
        Assert.False(sent.CanOffer);
        Assert.Equal(CheckFirst, Do(PhoneHold));
        Assert.Equal(InvalidStep, Do(Dispatch, Place.Workshop));
        Assert.Equal(InvalidStep, Do(Verify));
        Assert.Equal(InvalidStep, Do(Arrive, Place.Workshop, Print.Label));
        Assert.Equal(LabelMismatch, Do(Arrive, destination, Proof.Label));
        Assert.Equal(LabelMismatch, Do(Arrive, destination, "7/60"));
        Assert.Equal(LabelMismatch, Do(Arrive, destination));
        Assert.Equal(Offline, ledger.TryApply(Print, Arrive, true, destination, Print.Label));
        Assert.Equal(sent, ledger.Read(Print));
        Assert.Equal(2, ledger.History(Print).Length);
        Assert.Empty(ledger.History(Proof));

        Assert.Equal(Applied, Do(Arrive, destination, " sk-701 "));
        Assert.Equal(InvalidStep, Do(Arrive, destination, Print.Label));
        var received = ledger.Read(Print);
        Assert.Null(received.Destination);
        Assert.Equal(destination, received.Location);
        Assert.False(received.Checked);
        Assert.False(received.CanOffer);
        Assert.Equal(3, ledger.History(Print).Length);
    }

    [Fact]
    public void ShowStockMustComeBackBeforeItCanBeOfferedHere()
    {
        Assert.Equal(Applied, Do(Verify));
        foreach (var target in new[] { Place.Gallery, Place.WithBuyer, Place.Workshop, (Place)999 })
            Assert.Equal(InvalidStep, Do(Dispatch, target));
        Assert.Equal(Applied, Do(Dispatch, Place.TravelingShow));
        Assert.Equal(Applied, Do(Arrive, Place.TravelingShow, Print.Label));
        Assert.Equal(CheckFirst, Do(CounterHold));
        Assert.Equal(InvalidStep, Do(Verify));
        Assert.Equal(InvalidStep, Do(Dispatch, Place.CabinetB4));
        Assert.Equal(Applied, Do(Dispatch, Place.Gallery));
        Assert.Equal(Applied, Do(Arrive, Place.Gallery, Print.Label));
        Assert.Equal(CheckFirst, Do(PhoneHold));
        Assert.Equal(Applied, Do(Verify));
        Assert.Equal(Applied, Do(PhoneHold));
    }

    [Fact]
    public void CancellationCannotRerouteAPrintAndFlagsBlockDispatch()
    {
        Assert.Equal(Applied, Do(Verify));
        Assert.Equal(Applied, Do(CounterHold));
        Assert.Equal(InvalidStep, Do(Dispatch, Place.TravelingShow));
        Assert.Equal(Applied, Do(Dispatch, Place.CabinetA2));
        Assert.Equal(Claim.Counter, ledger.Read(Print).Commitment);
        Assert.Equal(InvalidStep, Do(Sell));
        Assert.Equal(Applied, Do(Cancel));
        Assert.Equal(Place.CabinetA2, ledger.Read(Print).Destination);
        Assert.Equal(Applied, Do(Arrive, Place.CabinetA2, Print.Label));
        Assert.Equal(Applied, Do(Verify));
        Assert.Equal(Applied, Do(ReportDamage));
        Assert.Equal(InvalidStep, Do(Dispatch, Place.CabinetB4));
        Assert.Equal(Applied, Do(Resolve));
        Assert.Equal(InvalidStep, Do(Dispatch, Place.CabinetB4));
        Assert.Equal(Applied, Do(Verify));
        Assert.Equal(Applied, Do(Dispatch, Place.CabinetB4));
        Assert.Equal(Applied, Do(Arrive, Place.CabinetB4, Print.Label));
        Assert.Equal(Place.CabinetB4, ledger.Read(Print).Location);
    }

    [AvaloniaFact]
    public void ASecondCopyCannotInheritTheScan()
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
            Click("Verify");
            var destination = Get<ComboBox>("Destination");
            destination.SelectedItem = destination.Items.Single(o => o?.ToString() == "Traveling show");
            Click("Move");
            var scan = Get<TextBox>("Scan");
            scan.Text = "SK-701";
            Get<ComboBox>("Labels").SelectedIndex = 2;
            Assert.True(string.IsNullOrEmpty(scan.Text));
            Click("Transfers");
            Assert.Equal(0, Get<ComboBox>("Labels").SelectedIndex);
            scan.Text = "SK-703";
            Click("Receive");
            Assert.Contains("Wrong label", Get<TextBlock>("Hint").Text);
            Assert.Equal("Gallery", Get<TextBlock>("Location").Text);
            Assert.Equal("In transit", Get<TextBlock>("Status").Text);
            using var shot = window.CaptureRenderedFrame();
            Assert.NotNull(shot);
            if (Environment.GetEnvironmentVariable("PFS_MOVE") is string path) shot.Save(path);
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.False(scan.IsEnabled);
            Get<CheckBox>("Offline").IsChecked = false;
            scan.Focus();
            window.KeyTextInput("SK-701");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal("Traveling show", Get<TextBlock>("Location").Text);
            Assert.False(Get<Button>("Transfers").IsVisible);
        }
        finally { window.Close(); }
    }
}
