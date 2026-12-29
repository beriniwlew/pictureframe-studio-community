using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;

public class CollectorTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    private CopyJournal Journal => new(directory.FullName);
    private static readonly CopyKey[] Keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
    private static readonly CopyKey Key = Keys[0];
    private static readonly PrintFinance Sale = new(80, 70, 2, 25, 0, 340);
    public void Dispose() => directory.Delete(true);

    private void Step(CopyAction action, string? id = null, PrintFinance? money = null, Place? dest = null,
        GalleryFrame? frame = null)
    {
        var result = Journal.Apply(Keys, Journal.Read(Keys), Key, action, dest, Key.Label, frame, money, id);
        Assert.Equal(Outcome.Applied, result.Result);
    }

    [Fact]
    public void InterestSurvivesPurchaseAndReceiptWithoutReservingOrMixingProofs()
    {
        Assert.False(Journal.ChangeInterest(new("unknown", "9/60"), true));
        Assert.False(Journal.ChangeInterest(new("C01", "AP 11/10"), true));
        Assert.True(Journal.ChangeInterest(new("C01", "9/60"), true));
        Assert.False(Journal.ChangeInterest(new("C01", "9/60"), true));
        Assert.True(Journal.ChangeInterest(new("C02", "AP 9/10"), true));
        Assert.Equal("Not on file", Journal.Collectors().Status("9/60"));
        var po = Journal.Order(Kind.Numbered, 9, PrintPurchase.Suppliers[0], 80);
        Assert.Equal("On order", Journal.Collectors().Status("9/60"));
        Journal.Receive(po, "9/60", 85);
        var book = Journal.Collectors();
        Assert.Contains("Needs confirmation", book.Status("9/60"));
        Assert.Equal("C01", Assert.Single(book.Waiting("9/60")).Id);
        Assert.Equal("C02", Assert.Single(book.Waiting("AP 9/10")).Id);
        Assert.Equal(Claim.None, book.Stock.Ledger.Read(po.Key).Commitment);
        Assert.Equal(Outcome.CheckFirst, Journal.Apply(Keys, book.Stock.Ledger, po.Key, PhoneHold, collectorId:"C01").Result);
    }

    [Fact]
    public void RevisedSaleReturnAndResaleKeepBuyersSeparate()
    {
        Journal.ChangeInterest(new("C01","Eden Lake"), true);
        Journal.ChangeInterest(new("C01","7/60"), true);
        Journal.ChangeInterest(new("C02","7/60"), true);
        Step(Verify);
        var stale = Journal.Read(Keys);
        Step(PhoneHold, "C01");
        Assert.Equal(Outcome.Changed, Journal.Apply(Keys, stale, Key, PhoneHold, collectorId:"C02").Result);
        Step(Dispatch, dest:Place.Workshop);
        Step(Arrive, dest:Place.Workshop);
        Step(StartFrame, frame:new(GalleryPrint.Samples[0], true, 35, 12, 8, 4, 1));
        Step(FinishFrame);
        Step(PassFrame);
        Step(Dispatch, dest:Place.Gallery);
        Step(Arrive, dest:Place.Gallery);
        Step(Verify);
        Step(Sell, money:Sale);
        Assert.False(Journal.ChangeInterest(new("C01","7/60"), true));
        Assert.Equal("C02", Assert.Single(Journal.Collectors().Waiting("7/60")).Id);
        Assert.Contains(new Interest("C01","Eden Lake"), Journal.Collectors().Interests);
        Step(RecordFigures, money:Sale with { Sale = 330 });
        Step(BuyerReturn);
        Assert.Null(Journal.Read(Keys).Read(Key).CollectorId);
        Step(Verify);
        Step(CounterHold, "C02");
        Step(Sell, money:Sale with { Sale = 410 });
        var book = Journal.Collectors();
        var first = Assert.Single(book.Activity("C01"));
        Assert.True(first.Returned);
        Assert.Equal(330, first.Last.Figures!.Sale);
        Assert.Contains("Suede IS-01", first.Finish);
        var next = Assert.Single(book.Activity("C02"));
        Assert.False(next.Returned);
        Assert.Equal(410, next.Last.Figures!.Sale);
        Assert.Empty(book.Waiting("7/60"));
        Assert.Empty(book.Activity("C03"));
    }

    [Fact]
    public void CancellationClearsLinkWithoutDiscardingInterestOrAttributingAnonymousSales()
    {
        Journal.ChangeInterest(new("C01","7/60"), true);
        Step(Verify);
        Assert.Equal(Outcome.InvalidStep, Journal.Apply(Keys, Journal.Read(Keys), Key, PhoneHold, collectorId:"bad").Result);
        Step(PhoneHold, "C01");
        Step(Cancel);
        Step(Verify);
        Step(CounterHold);
        Step(Sell, money:Sale);
        Assert.Empty(Journal.Collectors().Activity("C01"));
        Assert.Single(Journal.Collectors().Waiting("7/60"));
    }

    private static void Click(Button b)
    {
        Assert.True(b.IsEffectivelyEnabled && b.IsEffectivelyVisible);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void SelectedCollectorAndNumberReachTheSaleScreen()
    {
        Step(Verify);
        var w = new HoldPractice(false, Journal, new PracticeBook(directory.FullName));
        w.Show();
        try
        {
            Click(w.FindControl<Button>("Collectors")!);
            var c = Assert.IsType<CollectorsWindow>(Assert.Single(w.OwnedWindows));
            var alias = c.FindControl<ComboBox>("Person")!;
            var mark = c.FindControl<ComboBox>("Mark")!;
            Click(c.FindControl<StackPanel>("Artists")!.Children.OfType<CheckBox>().First());
            Assert.Contains(new Interest("C01", "Eden Lake"), Journal.Collectors().Interests);
            Click(c.FindControl<Button>("Request")!);
            alias.SelectedIndex = 1;
            Click(c.FindControl<Button>("Request")!);
            alias.SelectedIndex = 0;
            mark.SelectedItem = "AP 7/10";
            Assert.False(c.FindControl<Button>("Hold")!.IsEnabled);
            mark.SelectedItem = "7/60";
            Click(c.FindControl<Button>("Hold")!);
            Assert.False(c.FindControl<Button>("Hold")!.IsEnabled);
            Assert.Contains("Aspen, Cedar", c.FindControl<TextBlock>("Waiting")!.Text);
            if (Environment.GetEnvironmentVariable("PFS_COLLECTORS") is string path)
            {
                using var first = c.CaptureRenderedFrame();
                using var image = c.CaptureRenderedFrame();
                image!.Save(path);
            }
            Click(c.FindControl<Button>("OpenCopy")!);
            Assert.Contains("Aspen", w.FindControl<TextBlock>("Commitment")!.Text);
            Click(w.FindControl<Button>("Sell")!);
            var sale = Assert.IsType<PrintFinanceWindow>(Assert.Single(w.OwnedWindows));
            Assert.Contains("Aspen", sale.FindControl<TextBlock>("Heading")!.Text);
            Click(sale.FindControl<Button>("Dismiss")!);
            Assert.Equal("C01", Journal.Read(Keys).Read(Key).CollectorId);
        }
        finally { w.Close(); }
    }
}
