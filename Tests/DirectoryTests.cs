using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    [Fact]
    public void OnlyTheExplicitCustomerGetsTheJob()
    {
        var store = Folder.Jobs;
        var request = Create() with { Alias = "Aspen", CustomerReference = "D01" };
        Assert.Throws<InvalidDataException>(() => store.Accept(request with { CustomerReference = "C01" }));
        Assert.Throws<InvalidDataException>(() => store.Accept(request with { CustomerReference = "D03" }));
        var a = store.Accept(request);
        Assert.Equal(a.Number, store.Accept(request).Number);
        Assert.Throws<InvalidDataException>(() => store.Accept(request with { CustomerReference = "D04" }));
        var b = store.Accept(Create() with { Alias = "Aspen", CustomerReference = "D04" });
        store.Accept(Create() with { Alias = "Aspen" });
        var tickets = Folder.Jobs.Workshop(out var errors);
        Assert.Empty(errors);
        Assert.Null(CustomerDirectory.Read("unknown", null, tickets));
        Assert.Equal(a.Number, Assert.Single(CustomerDirectory.Read("D01", null, tickets)!.Jobs).Number);
        Assert.Equal(b.Number, Assert.Single(CustomerDirectory.Read("D04", null, tickets)!.Jobs).Number);
        Assert.Empty(CustomerDirectory.Read("D02", null, tickets)!.Jobs);
        Assert.Throws<InvalidDataException>(() => Item(a).VerifyClaim(AtCounter(Item(a), PickupAction.Settle), "D01"));
    }

    [AvaloniaFact]
    public void SameAliasRequiresFreshApprovalAndSurvivesReopening()
    {
        var request = Create();
        var w = new JobsWindow(Folder, request.Review.Design);
        w.Show();
        var customer = w.FindControl<ComboBox>("Customer")!;
        var alias = w.FindControl<TextBox>("Alias")!;
        var approval = w.FindControl<CheckBox>("Confirmed")!;
        var accept = w.FindControl<Button>("Accept")!;
        alias.Text = "Aspen";
        Assert.Equal(0, customer.SelectedIndex);
        customer.SelectedIndex = 1;
        Assert.True(alias.IsReadOnly);
        approval.IsChecked = true;
        customer.SelectedIndex = 2;
        Assert.Equal("Aspen", alias.Text);
        Assert.False(accept.IsEnabled);
        customer.SelectedIndex = 0;
        Assert.False(alias.IsReadOnly);
        Assert.Equal("Aspen", alias.Text);
        customer.SelectedIndex = 2;
        w.FindControl<TextBox>("Piece")!.Text = "Harbor study";
        w.FindControl<TextBox>("Claim")!.Text = "PAPER-45";
        w.FindControl<CalendarDatePicker>("Due")!.SelectedDate = DateTime.Today.AddDays(4);
        Dispatcher.UIThread.RunJobs();
        approval.IsChecked = true;
        WorkspaceShot(w, "accept");
        PressTile(accept);
        Assert.Contains("D04", w.FindControl<TextBlock>("Identity")!.Text);
        w.Close();
        Assert.Equal("D04", Assert.Single(Folder.Jobs.List()).Request.CustomerReference);
    }

    [AvaloniaFact]
    public void ProfilesKeepSalesSeparateFromJobsAndPickupClaims()
    {
        var journal = new CopyJournal(dir.FullName);
        var keys = GalleryPrint.Samples.Select(p => p.Key).ToArray();
        void Step(CopyAction action, string? person = null, PrintFinance? figures = null) =>
            Assert.Equal(Outcome.Applied, journal.Apply(keys, journal.Read(keys), keys[0], action,
                collectorId: person, figures: figures).Result);
        Step(CopyAction.Verify);
        Step(CopyAction.PhoneHold, "C01");
        Step(CopyAction.Sell, figures: new(80, 0, 0, 0, 0, 160));
        journal.ChangeInterest(new("C01", "AP 7/10"), true);
        var a = Folder.Jobs.Accept(Create() with { Alias = "Aspen", CustomerReference = "D01", Piece = "Evening dunes" });
        var b = Folder.Jobs.Accept(Create() with { Alias = "Aspen", CustomerReference = "D04", Piece = "River study" });
        var standalone = Folder.Jobs.Accept(Create() with { Alias = "Aspen", Piece = "First snow" });
        var w = Workspace();
        var search = w.FindControl<TextBox>("Search")!;
        search.Text = a.Request.Claim;
        Dispatcher.UIThread.RunJobs();
        var rows = w.FindControl<StackPanel>("Rows")!;
        Assert.Empty(rows.Children.OfType<Button>());
        PressTile((Button)w.FindControl<StackPanel>("Nav")!.Children[3]);
        WorkspaceShot(w, "directory");
        Assert.True(FindRow(w, standalone.Ticket).IsVisible);
        PressTile(FindRow(w, "D01"));
        WorkspaceShot(w, "profile");
        Assert.Contains("Evening dunes", (string)FindRow(w, a.Ticket).Tag!);
        Assert.Contains("Purchased", (string)FindRow(w, "$160.00").Tag!);
        Assert.DoesNotContain(rows.Children.OfType<Button>(), x => ((string)x.Tag!).Contains(b.Ticket));
        Step(CopyAction.BuyerReturn);
        PressTile(w.FindControl<Button>("ReloadButton")!);
        Assert.Contains("Returned", (string)FindRow(w, "SK-701").Tag!);
        PressTile(w.FindControl<Button>("Primary")!);
        PressTile(FindRow(w, "D04"));
        Assert.Equal(2, rows.Children.OfType<Button>().Count());
        PressTile(FindRow(w, b.Ticket));
        var editor = Assert.IsType<JobsWindow>(Assert.Single(w.OwnedWindows));
        Assert.Contains("River study", editor.FindControl<TextBlock>("Identity")!.Text);
        editor.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("D04", w.FindControl<TextBlock>("Heading")!.Text);
        w.Close();
    }

    [AvaloniaFact]
    public void DirectoryEstimateCarriesTheChosenReferenceUntilReset()
    {
        var w = Workspace();
        PressTile((Button)w.FindControl<StackPanel>("Nav")!.Children[3]);
        PressTile(FindRow(w, "D04"));
        PressTile(FindRow(w, "New estimate"));
        var estimate = Assert.IsType<CounterWindow>(Assert.Single(w.OwnedWindows));
        Assert.Contains("D04", estimate.FindControl<TextBlock>("CustomerContext")!.Text);
        PressTile(estimate.FindControl<Button>("SaveDesign")!);
        PressTile(estimate.FindControl<Button>("ReviewJob")!);
        var review = Assert.IsType<JobsWindow>(Assert.Single(estimate.OwnedWindows));
        Assert.Contains("D04", review.FindControl<ComboBox>("Customer")!.SelectedItem!.ToString());
        Assert.False(review.FindControl<Button>("Accept")!.IsEnabled);
        review.Close();
        Dispatcher.UIThread.RunJobs();
        PressTile(estimate.FindControl<Button>("Reset")!);
        Assert.False(estimate.FindControl<TextBlock>("CustomerContext")!.IsVisible);
        Assert.Empty(Folder.Jobs.List());
        estimate.Close();
        w.Close();
    }

    [Fact]
    public void OlderSnapshotsStayUnlinkedAndInvalidReferencesAreFlagged()
    {
        var job = Folder.Jobs.Accept(Create() with { Alias = "Aspen" });
        using var db = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder {
            DataSource = Path.Combine(dir.FullName, "Jobs", "practice.db"), Pooling = false }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE accepted SET snapshot=json_remove(snapshot,'$.CustomerReference')";
        cmd.ExecuteNonQuery();
        Assert.Null(Assert.Single(Folder.Jobs.List()).Request.CustomerReference);
        cmd.CommandText = "UPDATE accepted SET snapshot=json_set(snapshot,'$.CustomerReference','D03')";
        cmd.ExecuteNonQuery();
        Assert.Empty(Folder.Jobs.Workshop(out var bad));
        Assert.Equal(job.Number, Assert.Single(bad));
    }
}
