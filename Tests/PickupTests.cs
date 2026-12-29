using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Microsoft.Data.Sqlite;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    private void FinishForPickup(FramingJob job)
    {
        Folder.Jobs.Prepare(Check(job));
        Do(job, WorkAction.Start, WorkAction.Finish, WorkAction.Fail, WorkAction.Finish, WorkAction.Pass);
        ToCounter(job);
    }

    private static PickupRequest AtCounter(WorkshopTicket ticket, PickupAction action) =>
        new(Guid.NewGuid(), ticket.Job.Number, ticket.Intake.State.Version, ticket.Checks.Count,
            ticket.Work.Count, action, ticket.Job.Tag, "Finch",
            action == PickupAction.Settle ? ticket.Remaining : 0, action == PickupAction.Release);

    [Fact]
    public void PaymentNeedsExactBalanceClaimAndTag()
    {
        var job = AtWorkshop();
        var claim = job.Request.Claim;
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(AtCounter(Item(job), PickupAction.Settle), claim));
        FinishForPickup(job);
        var payment = AtCounter(Item(job), PickupAction.Settle);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(payment, "WRONG"));
        foreach (var bad in new[] { payment with { Amount = payment.Amount - .01m },
            payment with { Amount = payment.Amount + .01m }, payment with { Staff = " " },
            payment with { Tag = "OTHER" }, AtCounter(Item(job), PickupAction.Release) })
            Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(bad, claim));
        Assert.Null(Item(job).Settlement);
        Folder.Jobs.Pickup(payment, claim);
        Assert.Equal(0, Folder.Jobs.Pickup(payment, claim).Remaining);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(payment with { Operation = Guid.NewGuid() }, claim));
        Assert.False(Item(job).Completed);
    }

    [Fact]
    public void NewDamageAfterVerificationStopsReleaseAndKeepsPayment()
    {
        var job = AtWorkshop();
        FinishForPickup(job);
        var settled = Folder.Jobs.Pickup(AtCounter(Item(job), PickupAction.Settle), job.Request.Claim);
        var release = AtCounter(settled, PickupAction.Release);
        Folder.Jobs.VerifyRelease(release, job.Request.Claim);
        Damage(job);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(release, job.Request.Claim));
        var reopened = Item(job);
        Assert.False(reopened.Completed);
        Assert.False(reopened.PickupReady);
        Assert.Equal(0, reopened.Remaining);
    }

    [Fact]
    public void FullDepositNeverCreatesASecondPaymentAndReleaseIsFinal()
    {
        var request = Create();
        var job = Folder.Jobs.Accept(request with { Deposit = request.Review.Design.Estimate.Total });
        Folder.Jobs.Record(Receipt(job) with { Location = IntakePlace.Workshop });
        FinishForPickup(job);
        var release = AtCounter(Item(job), PickupAction.Release);
        var claim = request.Claim;
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(AtCounter(Item(job), PickupAction.Settle), claim));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(release with { HandoffConfirmed = false }, claim));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(release, "OTHER"));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(release with { Tag = "OTHER" }, claim));
        var first = Folder.Jobs.Pickup(release, claim);
        Assert.Equal(first.Release, Folder.Jobs.Pickup(release, claim).Release);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Pickup(release with { Operation = Guid.NewGuid() }, claim));
        Assert.Throws<SqliteException>(() => Damage(job));
        Assert.Null(Item(job).Settlement);
        Assert.Equal("Picked up", Item(job).Status);
    }

    [Fact]
    public void InterruptedReleasePreservesPaidTicket()
    {
        var job = AtWorkshop();
        FinishForPickup(job);
        var paid = Folder.Jobs.Pickup(AtCounter(Item(job), PickupAction.Settle), job.Request.Claim);
        var release = AtCounter(paid, PickupAction.Release);
        using var db = OpenPractice();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "CREATE TRIGGER stop AFTER INSERT ON pickup_entries BEGIN SELECT RAISE(ABORT,'interrupted'); END";
        cmd.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => Folder.Jobs.Pickup(release, job.Request.Claim));
        Assert.True(Item(job).PickupReady);
        Assert.Equal(0, Item(job).Remaining);
        cmd.CommandText = "DROP TRIGGER stop";
        cmd.ExecuteNonQuery();
        Assert.True(Folder.Jobs.Pickup(release, job.Request.Claim).Completed);
    }

    [AvaloniaFact]
    public void DesignToCollectionWithInterruptedHandoffAndPrintableReceipt()
    {
        var counter = new CounterWindow(Folder);
        counter.Show();
        try
        {
            Press(counter, "SaveDesign");
            Press(counter, "ReviewJob");
            var review = Assert.IsType<JobsWindow>(Assert.Single(counter.OwnedWindows));
            review.FindControl<TextBox>("Alias")!.Text = "River";
            review.FindControl<TextBox>("Piece")!.Text = "Harbor watercolor";
            review.FindControl<TextBox>("Claim")!.Text = "BLUE-14";
            review.FindControl<CalendarDatePicker>("Due")!.SelectedDate = DateTime.Today.AddDays(7);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            review.FindControl<TextBox>("Deposit")!.Text = "100";
            review.FindControl<CheckBox>("Confirmed")!.IsChecked = true;
            Press(review, "Accept");
            review.Close();
        }
        finally { counter.Close(); }

        var job = Assert.Single(Folder.Jobs.List());
        Folder.Jobs.Record(Receipt(job) with { Location = IntakePlace.Workshop });
        FinishForPickup(job);
        Folder.SavePricing(0, PricingRules.Sample with { Hourly = 99 });
        var jobs = new JobsWindow(Folder);
        jobs.Show();
        try
        {
            PickupWindow Open()
            {
                Press(jobs, "Pickup");
                return Assert.IsType<PickupWindow>(Assert.Single(jobs.OwnedWindows));
            }
            var w = Open();
            T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
            void Identify()
            {
                Find<TextBox>("Claim").Text = job.Request.Claim;
                Find<TextBox>("TagEntry").Text = job.Tag;
                Find<TextBox>("Staff").Text = "Finch";
            }
            Assert.DoesNotContain(job.Request.Claim, jobs.FindControl<TextBlock>("Custody")!.Text);
            Identify();
            Find<TextBox>("Amount").Text = job.Request.Balance.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Press(w, "Submit");
            Assert.Equal("$0.00", Find<TextBlock>("Balance").Text);
            Assert.Throws<InvalidOperationException>(() => w.CreateReceipt());
            w.Close();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            w = Open();
            Identify();
            Press(w, "Submit");
            Assert.True(Find<CheckBox>("Handoff").IsVisible);
            Assert.False(Item(job).Completed);
            Find<CheckBox>("Handoff").IsChecked = true;
            var path = Environment.GetEnvironmentVariable("PFS_PICKUP");
            if (path != null)
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                using var frame = w.CaptureRenderedFrame();
                frame!.Save(Path.Combine(path, "pickup.png"));
            }
            Press(w, "Submit");
            Assert.True(Item(job).Completed, Find<TextBlock>("Message").Text);
            w.Close();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.False(jobs.FindControl<Button>("MovePiece")!.IsVisible);
            Assert.Contains("Picked up", jobs.FindControl<TextBlock>("Custody")!.Text);
            w = Open();
            var pdf = w.CreateReceipt();
            Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
            if (path != null) File.WriteAllBytes(Path.Combine(path, "Practice-receipt.pdf"), pdf);
            w.Close();
        }
        finally { jobs.Close(); }
    }
}
