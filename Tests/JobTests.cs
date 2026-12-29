using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Microsoft.Data.Sqlite;
using PictureFrame;
using Xunit;

public partial class JobTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory();
    private DraftFolder Folder => new(dir.FullName);
    public void Dispose() => dir.Delete(true);

    private JobRequest Create()
    {
        var folder = Folder;
        var saved = new CounterDraft(1, DateTimeOffset.UtcNow, null, "20", "14", "Walnut", "W-100",
            1.5m, 2, ["Ivory"], ["I-01"], Glazing.UV, false, 2, false, false, 0, 0,
            new(0, 0, 0, 0, 0, 0, 0));
        saved = folder.Jobs.Review(saved).Design;
        folder.SaveCounter(saved);
        return new(folder.Jobs.Review(saved), "River", "Watercolor", "BLUE-14",
            DateOnly.FromDateTime(DateTime.Today.AddDays(7)), 100);
    }

    [Fact]
    public void RetryRecoversOneTicketAndChangingRatesCannotChangeIt()
    {
        var request = Create();
        var job = Folder.Jobs.Accept(request);
        var rates = Folder.LatestRates();
        rates.Mouldings["Walnut"] = new("W-100", 18);
        Folder.SaveRates(rates);
        Folder.SavePricing(0, PricingRules.Sample with { Hourly = 81 });
        var again = Folder.Jobs.Accept(request);
        Assert.Equal(job.Number, again.Number);
        Assert.Equal(job.Request.Balance, Assert.Single(Folder.Jobs.List()).Request.Balance);
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Accept(request with { Deposit = 1 }));
        var design = Assert.Single(Folder.ReadCounter(null, out _));
        Assert.NotEqual(job.Request.Review.Design.Estimate, Folder.Jobs.Review(design).Design.Estimate);
        File.WriteAllText(Directory.GetFiles(Path.Combine(dir.FullName, "Rates")).Single(), "{");
        Assert.Equal(job.Ticket, Assert.Single(Folder.Jobs.List()).Ticket);
    }

    [Fact]
    public void InvalidOrStaleAcceptanceLeavesNoJob()
    {
        var request = Create();
        foreach (var bad in new[] { request with { Alias = "" }, request with { Claim = " " },
            request with { Deposit = -.01m }, request with { Deposit = .001m },
            request with { Deposit = 99999 }, request with { Promised = DateOnly.MinValue } })
            Assert.Throws<InvalidDataException>(() => Folder.Jobs.Accept(bad));
        Folder.SavePricing(0, PricingRules.Sample with { Hourly = 80 });
        Assert.Throws<InvalidDataException>(() => Folder.Jobs.Accept(request));
        var rates = Folder.LatestRates();
        foreach (var rate in new MaterialRate[] { new("W-100", null), new("Other", 6) })
        {
            rates.Mouldings["Walnut"] = rate;
            Assert.Throws<InvalidDataException>(() => JobReview.Prepare(request.Review.Design, rates, PricingRules.Sample, 0));
        }
        Assert.Empty(Folder.Jobs.List());
    }

    [Fact]
    public void InterruptedInsertRollsBackTicketAndReceipt()
    {
        var request = Create();
        Assert.Empty(Folder.Jobs.List());
        void Execute(string sql)
        {
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder {
                DataSource = Path.Combine(dir.FullName, "Jobs", "practice.db"), Pooling = false }.ToString());
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
        Execute("CREATE TRIGGER stop AFTER INSERT ON accepted BEGIN SELECT RAISE(ABORT,'interrupted'); END");
        Assert.Throws<SqliteException>(() => Folder.Jobs.Accept(request));
        Assert.Empty(Folder.Jobs.List());
        Execute("DROP TRIGGER stop");
        Folder.Jobs.Accept(request);
        Assert.Single(Folder.Jobs.List());
    }

    [Fact]
    public void TwoSavedCopiesHaveIndependentTagsAndSortByPromiseDate()
    {
        var first = Create();
        var second = Create() with { Promised = first.Promised.AddDays(-1), Deposit = 0 };
        var a = Folder.Jobs.Accept(first);
        var b = Folder.Jobs.Accept(second);
        Assert.NotEqual(a.Tag, b.Tag);
        Assert.Equal(b.Number, Folder.Jobs.List()[0].Number);
        Assert.Equal(second.Review.Design.Estimate.Total, b.Request.Balance);
    }

    [AvaloniaFact]
    public void CounterToTicketAndFreshWindow()
    {
        static void Click(Window w, string name) => w.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        static void Shot(Window w, string name)
        {
            if (Environment.GetEnvironmentVariable("PFS_JOBS") is not string path) return;
            using var image = w.CaptureRenderedFrame();
            image!.Save(Path.Combine(path, name + ".png"));
        }
        var counter = new CounterWindow(Folder);
        counter.Show();
        try
        {
            Assert.False(counter.FindControl<Button>("ReviewJob")!.IsVisible);
            Click(counter, "SaveDesign");
            Assert.True(counter.FindControl<Button>("ReviewJob")!.IsVisible);
            Shot(counter, "job-counter");
            Click(counter, "ReviewJob");
            var w = Assert.IsType<JobsWindow>(Assert.Single(counter.OwnedWindows));
            T Find<T>(string name) where T : Control => w.FindControl<T>(name)!;
            Find<TextBox>("Alias").Text = "River";
            Find<TextBox>("Piece").Text = "Harbor watercolor";
            Find<TextBox>("Claim").Text = "BLUE-14";
            Find<CalendarDatePicker>("Due").SelectedDate = DateTime.Today.AddDays(10);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Find<CheckBox>("Confirmed").IsChecked = true;
            Find<TextBox>("Deposit").Text = "100";
            Assert.False(Find<Button>("Accept").IsEnabled);
            Find<CheckBox>("Confirmed").IsChecked = true;
            Shot(w, "job-review");
            Assert.True(Find<Button>("Accept").IsEnabled);
            var due = Find<TextBlock>("Balance").Text;
            Assert.NotEqual("—", due);
            Click(w, "Accept");
            Assert.True(Find<Grid>("Queue").IsVisible, Find<TextBlock>("Status").Text);
            Shot(w, "job-ticket");
            w.Close();
            Folder.SavePricing(0, PricingRules.Sample with { Hourly = 85 });
            w = new JobsWindow(Folder);
            w.Show();
            try
            {
                Assert.Equal(due, Find<TextBlock>("Balance").Text);
                Assert.Contains("J-00001", Find<TextBlock>("Stage").Text);
            }
            finally { w.Close(); }
        }
        finally { counter.Close(); }
    }
}
