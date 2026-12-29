using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace PictureFrame;

public partial class JobsWindow : Window
{
    private readonly JobStore store;
    private JobReview? review;
    private IReadOnlyList<WorkshopTicket> jobs = [];
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private static string Money(decimal value) => value.ToString("C2", Us);

    public JobsWindow() : this(DraftFolder.Local()) { }

    public JobsWindow(DraftFolder folder, CounterDraft? saved = null, long? selected = null, CustomerProfile? profileForJob = null)
    {
        InitializeComponent();
        store = folder.Jobs;
        Pickup.Click += async (_, _) =>
        {
            if (Tickets.SelectedIndex < 0 || Tickets.SelectedIndex >= jobs.Count) return;
            var ticket = jobs[Tickets.SelectedIndex];
            if (!ticket.PickupReady && !ticket.Completed) return;
            await new PickupWindow(store, ticket).ShowDialog(this);
            LoadJobs(ticket.Job.Number);
        };
        Receive.Click += async (_, _) => await EditIntake(IntakeAction.Receive);
        MovePiece.Click += async (_, _) => await EditIntake(IntakeAction.Move);
        ReviewPiece.Click += async (_, _) => await EditIntake(IntakeAction.Review);
        Refresh.Click += (_, _) => LoadJobs(Tickets.SelectedIndex >= 0 && Tickets.SelectedIndex < jobs.Count
            ? jobs[Tickets.SelectedIndex].Job.Number : null);
        Workshop.Click += async (_, _) =>
        {
            long? id = Tickets.SelectedIndex >= 0 && Tickets.SelectedIndex < jobs.Count ? jobs[Tickets.SelectedIndex].Job.Number : null;
            await new WorkshopWindow(store, id).ShowDialog(this);
            LoadJobs(id);
        };
        Tickets.SelectionChanged += (_, _) =>
        {
            if (Tickets.SelectedIndex >= 0 && Tickets.SelectedIndex < jobs.Count)
                ShowTicket(jobs[Tickets.SelectedIndex]);
        };
        Cancel.Click += (_, _) => Close();
        Accept.Click += (_, _) => Save();
        if (saved == null) { LoadJobs(selected); return; }

        Heading.Text = "Review for job";
        Intake.IsVisible = true;
        Queue.IsVisible = false;
        Accept.IsEnabled = false;
        Status.Text = "Approval saves a local ticket only. No money changes hands and no work is authorized.";
        Try(() =>
        {
            review = store.Review(saved);
            Stage.Text = "REVIEW   /   ONE PIECE";
            Identity.Text = $"{saved.Width} × {saved.Height} in opening   ·   {saved.Profile}";
            Custody.Text = "The approved price will stay fixed when practice rates change.";
            Render(review);
            Customer.ItemsSource = new[] { "Alias only · no profile" }
                .Concat(CustomerDirectory.Profiles.Select(p => p.Caption)).ToArray();
            Customer.SelectedIndex = 0;
            string? unlinked = null;
            Customer.SelectionChanged += (_, _) =>
            {
                if (!Alias.IsReadOnly) unlinked = Alias.Text;
                Alias.IsReadOnly = SelectedCustomer != null;
                Alias.Text = SelectedCustomer?.Alias ?? unlinked;
                Changed();
            };
            if (profileForJob != null)
            {
                int index = CustomerDirectory.Profiles.ToList().IndexOf(profileForJob);
                if (index < 0) throw new InvalidDataException("Customer profile unavailable. Check the directory.");
                Customer.SelectedIndex = index + 1;
            }
            foreach (var input in new[] { Alias, Piece, Claim, Deposit })
                input.TextChanging += (_, _) => Changed();
            Due.PropertyChanged += (_, e) => { if (e.Property == CalendarDatePicker.SelectedDateProperty) Changed(); };
            Confirmed.IsCheckedChanged += (_, _) => Accept.IsEnabled = Confirmed.IsChecked == true;
            Changed();
        });
    }

    private CustomerProfile? SelectedCustomer => Customer.SelectedIndex > 0
        ? CustomerDirectory.Profiles[Customer.SelectedIndex - 1] : null;

