using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    private FramingJob AtWorkshop(string piece = "Harbor watercolor", int days = 5)
    {
        var job = Folder.Jobs.Accept(Create() with { Piece = piece, Promised = DateOnly.FromDateTime(DateTime.Today.AddDays(days)) });
        Folder.Jobs.Record(Receipt(job) with { Location = IntakePlace.Workshop });
        return job;
    }

    private WorkshopTicket Item(FramingJob job) => Folder.Jobs.Workshop(out _).Single(t => t.Job.Number == job.Number);

    private PrepRequest Check(FramingJob job)
    {
        var item = Item(job);
        return new(Guid.NewGuid(), job.Number, item.Intake.State.Version, item.Checks.Count,
            job.Tag, "Robin", PrepResult.Prepared, "", true, true);
    }

    [Fact]
    public void MoveOutAndBackRequiresNewChecks()
    {
        var job = AtWorkshop();
        var check = Check(job);
        var entry = Folder.Jobs.Prepare(check);
        Assert.True(Item(job).Prepared);
        var move = Receipt(job) with { Action = IntakeAction.Move, Condition = null, Version = 1 };
        Folder.Jobs.Record(move);
        Assert.False(Item(job).Prepared);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(Check(job)));
        Folder.Jobs.Record(move with { Operation = Guid.NewGuid(), Version = 2, Location = IntakePlace.Workshop });
        Assert.Equal(entry, Folder.Jobs.Prepare(check));
        Assert.False(Item(job).Prepared);
        Assert.Equal("Recheck required", Item(job).Status);
        Folder.Jobs.Prepare(Check(job));
        Assert.True(Item(job).Prepared);
        Assert.Equal(2, Item(job).Checks.Count);
        Assert.Equal(job.Request.Balance, Item(job).Job.Request.Balance);
    }

    [Fact]
    public void LaterShortageRevokesPreparationAndNeedsResolution()
    {
        var job = AtWorkshop();
        Folder.Jobs.Prepare(Check(job));
        var stale = Check(job);
        var shortage = Check(job) with { MaterialsSetAside = false, Result = PrepResult.Shortage };
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(shortage));
        Folder.Jobs.Prepare(shortage with { Note = "One rail short" });
        Assert.False(Item(job).Prepared);
        Assert.True(Item(job).Short);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(stale));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(Check(job)));
        Folder.Jobs.Prepare(Check(job) with { Note = "Matching rail received and set aside" });
        Assert.True(Item(job).Prepared);
    }

    [Fact]
    public void CannotSkipEitherCheckOrBypassCondition()
    {
        var job = AtWorkshop();
        var check = Check(job);
        foreach (var bad in new[] { check with { Tag = "other" }, check with { Staff = "" },
            check with { MaterialsSetAside = false }, check with { DesignMatches = false } })
            Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(bad));
        Folder.Jobs.Prepare(check);
        var review = Receipt(job) with { Version = 1, Action = IntakeAction.Review, Location = null,
            Condition = IntakeCondition.Concern, Note = "Mark on paper" };
        Folder.Jobs.Record(review);
        Assert.False(Item(job).Prepared);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Prepare(Check(job)));
        Folder.Jobs.Record(review with { Operation = Guid.NewGuid(), Version = 2,
            Condition = IntakeCondition.Clear, Note = "Inspected" });
        Assert.False(Item(job).Prepared);
        Assert.Single(Item(job).Checks);
    }

    [AvaloniaFact]
    public void StaleFormCannotPrepareAPieceAfterDamage()
    {
        var job = AtWorkshop();
        var w = new WorkshopWindow(Folder.Jobs, job.Number);
        w.Show();
        try
        {
            w.FindControl<ComboBox>("Match")!.SelectedIndex = 0;
            w.FindControl<ComboBox>("Stock")!.SelectedIndex = 0;
            w.FindControl<TextBox>("TagEntry")!.Text = job.Tag;
            w.FindControl<TextBox>("Staff")!.Text = "Robin";
            Folder.Jobs.Record(Receipt(job) with { Version = 1, Action = IntakeAction.Review,
                Condition = IntakeCondition.Concern, Note = "Torn paper", Location = null });
            Press(w, "Save");
            Assert.Empty(Item(job).Checks);
            Assert.False(w.FindControl<Border>("Form")!.IsVisible);
            Assert.Contains("Torn paper", w.FindControl<TextBlock>("Next")!.Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact]
    public void QueueShowsShortageAndFiltersPreparedJobs()
    {
        var job = AtWorkshop();
        var other = AtWorkshop("Meadow sketch", 9);
        Folder.Jobs.Prepare(Check(other));
        AtWorkshop("North pier", 11);
        var w = new WorkshopWindow(Folder.Jobs, job.Number);
        w.Show();
        try
        {
            T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
            Assert.Equal(3, Find<ListBox>("Tickets").ItemCount);
            Assert.Contains("W-100", Find<TextBlock>("Design").Text);
            Assert.Contains("Glazing 24 × 18 in", Find<TextBlock>("Design").Text);
            Find<ComboBox>("Match").SelectedIndex = 0;
            Find<ComboBox>("Stock").SelectedIndex = 1;
            Find<TextBox>("Staff").Text = "Robin";
            Find<TextBox>("TagEntry").Text = job.Tag;
            Find<TextBox>("Note").Text = "One length of W-100 still needed.";
            Press(w, "Save");
            Assert.Contains("shortage", Find<TextBlock>("State").Text);
            Assert.Contains("W-100", Find<TextBlock>("Next").Text);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            if (Environment.GetEnvironmentVariable("PFS_WORKSHOP") is string path)
            {
                using var shot = w.CaptureRenderedFrame();
                shot!.Save(path);
            }
            Find<ComboBox>("Filter").SelectedIndex = 3;
            Assert.Single(Find<ListBox>("Tickets").Items);
            Assert.Equal("Meadow sketch", Find<TextBlock>("Piece").Text);
            Find<ComboBox>("Filter").SelectedIndex = 2;
            Assert.Single(Find<ListBox>("Tickets").Items);
            Assert.Equal("Harbor watercolor", Find<TextBlock>("Piece").Text);
        }
        finally { w.Close(); }
    }
}
