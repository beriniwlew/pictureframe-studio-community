using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;

public sealed class CopyJournalTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    private static readonly CopyKey Print = new("Practice", "SK-701");
    private static readonly CopyKey Proof = new("Practice", "SK-703");
    private static readonly CopyKey[] Keys = [Print, Proof];
    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void RestartPreservesHoldTransferInspectionSaleAndReturn()
    {
        var ledger = new CopyJournal(folder).Read(Keys);
        void Step(CopyAction action, Place? place = null, string? label = null, Outcome expected = Outcome.Applied)
        {
            var (next, result) = new CopyJournal(folder).Apply(Keys, ledger, Print, action, place, label,
                figures: action == Sell ? new(80, 70, 2, 25, 0, 325) : null);
            Assert.Equal(expected, result);
            ledger = new CopyJournal(folder).Read(Keys);
            Assert.Equal(next.History(Print), ledger.History(Print));
            Assert.Empty(ledger.History(Proof));
        }
        Step(Verify);
        Step(PhoneHold);
        Step(CounterHold, expected: Outcome.AlreadyClaimed);
        Step(Dispatch, Place.Workshop);
        Step(Arrive, Place.Workshop, Proof.Label, Outcome.LabelMismatch);
        Assert.True(ledger.Read(Print).InTransit);
        Step(Arrive, Place.Workshop, Print.Label);
        Step(Dispatch, Place.Gallery);
        Step(Arrive, Place.Gallery, Print.Label);
        Assert.Equal(Claim.Phone, ledger.Read(Print).Commitment);
        Step(Sell, expected: Outcome.InvalidStep);
        Step(Verify);
        Step(Sell);
        Step(BuyerReturn);
        Assert.False(ledger.Read(Print).CanOffer);
        Assert.Equal(9, ledger.History(Print).Length);
    }

    [Fact]
    public async Task OnlyOneWindowCanClaimTheSameVersion()
    {
        var journal = new CopyJournal(folder);
        var (snapshot, _) = journal.Apply(Keys, journal.Read(Keys), Print, Verify);
        var results = await Task.WhenAll(new[] { PhoneHold, CounterHold }.Select(action =>
            Task.Run(() => new CopyJournal(folder).Apply(Keys, snapshot, Print, action))));
        Assert.Single(results, r => r.Result == Outcome.Applied);
        Assert.Single(results, r => r.Result == Outcome.Changed);
        Assert.Equal(results[0].Ledger.History(Print), results[1].Ledger.History(Print));
        Assert.Equal(2, journal.Read(Keys).History(Print).Length);
    }

    [AvaloniaFact]
    public void ReopenedWindowShowsSavedHoldAndRejectsStaleSale()
    {
        var journal = new CopyJournal(folder);
        var first = new HoldPractice(false, journal);
        first.Show();
        static void Click(HoldPractice w, string name)
        {
            var b = w.FindControl<Button>(name)!;
            Assert.True(b.IsEnabled);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        Click(first, "Verify");
        Click(first, "Phone");
        first.Close();
        var reopened = new HoldPractice(false, journal);
        reopened.Show();
        try
        {
            Assert.Equal("Phone hold", reopened.FindControl<TextBlock>("Commitment")!.Text);
            var (canceled, _) = journal.Apply(Keys, journal.Read(Keys), Print, Cancel);
            var (verified, _) = journal.Apply(Keys, canceled, Print, Verify);
            journal.Apply(Keys, verified, Print, CounterHold);
            Click(reopened, "Sell");
            Assert.Equal("Counter hold", reopened.FindControl<TextBlock>("Commitment")!.Text);
            Assert.Contains("skipped", reopened.FindControl<TextBlock>("Hint")!.Text);
            Assert.Equal(Claim.Counter, journal.Read(Keys).Read(Print).Commitment);
        }
        finally { reopened.Close(); }
    }

    [AvaloniaFact]
    public void BadDatabaseCannotStartAFreshExercise()
    {
        var path = Path.Combine(folder, "copies-v1.db");
        File.WriteAllText(path, "broken");
        var w = new HoldPractice(false, new CopyJournal(folder));
        w.Show();
        try
        {
            Assert.False(w.FindControl<Button>("Verify")!.IsEnabled);
            Assert.False(w.FindControl<Button>("Phone")!.IsEnabled);
            Assert.Equal("Unknown", w.FindControl<TextBlock>("Location")!.Text);
            Assert.Equal("broken", File.ReadAllText(path));
        }
        finally { w.Close(); }
    }
}
