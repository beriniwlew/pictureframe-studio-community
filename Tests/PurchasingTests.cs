using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PictureFrame;
using Xunit;
using static PictureFrame.CopyAction;

public sealed class PurchasingTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    private CopyJournal Journal => new(directory.FullName);
    private static readonly CopyKey[] Keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
    private static readonly string Supplier = PrintPurchase.Suppliers[0];
    public void Dispose() => directory.Delete(true);

    [Fact]
    public void SameNumberInAnotherRunIsDistinctAndReceiptIsExact()
    {
        var shop = Journal;
        var order = shop.Order(Kind.Numbered, 9, Supplier, 80);
        var proof = shop.Order(Kind.Proof, 9, Supplier, 125);
        Assert.Throws<InvalidOperationException>(() => shop.Order(Kind.Numbered, 9, Supplier, 95));
        Assert.Throws<InvalidOperationException>(() => shop.Order(Kind.Numbered, 7, Supplier, 80));
        Assert.Throws<InvalidOperationException>(() => shop.Order(Kind.Proof, 11, Supplier, 80));
        Assert.Throws<InvalidOperationException>(() => shop.Receive(order, "AP 9/10", 85));
        Assert.Throws<InvalidOperationException>(() => shop.Receive(order, "9/60", -1));
        Assert.Equal(3, shop.Read(Keys).Prints.Count);
        Assert.Equal(new StockReview(0,2,1,1), shop.ReviewPurchases().Review(Kind.Numbered, 4));
        shop.CancelOrder(proof);
        Assert.Throws<InvalidOperationException>(() => shop.Receive(proof, "AP 9/10", 125));
        var replacement = shop.Order(Kind.Proof, 9, Supplier, 130);
        Assert.NotEqual(proof.Id, replacement.Id);
        var received = shop.Receive(order, "9/60", 85);
        Assert.Throws<InvalidOperationException>(() => shop.CancelOrder(order));
        Assert.Throws<InvalidOperationException>(() => shop.Order(Kind.Numbered, 9, Supplier, 95));
        var stock = Journal.ReviewPurchases();
        Assert.Equal(new StockReview(0,3,0,1), stock.Review(Kind.Numbered, 4));
        Assert.Equal(new StockReview(0,1,1,0), stock.Review(Kind.Proof, 2));
        Assert.Equal(4, stock.Ledger.Prints.Count);
        Assert.Equal(received.Cost, stock.Ledger.Read(order.Key).Figures);
        Assert.False(stock.Ledger.Read(order.Key).CanOffer);
    }

    [Fact]
    public void ReceiptFollowsOneCopyThroughFramingAndSale()
    {
        var shop = Journal;
        var order = shop.Order(Kind.Numbered, 10, Supplier, 80);
        var receipt = shop.Receive(order, "10/60", 85);
        var ledger = Journal.Read(Keys);
        void Step(CopyAction action, Place? target = null, GalleryFrame? frame = null, PrintFinance? figures = null)
        {
            var (updated, result) = Journal.Apply(Keys, ledger, receipt.Key, action, target, receipt.Key.Label, frame, figures);
            Assert.Equal(Outcome.Applied, result);
            ledger = updated;
        }
        Assert.Equal(Outcome.CheckFirst, Journal.Apply(Keys, ledger, receipt.Key, PhoneHold).Result);
        Step(Verify);
        Assert.Equal(1, shop.ReviewPurchases().Review(Kind.Numbered, 3).Available);
        Step(PhoneHold);
        Assert.Equal(1, shop.ReviewPurchases().Review(Kind.Numbered, 3).Shortfall);
        Step(Dispatch, Place.Workshop);
        Step(Arrive, Place.Workshop);
        Step(StartFrame, frame: new GalleryFrame(receipt.Print, false, 35, 10, 8, 5, 2));
        Step(FinishFrame);
        Step(PassFrame);
        Step(Dispatch, Place.Gallery);
        Step(Arrive, Place.Gallery);
        Step(Verify);
        Step(Sell, figures: receipt.Cost with { Materials = 60, Sale = 245 });
        var report = new ProfitReport(ledger.Prints.Select(p => ProfitRow.From(p, ledger)), DateOnly.FromDateTime(DateTime.Today));
        Assert.Equal(100, report.Total.Profit);
        Assert.Equal(1, report.Total.Sold);
        Assert.Equal(3, report.Total.Unsold);
        Assert.Equal(receipt.Print, Journal.Read(Keys).Read(receipt.Key).Frame!.Print);
    }

    [Fact]
    public async Task CompetingReceiversCreateOnePrint()
    {
        var order = Journal.Order(Kind.Numbered, 15, Supplier, 55);
        var results = await Task.WhenAll(new[] { 55, 57 }.Select(amount => Task.Run(() =>
        {
            try { Journal.Receive(order, "15/60", amount); return true; }
            catch (InvalidOperationException) { return false; }
        })));
        Assert.Single(results, ok => ok);
        var review = Journal.ReviewPurchases();
        Assert.Equal(4, review.Ledger.Prints.Count);
        Assert.Single(review.Ledger.History(order.Key));
        Assert.Equal(review.Orders[0].Actual, review.Ledger.Read(order.Key).Figures!.Acquisition);
    }

    private static void Click(Window w, string name)
    {
        var b = w.FindControl<Button>(name)!;
        Assert.True(b.IsEffectivelyEnabled && b.IsEffectivelyVisible, name);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Shot(Window w, string name)
    {
        if (Environment.GetEnvironmentVariable("PFS_PURCHASE") is not string path) return;
        Dispatcher.UIThread.RunJobs();
        using var pass = w.CaptureRenderedFrame();
        using var image = w.CaptureRenderedFrame();
        image!.Save(Path.Combine(path, name + ".png"));
    }

    [AvaloniaFact]
    public void ReceiveThenOpenTheNewCopyAndTraceItsCost()
    {
        var w = new HoldPractice(false, Journal, new PracticeBook(directory.FullName));
        w.Show();
        try
        {
            Click(w, "Purchasing");
            var p = Assert.IsType<PurchaseWindow>(Assert.Single(w.OwnedWindows));
            var left = p.FindControl<Border>("OrderPanel")!.Bounds;
            var right = p.FindControl<Border>("ReceiptPanel")!.Bounds;
            Assert.True(left.Width > 0 && right.Width > 0 && left.Right <= right.Left);
            p.FindControl<TextBox>("Number")!.Text = "9";
            p.FindControl<TextBox>("Expected")!.Text = "80";
            Click(p, "Order");
            p.FindControl<TextBox>("Mark")!.Text = "8/60";
            p.FindControl<TextBox>("Actual")!.Text = "82";
            Click(p, "Receive");
            Assert.Contains("does not match", p.FindControl<TextBlock>("Message")!.Text);
            p.FindControl<TextBox>("Mark")!.Text = "9/60";
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("$2.00 above", p.FindControl<TextBlock>("Variance")!.Text);
            Shot(p, "invoice");
            Click(p, "Receive");
            Shot(p, "receipt");
            Click(p, "OpenPrint");
            Assert.Contains("9/60", w.FindControl<ComboBox>("Labels")!.SelectedItem!.ToString());
            Assert.Contains("$82.00", w.FindControl<TextBlock>("FinanceSummary")!.Text);
            Assert.Contains(w.FindControl<StackPanel>("History")!.Children.OfType<TextBlock>(),
                t => t.Text!.Contains(Supplier) && t.Text.Contains("PO-001"));
            Click(w, "Verify");
            Click(w, "Profitability");
            var dashboard = Assert.IsType<ProfitWindow>(Assert.Single(w.OwnedWindows));
            Assert.Equal("$82.00", dashboard.FindControl<TextBlock>("Stock")!.Text);
            Click(dashboard, "Done");
        }
        finally { w.Close(); }
    }
}
