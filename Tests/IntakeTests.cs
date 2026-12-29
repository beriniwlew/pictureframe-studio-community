using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Microsoft.Data.Sqlite;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    private static IntakeRequest Receipt(FramingJob job) =>
        new(Guid.NewGuid(), job.Number, 0, IntakeAction.Receive, job.Tag, "Sky", IntakePlace.Counter,
            IntakeCondition.Clear, "");

    private SqliteConnection OpenPractice()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(dir.FullName, "Jobs", "practice.db"), Pooling = false }.ToString());
        db.Open();
        return db;
    }

    [Fact]
    public void OlderTicketGetsHistoryWithoutChangingPriceOrBalance()
    {
        var job = Folder.Jobs.Accept(Create());
        using (var db = OpenPractice())
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "DROP TABLE intake_events";
            cmd.ExecuteNonQuery();
        }
        var intake = Receipt(job);
        Assert.Empty(Folder.Jobs.History(job.Number).Events);
        var saved = Folder.Jobs.Record(intake);
        Assert.Equal(saved, Folder.Jobs.Record(intake));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Record(intake with { Staff = "Alex" }));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Record(Receipt(job)));
        var reopened = Folder.Jobs.History(job.Number);
        Assert.Single(reopened.Events);
        Assert.Equal(job.Request.Balance, reopened.Job.Request.Balance);
        Assert.Equal(job.Request.Review.Design.Estimate, reopened.Job.Request.Review.Design.Estimate);
    }

    [Fact]
    public void WrongTagOrMissingDetailsNeverEstablishCustody()
    {
        var job = Folder.Jobs.Accept(Create());
        var r = Receipt(job);
        foreach (var invalid in new[] { r with { Tag = job.Request.Claim }, r with { Tag = "ART-0" },
            r with { Location = null }, r with { Condition = null }, r with { Staff = "  " },
            r with { Condition = IntakeCondition.Concern }, r with { Action = IntakeAction.Move, Condition = null } })
            Assert.Throws<InvalidDataException>(() => Folder.Jobs.Record(invalid));
        Assert.Empty(Folder.Jobs.History(job.Number).Events);
    }

    [Fact]
    public void HoldFollowsMovementAndRecheckingDoesNotMovePiece()
    {
        var job = Folder.Jobs.Accept(Create());
        var r = Receipt(job) with { Condition = IntakeCondition.Concern, Note = "Bent corner" };
        Folder.Jobs.Record(r);
        var move = r with { Operation = Guid.NewGuid(), Action = IntakeAction.Move, Version = 1,
            Location = IntakePlace.Workshop, Condition = null, Note = "" };
        Folder.Jobs.Record(move);
        var review = move with { Operation = Guid.NewGuid(), Action = IntakeAction.Review, Location = null,
            Condition = IntakeCondition.Clear, Note = "Cleared after inspection" };
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Record(review));
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Record(review with { Version = 2, Note = "" }));
        Assert.False(Folder.Jobs.History(job.Number).State.ChecksMet);
        Folder.Jobs.Record(review with { Version = 2 });
        Assert.True(Folder.Jobs.History(job.Number).State.ChecksMet);
        Folder.Jobs.Record(move with { Operation = Guid.NewGuid(), Version = 3, Location = IntakePlace.Storage });
        var final = Folder.Jobs.History(job.Number);
        Assert.False(final.State.ChecksMet);
        Assert.Equal(IntakePlace.Storage, final.State.Location);
        Assert.Equal(4, final.Events.Count);
    }

    [Fact]
    public void HistoryOrderFollowsVersionsEvenIfClockMovesBack()
    {
        var job = Folder.Jobs.Accept(Create());
        var first = Receipt(job);
        Folder.Jobs.Record(first);
        using var db = OpenPractice();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO intake_events(ticket,version,operation,recorded,payload)
            VALUES ($ticket,2,$id,$time,$payload)
            """;
        var later = first with { Operation = Guid.NewGuid(), Version = 1, Action = IntakeAction.Move,
            Location = IntakePlace.Workshop, Condition = null };
        cmd.Parameters.AddWithValue("$ticket", job.Number);
        cmd.Parameters.AddWithValue("$id", later.Operation.ToString("N"));
        cmd.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow.AddDays(-1));
        cmd.Parameters.AddWithValue("$payload", System.Text.Json.JsonSerializer.Serialize(later));
        cmd.ExecuteNonQuery();
        var history = Folder.Jobs.History(job.Number);
        Assert.Equal(later, history.Events[1].Request);
        Assert.True(history.State.ChecksMet);
    }

    [Fact]
    public void LockedWriterCanRetryAndEventsRejectEdits()
    {
        var job = Folder.Jobs.Accept(Create());
        var r = Receipt(job);
        using var db = OpenPractice();
        using (var tx = db.BeginTransaction(deferred: false))
            Assert.Throws<SqliteException>(() => Folder.Jobs.Record(r));
        Assert.Empty(Folder.Jobs.History(job.Number).Events);
        Folder.Jobs.Record(r);
        using var cmd = db.CreateCommand();
        foreach (var sql in new[] { "UPDATE intake_events SET version=99", "DELETE FROM intake_events" })
        {
            cmd.CommandText = sql;
            Assert.Throws<SqliteException>(() => cmd.ExecuteNonQuery());
        }
        Assert.Single(Folder.Jobs.History(job.Number).Events);
    }

    [Fact]
    public void UnreadableTicketDoesNotHideOtherJobs()
    {
        var job = Folder.Jobs.Accept(Create());
        using var db = OpenPractice();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO accepted(design_ticks,accepted,snapshot) VALUES (1,'bad','{')";
        cmd.ExecuteNonQuery();
        Assert.Equal(job.Number, Assert.Single(Folder.Jobs.Queue(out var errors)).Job.Number);
        Assert.Single(errors);
    }

    private static void Press(Window w, string name) =>
        w.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void ShotIntake(Window w, string name)
    {
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        if (Environment.GetEnvironmentVariable("PFS_INTAKE") is not string path) return;
        using var image = w.CaptureRenderedFrame();
        image!.Save(Path.Combine(path, name + ".png"));
    }

    [AvaloniaFact]
    public void StaffCanCorrectTagAndRecordConcern()
    {
        var job = Folder.Jobs.Accept(Create());
        var w = new JobsWindow(Folder);
        w.Show();
        try
        {
            Press(w, "Receive");
            var form = Assert.IsType<IntakeWindow>(Assert.Single(w.OwnedWindows));
            T Field<T>(string name) where T : Control => form.FindControl<T>(name)!;
            Assert.True(string.IsNullOrEmpty(Field<TextBox>("TagEntry").Text));
            Assert.Equal(-1, Field<ComboBox>("Condition").SelectedIndex);
            Field<TextBox>("TagEntry").Text = "ART-99999";
            Field<TextBox>("Staff").Text = "Sky";
            Field<ComboBox>("Place").SelectedItem = IntakePlace.Storage;
            Field<ComboBox>("Condition").SelectedIndex = 1;
            Field<TextBox>("Note").Text = "Small crease along the lower paper edge.";
            Press(form, "SaveEntry");
            Assert.Contains("mismatch", Field<TextBlock>("Message").Text);
            Field<TextBox>("TagEntry").Text = job.Tag;
            Assert.True(string.IsNullOrEmpty(Field<TextBlock>("Message").Text));
            ShotIntake(form, "intake");
            Press(form, "SaveEntry");
            ShotIntake(w, "piece-history");
            Assert.Contains("Condition hold", w.FindControl<TextBlock>("Custody")!.Text);
            Assert.Equal(2, w.FindControl<StackPanel>("Log")!.Children.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact]
    public void WorkshopIntakeIsSeparateFromProductionApproval()
    {
        var job = Folder.Jobs.Accept(Create());
        Folder.Jobs.Record(Receipt(job) with { Location = IntakePlace.Workshop });
        var w = new JobsWindow(Folder);
        w.Show();
        try
        {
            var status = w.FindControl<TextBlock>("Custody")!.Text;
            Assert.Contains("Intake checks met", status);
            Assert.Contains("See Workshop queue for materials and design checks.", status);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact]
    public void StaleReviewNeedsAnotherConfirmation()
    {
        var job = Folder.Jobs.Accept(Create());
        var r = Receipt(job);
        Folder.Jobs.Record(r);
        var w = new JobsWindow(Folder);
        w.Show();
        try
        {
            Press(w, "ReviewPiece");
            var form = Assert.IsType<IntakeWindow>(Assert.Single(w.OwnedWindows));
            form.FindControl<TextBox>("TagEntry")!.Text = job.Tag;
            form.FindControl<TextBox>("Staff")!.Text = "Pat";
            form.FindControl<ComboBox>("Condition")!.SelectedIndex = 1;
            form.FindControl<TextBox>("Note")!.Text = "Scratch";
            Folder.Jobs.Record(r with { Operation = Guid.NewGuid(), Version = 1, Action = IntakeAction.Move,
                Location = IntakePlace.Workshop, Condition = null });
            Press(form, "SaveEntry");
            Assert.Contains("History changed", form.FindControl<TextBlock>("Message")!.Text);
            Assert.Equal(2, Folder.Jobs.History(job.Number).Events.Count);
            Press(form, "SaveEntry");
            Assert.Equal(3, Folder.Jobs.History(job.Number).Events.Count);
            Assert.False(Folder.Jobs.History(job.Number).State.ChecksMet);
        }
        finally { w.Close(); }
    }
}