    private decimal? Amount()
    {
        var text = Deposit.Text?.Trim();
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, Us, out var value)
            && value >= 0 && value <= review!.Design.Estimate.Total && decimal.Round(value, 2) == value ? value : null;
    }

    private void Changed()
    {
        Confirmed.IsChecked = false;
        Accept.IsEnabled = false;
        if (Amount() is decimal amount) ShowBalance(review!, amount);
        else Paid.Text = Balance.Text = "—";
    }

    private void Try(Action action)
    {
        try { action(); }
        catch (InvalidDataException e) { Status.Text = e.Message; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SqliteException
            or JsonException or ArgumentException or FormatException or OverflowException)
        {
            Status.Text = "Could not verify the local files. Check Jobs before retrying. Keep the saved design intact.";
        }
    }

    private void Save()
    {
        if (review == null || Confirmed.IsChecked != true) return;
        Try(() =>
        {
            if (!DateTime.TryParse(Due.Text, CultureInfo.CurrentCulture, out var date) ||
                Due.SelectedDate?.Date != date.Date)
                throw new InvalidDataException("Choose a valid promised date using the calendar.");
            if (Amount() is not decimal amount)
                throw new InvalidDataException("Check the deposit. Use dollars and cents up to the approved price.");
            var ticket = store.Accept(new(review, Alias.Text?.Trim() ?? "", Piece.Text?.Trim() ?? "",
                Claim.Text?.Trim() ?? "", DateOnly.FromDateTime(date), amount) { CustomerReference = SelectedCustomer?.Reference });
            review = null;
            LoadJobs(ticket.Number);
        });
    }

    private void LoadJobs(long? selected = null)
    {
        Heading.Text = "Jobs";
        Queue.IsVisible = true;
        Intake.IsVisible = Detail.IsVisible = false;
        Tickets.Items.Clear();
        Count.Text = "JOBS";
        Try(() =>
        {
            jobs = store.Workshop(out var unreadable);
            Count.Text = $"JOBS   /   {jobs.Count}     ·     DUE DATE FIRST";
            int index = selected.HasValue ? -1 : 0;
            foreach (var history in jobs)
            {
                var job = history.Job;
                var r = job.Request;
                if (job.Number == selected) index = Tickets.Items.Count;
                var late = history.Completed ? "Promised" : r.Promised < DateOnly.FromDateTime(DateTime.Today) ? "Overdue" : "Due";
                Tickets.Items.Add(new TextBlock { Text =
                    $"{job.Ticket}    {r.CustomerLabel}\n{late} {r.Promised:MMM d, yyyy}    ·    {Money(history.Remaining)} due\n{r.Piece}\n{Summary(history)}",
                    LineHeight = 23, MaxWidth = 285, TextWrapping = TextWrapping.Wrap });
            }
            foreach (var number in unreadable)
                Tickets.Items.Add(new ListBoxItem { Content = $"J-{number:D5} · Unreadable · Review local data", IsEnabled = false });
            if (jobs.Count > 0) Tickets.SelectedIndex = index;
            Status.Text = index < 0 ? "Requested ticket unavailable. Refresh and check its number." : unreadable.Count > 0 ? "Some tickets are unreadable. Check the local practice data before continuing."
                : jobs.Count == 0 ? "No jobs yet. In Design a Frame, save a design and choose Review for job."
                : "Practice only. Use fictional details. No money is collected and no notifications are sent.";
        });
    }

    private static string Summary(WorkshopTicket ticket) =>
        ticket.Completed ? "Picked up   ·   Released to claimant" :
        ticket.Work.Count > 0 || ticket.Checks.Count > 0
            ? $"{ticket.Intake.State.Location}   ·   {ticket.Status}"
            : IntakeSummary(ticket.Intake.State);

    private static string IntakeSummary(IntakeState state) =>
        state.Location == null ? state.Status : $"{state.Location}   ·   {state.Status}" +
            (state.ChecksMet ? "\nSee Workshop queue for materials and design checks." : "");

    private async Task EditIntake(IntakeAction action)
    {
        if (Tickets.SelectedIndex < 0 || Tickets.SelectedIndex >= jobs.Count) return;
        var history = jobs[Tickets.SelectedIndex].Intake;
        var saved = await new IntakeWindow(store, history, action).ShowDialog<bool>(this);
        LoadJobs(history.Job.Number);
        if (saved && Detail.IsVisible && Tickets.SelectedIndex >= 0 &&
            jobs[Tickets.SelectedIndex].Job.Number == history.Job.Number)
            Status.Text = "Saved locally. Check the piece history. Check the Workshop queue for the next step.";
    }

    private void ShowTicket(WorkshopTicket ticket)
    {
        var history = ticket.Intake;
        var job = history.Job;
        var state = history.State;
        Actions.IsVisible = LogCard.IsVisible = true;
        Receive.IsVisible = state.Version == 0;
        MovePiece.IsVisible = ReviewPiece.IsVisible = !ticket.Completed && !Receive.IsVisible;
        Pickup.IsVisible = ticket.PickupReady || ticket.Completed;
        Pickup.Content = ticket.Completed ? "Practice receipt" : "Customer pickup";
        Log.Children.Clear();
        Log.Children.Add(new TextBlock { Text = $"{job.Accepted.LocalDateTime:MMM d, yyyy  h:mm tt}   ·   Accepted   ·   Awaiting intake" });
        foreach (var entry in history.Events)
        {
            var input = entry.Request;
            var action = input.Action switch
            {
                IntakeAction.Receive => $"Received at {input.Location}",
                IntakeAction.Move => $"Moved to {input.Location}",
                _ => "Condition reviewed"
            };
            var condition = input.Condition switch
            {
                IntakeCondition.Clear => "   ·   Clear",
                IntakeCondition.Concern => "   ·   Needs review",
                _ => ""
            };
            Log.Children.Add(new TextBlock { Text = $"{entry.Recorded.LocalDateTime:MMM d, yyyy  h:mm tt}   ·   {input.Staff}   ·   {action}{condition}" +
                (input.Note.Length == 0 ? "" : $"\n{input.Note}") });
            foreach (var pickup in new[] { ticket.Settlement, ticket.Release })
            {
                if (pickup == null || pickup.Request.IntakeVersion != input.Version + 1) continue;
                var detail = pickup.Request.Action == PickupAction.Settle ?
                    $"Simulated final payment {Money(pickup.Request.Amount)}" : "Picked up · Released to claimant";
                Log.Children.Add(new TextBlock { Text = $"{pickup.Recorded.LocalDateTime:MMM d, yyyy  h:mm tt}   ·   {pickup.Request.Staff}   ·   {detail}" });
            }
        }
        var r = job.Request;
        Stage.Text = $"{job.Ticket}   /   ACCEPTED   ·   REVISION 1   ·   {job.Accepted.LocalDateTime:MMM d, yyyy  h:mm tt}";
        Identity.Text = $"{r.CustomerLabel}   ·   {r.Piece}";
        Custody.Text = $"Due {r.Promised:MMM d, yyyy}   ·   Tag {job.Tag}\nCustomer-owned   ·   {Summary(ticket)}";
        Render(r.Review);
        ShowBalance(r.Review, r.Deposit + ticket.FinalPayment);
    }

    private void ShowBalance(JobReview snapshot, decimal amount)
    {
        Paid.Text = Money(amount);
        Balance.Text = Money(snapshot.Design.Estimate.Total - amount);
    }

    private void Render(JobReview snapshot)
    {
        Detail.IsVisible = true;
        var d = snapshot.Design;
        var now = d.Estimate;
        var saved = snapshot.SavedPrice;
        Price.Text = Money(now.Total);
        string materials = snapshot.MaterialsSaved == DateTimeOffset.MinValue ? "Sample" :
            snapshot.MaterialsSaved.LocalDateTime.ToString("MMM d, yyyy h:mm tt", Us);
        Version.Text = $"PRICING {snapshot.PricingRevision}    /    MATERIALS   {materials}";
        Description.Text = DesignSummary(d);
        Charges.Children.Clear();
        void Row(string name, decimal value, decimal prior)
        {
            var row = new Grid { ColumnDefinitions = new("*,Auto") };
            row.Children.Add(new TextBlock { Text = name + (prior != value ? $"   ·   Was {Money(prior)}" : "") });
            var price = new TextBlock { Text = Money(value), FontWeight = FontWeight.SemiBold };
            Grid.SetColumn(price, 1);
            row.Children.Add(price);
            Charges.Children.Add(row);
        }
        Row("Frame", now.Frame, saved.Frame);
        Row("Glazing", now.Glass, saved.Glass);
        Row("Mats", now.Mats, saved.Mats);
        Row("Labor", now.Labor, saved.Labor);
        Row("Brass corners", now.BrassCorners, saved.BrassCorners);
        Row("Extra openings and cuts", now.ExtraCuts, saved.ExtraCuts);
        Row("Mounting", now.Mounting, saved.Mounting);
        Comparison.Text = now == saved ? "All seven charges match the saved design." :
            $"Saved design {Money(saved.Total)}   ·   Changed charges shown above.";
    }

    internal static string DesignSummary(CounterDraft d)
    {
        string glass = d.Glass switch { Glazing.Regular => "Regular glass", Glazing.UV => "UV glass", _ => "Museum-grade acrylic" };
        return $"{d.Width} × {d.Height} in   ·   {d.Profile} {d.ProfileCode}   ·   {glass}\n" +
            (d.Mats.Length == 0 ? "No mat" : $"{d.Border} in border   ·   " +
                string.Join(" / ", d.Mats.Zip(d.MatCodes, (n,c) => $"{n} {c}"))) +
            $"\n{d.Hours} hr   ·   {(d.MuseumMount ? "Museum" : "Standard")} mount" +
            (d.Groove ? "   ·   V-groove" : "") + (d.Corners ? "   ·   Brass corners" : "") +
            (d.Openings > 0 ? $"   ·   Extra openings × {d.Openings}" : "") +
            (d.Objects > 0 ? $"   ·   Objects × {d.Objects}" : "");
    }
}
