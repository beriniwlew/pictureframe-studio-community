using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    private FramingJob PreparedJob(string piece = "Harbor watercolor", int days = 3)
    {
        var job = AtWorkshop(piece, days);
        Folder.Jobs.Prepare(Check(job));
        return job;
    }

    private WorkRequest StepFor(FramingJob job, WorkAction action, string note = "Checked against design")
    {
        var t = Item(job);
        return new(Guid.NewGuid(), job.Number, t.Intake.State.Version, t.Checks.Count,
            t.Work.Count, action, job.Tag, "Sky", note);
    }

    private void Do(FramingJob job, params WorkAction[] actions)
    {
        foreach (var action in actions) Folder.Jobs.RecordWork(StepFor(job, action));
    }

    private void ToCounter(FramingJob job) =>
        Folder.Jobs.Record(Receipt(job) with { Version = Item(job).Intake.State.Version,
            Action = IntakeAction.Move, Condition = null, Location = IntakePlace.Counter });

    private void Damage(FramingJob job) =>
        Folder.Jobs.Record(Receipt(job) with { Version = Item(job).Intake.State.Version,
            Action = IntakeAction.Review, Location = null, Condition = IntakeCondition.Concern, Note = "Scratch" });

    [Fact]
    public void PassRequiresDirectHandoffAndLeavesMoneyAlone()
    {
        var job = PreparedJob();
        Do(job, WorkAction.Start, WorkAction.Progress, WorkAction.Finish, WorkAction.Pass);
        Assert.True(Item(job).AwaitingTransfer);
        Assert.False(Item(job).PickupReady);
        ToCounter(job);
        var ticket = Item(job);
        Assert.True(ticket.PickupReady);
        Assert.Empty(ticket.Allowed);
        Assert.Equal(job.Request.Balance, ticket.Job.Request.Balance);
        Assert.Equal(4, ticket.Work.Count);
        Damage(job);
        Assert.False(Item(job).PickupReady);
        Assert.Contains("Condition hold", Item(job).Status);
    }

    [Fact]
    public void DamageBetweenInspectionAndTransferBlocksPickup()
    {
        var job = PreparedJob();
        Do(job, WorkAction.Start, WorkAction.Finish, WorkAction.Pass);
        Damage(job);
        ToCounter(job);
        Assert.False(Item(job).PickupReady);
        Folder.Jobs.Record(Receipt(job) with { Version = 3, Action = IntakeAction.Review,
            Location = null, Note = "Condition rechecked" });
        Assert.False(Item(job).PickupReady);
    }

    [Fact]
    public void EarlierInspectionCannotPassReworkedPiece()
    {
        var job = PreparedJob();
        Do(job, WorkAction.Start, WorkAction.Finish);
        var delayed = StepFor(job, WorkAction.Pass);
        Assert.Throws<InvalidDataException>(() => Do(job, WorkAction.Start));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.RecordWork(StepFor(job, WorkAction.Fail, "")));
        Do(job, WorkAction.Fail);
        Do(job, WorkAction.Progress);
        Assert.NotNull(Item(job).OpenRework);
        Assert.Equal("Rework required", Item(job).Status);
        Assert.Throws<InvalidDataException>(() => Do(job, WorkAction.Pass));
        Do(job, WorkAction.Finish);
        Assert.Null(Item(job).OpenRework);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.RecordWork(delayed));
        Do(job, WorkAction.Pass, WorkAction.Rework);
        ToCounter(job);
        Assert.False(Item(job).PickupReady);
    }

    [Fact]
    public void StaleWorkCannotBypassShortageAndResumeRequiresNewFinish()
    {
        var job = PreparedJob();
        Do(job, WorkAction.Start, WorkAction.Finish);
        var pass = StepFor(job, WorkAction.Pass);
        Folder.Jobs.Prepare(Check(job) with { Result = PrepResult.Shortage, MaterialsSetAside = false, Note = "Short rail" });
        Assert.Empty(Item(job).Allowed);
        Folder.Jobs.Prepare(Check(job) with { Note = "Rail replaced" });
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.RecordWork(pass));
        Assert.Throws<InvalidDataException>(() => Do(job, WorkAction.Pass));
        Do(job, WorkAction.Resume, WorkAction.Finish, WorkAction.Pass);
        Assert.True(Item(job).AwaitingTransfer);
    }

    [Fact]
    public void StartRequiresChecksAndRetryDoesNotDuplicate()
    {
        var job = AtWorkshop();
        Assert.Throws<InvalidDataException>(() => Do(job, WorkAction.Start));
        Folder.Jobs.Prepare(Check(job));
        var start = StepFor(job, WorkAction.Start, "");
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.RecordWork(start with { Tag = job.Request.Claim }));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.RecordWork(start with { Staff = " " }));
        var saved = Folder.Jobs.RecordWork(start);
        Assert.Equal(saved, Folder.Jobs.RecordWork(start));
        Assert.Single(Item(job).Work);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.RecordWork(start with { Staff = "Other" }));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(Check(job), 0));
    }

    [AvaloniaFact]
    public void WorkshopWalkthroughAndCounterAgree()
    {
        var job = PreparedJob();
        Do(PreparedJob("North pier", 7), WorkAction.Start);
        Do(PreparedJob("Winter light", 10), WorkAction.Start, WorkAction.Finish);
        var w = new WorkshopWindow(Folder.Jobs, job.Number);
        w.Show();
        try
        {
            T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
            void Advance(int index, string note, string staff = "Sky")
            {
                Find<ComboBox>("Step").SelectedIndex = index;
                Find<TextBox>("WorkTag").Text = job.Tag;
                Find<TextBox>("Worker").Text = staff;
                Find<TextBox>("WorkNote").Text = note;
                Assert.True(Find<Button>("Record").IsEnabled);
                Press(w, "Record");
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            }
            Advance(0, "");
            Advance(1, "Frame assembled and glazed.");
            Assert.False(Find<Button>("Record").IsEnabled);
            Advance(1, "Dust under the glazing. Clean and reseal.", "Robin");
            Assert.Contains("Rework required", Find<TextBlock>("State").Text);
            if (Environment.GetEnvironmentVariable("PFS_PRODUCTION") is string path)
            {
                using var shot = w.CaptureRenderedFrame();
                shot!.Save(path);
            }
            Advance(1, "Glazing cleaned and resealed.");
            Advance(0, "Edges and glazing checked.", "Robin");
            Assert.Contains("Awaiting counter transfer", Find<TextBlock>("State").Text);
            ToCounter(job);
            Press(w, "Refresh");
            Assert.Contains("Ready for pickup", Find<TextBlock>("State").Text);
            Assert.False(Find<Border>("WorkPanel").IsVisible);
            var jobsWindow = new JobsWindow(Folder);
            jobsWindow.Show();
            try { Assert.Contains("Ready for pickup", jobsWindow.FindControl<TextBlock>("Custody")!.Text); }
            finally { jobsWindow.Close(); }
        }
        finally { w.Close(); }
    }
}
