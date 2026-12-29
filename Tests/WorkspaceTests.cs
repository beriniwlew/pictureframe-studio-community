using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    private WorkspaceWindow Workspace()
    {
        var w = new WorkspaceWindow(new CopyJournal(dir.FullName), Folder, dir.FullName);
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    private static void PressTile(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static Button FindRow(WorkspaceWindow w, string match) =>
        w.FindControl<StackPanel>("Rows")!.Children.OfType<Button>().Single(b => ((string)b.Tag!).Contains(match));

    private static void WorkspaceShot(Window w, string name)
    {
        if (Environment.GetEnvironmentVariable("PFS_WORKSPACE") is not string path) return;
        Dispatcher.UIThread.RunJobs();
        using var pass = w.CaptureRenderedFrame();
        using var image = w.CaptureRenderedFrame();
        image!.Save(Path.Combine(path, name + ".png"));
    }

    [AvaloniaFact]
    public void WorkspaceReturnsToTheSameSearchAndSavesOnlyTheSelectedProof()
    {
        var w = Workspace();
        WorkspaceShot(w, "home");
        var search = w.FindControl<TextBox>("Search")!;
        search.Text = "sk-703";
        Dispatcher.UIThread.RunJobs();
        PressTile(FindRow(w, "AP 7/10"));
        var copy = Assert.IsType<HoldPractice>(Assert.Single(w.OwnedWindows));
        Assert.Equal(2, copy.FindControl<ComboBox>("Labels")!.SelectedIndex);
        PressTile(copy.FindControl<Button>("Verify")!);
        copy.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("sk-703", search.Text);
        Assert.Contains("Available", (string)FindRow(w, "SK-703").Tag!);
        var nav = w.FindControl<StackPanel>("Nav")!;
        Assert.Equal(8, nav.Children.Count);
        foreach (var b in nav.Children.OfType<Button>()) PressTile(b);
        PressTile((Button)nav.Children[2]);
        Assert.Contains("Needs confirmation", (string)FindRow(w, "SK-701").Tag!);
        w.Width = 990;
        w.Height = 630;
        WorkspaceShot(w, "inventory");
        w.Close();
    }

    [AvaloniaFact]
    public void SearchOpensExactCollectorAndPurchase()
    {
        var journal = new CopyJournal(dir.FullName);
        journal.Order(Kind.Numbered, 9, PrintPurchase.Suppliers[0], 100);
        journal.ChangeInterest(new("C03", "10/60"), true);
        var order = journal.Order(Kind.Numbered, 10, PrintPurchase.Suppliers[1], 90);
        var w = Workspace();
        var search = w.FindControl<TextBox>("Search")!;
        search.Text = "Willow";
        Dispatcher.UIThread.RunJobs();
        PressTile(FindRow(w, "Willow"));
        PressTile(FindRow(w, "Collector   ·   C03"));
        var people = Assert.IsType<CollectorsWindow>(Assert.Single(w.OwnedWindows));
        Assert.Equal(2, people.FindControl<ComboBox>("Person")!.SelectedIndex);
        Assert.Equal("10/60", people.FindControl<ComboBox>("Mark")!.SelectedItem);
        Assert.False(people.FindControl<Button>("Hold")!.IsEnabled);
        people.Close();
        Dispatcher.UIThread.RunJobs();
        search.Text = order.Reference;
        Dispatcher.UIThread.RunJobs();
        PressTile(FindRow(w, order.Reference));
        var purchase = Assert.IsType<PurchaseWindow>(Assert.Single(w.OwnedWindows));
        Assert.Contains(order.Reference, purchase.FindControl<ComboBox>("OpenOrders")!.SelectedItem!.ToString());
        journal.Order(Kind.Numbered, 11, PrintPurchase.Suppliers[0], 100);
        PressTile(purchase.FindControl<Button>("RefreshOrders")!);
        Assert.Contains(order.Reference, purchase.FindControl<ComboBox>("OpenOrders")!.SelectedItem!.ToString());
        purchase.Close();
        w.Close();
    }

    [AvaloniaFact]
    public void QueueKeepsPaidJobsUntilReleaseAndRoutesTheCorrectTicket()
    {
        var first = AtWorkshop("Blue hills", 1);
        var job = AtWorkshop("Sunset", 3);
        FinishForPickup(job);
        Folder.Jobs.Pickup(AtCounter(Item(job), PickupAction.Settle), job.Request.Claim);
        var w = Workspace();
        WorkspaceShot(w, "queue");
        PressTile(FindRow(w, "Paid, awaiting release"));
        var jobs = Assert.IsType<JobsWindow>(Assert.Single(w.OwnedWindows));
        Assert.Equal(1, jobs.FindControl<ListBox>("Tickets")!.SelectedIndex);
        PressTile(jobs.FindControl<Button>("Refresh")!);
        Assert.Equal(1, jobs.FindControl<ListBox>("Tickets")!.SelectedIndex);
        jobs.Close();
        Dispatcher.UIThread.RunJobs();
        Folder.Jobs.Pickup(AtCounter(Item(job), PickupAction.Release), job.Request.Claim);
        PressTile(w.FindControl<Button>("ReloadButton")!);
        Assert.DoesNotContain(w.FindControl<StackPanel>("Rows")!.Children.OfType<Button>(),
            b => ((string)b.Tag!).Contains(job.Ticket));
        PressTile(FindRow(w, first.Ticket));
        Assert.IsType<WorkshopWindow>(Assert.Single(w.OwnedWindows)).Close();
        w.Close();
        Assert.Equal(-1, new JobsWindow(Folder, selected: 999).FindControl<ListBox>("Tickets")!.SelectedIndex);
        Assert.Equal(-1, new WorkshopWindow(Folder.Jobs, 999).FindControl<ListBox>("Tickets")!.SelectedIndex);
    }

    [AvaloniaFact]
    public void BrokenGalleryDoesNotHideCustomerWork()
    {
        var job = AtWorkshop();
        File.WriteAllText(Path.Combine(dir.FullName, "copies-v6.db"), "bad file");
        var w = Workspace();
        Assert.Contains("Gallery records unavailable", w.FindControl<TextBlock>("Warning")!.Text);
        Assert.False(w.FindControl<Border>("Spotlight")!.IsVisible);
        Assert.True(FindRow(w, job.Ticket).IsEnabled);
        w.Close();
    }

    [AvaloniaFact]
    public void SoldCopyLeavesQueueAndActiveHoldWinsOverPurchase()
    {
        var j = new CopyJournal(dir.FullName);
        var keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
        void Apply(int n, CopyAction action, string? who = null, PrintFinance? figures = null) =>
            Assert.Equal(Outcome.Applied, j.Apply(keys, j.Read(keys), keys[n], action,
                collectorId: who, figures: figures).Result);
        Apply(0, CopyAction.Verify);
        Apply(0, CopyAction.PhoneHold, "C01");
        Apply(0, CopyAction.Sell, figures: new(80, 0, 0, 0, 0, 120));
        Apply(1, CopyAction.Verify);
        Apply(1, CopyAction.PhoneHold, "C01");
        Assert.Equal("8/60", j.Collectors().PreferredMark(Collector.Samples[0]));
        var w = Workspace();
        Assert.DoesNotContain(w.FindControl<StackPanel>("Rows")!.Children.OfType<Button>(),
            b => ((string)b.Tag!).Contains("SK-701"));
        PressTile((Button)w.FindControl<StackPanel>("Nav")!.Children[6]);
        PressTile(FindRow(w, "Direct profit $40.00"));
        var copy = Assert.IsType<HoldPractice>(Assert.Single(w.OwnedWindows));
        Assert.IsType<PrintFinanceWindow>(Assert.Single(copy.OwnedWindows)).Close();
        copy.Close();
        w.Close();
    }

    [AvaloniaFact]
    public void GlossaryCanBeConsultedWithoutLeavingTheCurrentEditor()
    {
        var w = Workspace();
        w.KeyPress(Key.D3, RawInputModifiers.Control, PhysicalKey.Digit3, "3");
        Assert.Equal("Artwork & inventory", w.FindControl<TextBlock>("Heading")!.Text);
        PressTile(FindRow(w, "SK-802"));
        var copy = Assert.IsType<HoldPractice>(Assert.Single(w.OwnedWindows));
        copy.KeyPress(Key.F1, RawInputModifiers.None, PhysicalKey.F1, "");
        Dispatcher.UIThread.RunJobs();
        var help = Assert.IsType<GlossaryWindow>(Assert.Single(copy.OwnedWindows));
        Assert.True(help.FindControl<StackPanel>("Definitions")!.Children.Count >= 110);
        help.FindControl<TextBox>("Query")!.Text = "hold";
        Dispatcher.UIThread.RunJobs();
        WorkspaceShot(help, "glossary");
        Assert.Contains("Hold / reserved", ((TextBlock)((StackPanel)((Border)help.FindControl<StackPanel>("Definitions")!
            .Children[0]).Child!).Children[1]).Text);
        help.Close();
        Assert.Equal(1, copy.FindControl<ComboBox>("Labels")!.SelectedIndex);
        copy.Close();
        w.Close();
    }

    [AvaloniaFact]
    public void KeepEditingPreservesTheCurrentEstimate()
    {
        var w = Workspace();
        PressTile(w.FindControl<Button>("Primary")!);
        var counter = Assert.IsType<CounterWindow>(Assert.Single(w.OwnedWindows));
        var width = counter.FindControl<TextBox>("OpeningWidth")!;
        width.Text = "25";
        counter.Close();
        Dispatcher.UIThread.RunJobs();
        var prompt = Assert.Single(counter.OwnedWindows);
        prompt.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.True(counter.IsVisible);
        Assert.Equal("25", width.Text);
        PressTile(counter.FindControl<Button>("Reset")!);
        var reset = Assert.Single(counter.OwnedWindows);
        reset.Close(true);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("20", width.Text);
        counter.Close();
        w.Close();
    }
}
