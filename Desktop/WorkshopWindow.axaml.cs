using Avalonia.Controls;
using static PictureFrame.CounterPdf;
using Avalonia.Media;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

public partial class WorkshopWindow : Window
{
    private readonly JobStore store;
    private WorkshopTicket[] tickets = [];
    private WorkshopTicket? Selected => Tickets.SelectedIndex >= 0 && Tickets.SelectedIndex < tickets.Length
        ? tickets[Tickets.SelectedIndex] : null;
    private Guid operation;

    public WorkshopWindow() : this(DraftFolder.Local().Jobs, null) { }

    public WorkshopWindow(JobStore store, long? selected)
    {
        InitializeComponent();
        this.store = store;
        Filter.ItemsSource = new[] { "All jobs", "Needs checks", "Holds", "Prepared", "Awaiting workshop",
            "In progress", "Inspection", "Transfer to counter", "Ready for pickup", "Resume required", "Rework", "Picked up" };
        Filter.SelectedIndex = 0;
        Match.ItemsSource = new[] { "Matches accepted design", "Design concern" };
        Stock.ItemsSource = new[] { "All set aside for this job", "Material shortage" };
        Filter.SelectionChanged += (_, _) => Reload();
        Refresh.Click += (_, _) => Reload(Selected?.Job.Number);
        Tickets.SelectionChanged += (_, _) => Render();
        Record.Click += (_, _) => SubmitStep();
        Step.SelectionChanged += (_, _) => UpdateStep();
        CheckAgain.Click += (_, _) =>
        {
            Form.IsVisible = !Form.IsVisible;
            CheckAgain.Content = Form.IsVisible ? "Back to work steps" : "Report a hold or recheck";
            Record.IsEnabled = !Form.IsVisible && Step.SelectedIndex >= 0;
            Step.IsEnabled = !Form.IsVisible;
        };
        Save.Click += (_, _) => Submit();
        Reload(selected);
    }

    private static bool Hold(WorkshopTicket t) => t.Short || t.Disputed ||
        t.Intake.State.Condition == IntakeCondition.Concern;

    private bool Include(WorkshopTicket t) => Filter.SelectedIndex switch
    {
        1 => t.Intake.State.ChecksMet && !Hold(t) && !t.Prepared,
        2 => Hold(t),
        3 => t.Prepared && t.Work.Count == 0,
        4 => !t.Completed && !t.Intake.State.ChecksMet && !Hold(t) && !t.PickupReady,
        5 => t.Active,
        6 => t.AwaitingInspection,
        7 => t.AwaitingTransfer,
        8 => t.PickupReady,
        9 => t.NeedsResume,
        10 => t.OpenRework != null,
        11 => t.Completed,
        _ => true
    };

    private static bool FileError(Exception e) => e is IOException or SqliteException or
        UnauthorizedAccessException or InvalidDataException or JsonException or FormatException or OverflowException;

    private void Reload(long? selected = null)
    {
        Tickets.Items.Clear();
        tickets = [];
        Detail.IsVisible = false;
        Counts.Text = Warning.Text = "";
        try
        {
            var all = store.Workshop(out var errors);
            tickets = all.Where(Include).ToArray();
            Counts.Text = $"{tickets.Length} OF {all.Count}   /   DUE DATE FIRST";
            Warning.Text = errors.Count == 0 ? "" : "Unreadable tickets · " + string.Join(", ", errors.Select(id => $"J-{id:D5}"));
            foreach (var t in tickets)
            {
                var due = t.Job.Request.Promised;
                var label = t.Completed ? "Promised" : due < DateOnly.FromDateTime(DateTime.Today) ? "Overdue" : "Due";
                Tickets.Items.Add(new TextBlock { Text =
                    $"{t.Job.Ticket}    ·    {label} {due:MMM d, yyyy}\n{t.Job.Request.Piece}\n{t.Status}",
                    MaxWidth = 258, LineHeight = 22,
                    Foreground = Brush.Parse(Hold(t) ? "#641F11" : "#14353C") });
            }
            if (tickets.Length > 0)
                Tickets.SelectedIndex = selected.HasValue ? Array.FindIndex(tickets, t => t.Job.Number == selected) : 0;
            Message.Text = selected.HasValue && Selected == null ? "Requested ticket unavailable. Refresh and check its number." : all.Count == 0 ? "No readable tickets. Accept a fictional design at the counter first."
                : tickets.Length == 0 ? "No jobs match this filter." : "Practice only. Saving checks does not start work.";
        }
        catch (Exception e) when (FileError(e))
        {
            Message.Text = "Queue unavailable. Check the local practice files and refresh.";
        }
    }

    private static string Result(PrepResult value) => value switch
    {
        PrepResult.Prepared => "Design confirmed and materials set aside",
        PrepResult.Shortage => "Material shortage",
        PrepResult.DesignConcern => "Design concern",
        _ => "Material shortage and design concern"
    };

    private void Render()
    {
        if (Selected is not { } t) { Detail.IsVisible = false; return; }
        operation = Guid.NewGuid();
        Scroll.Offset = default;
        var job = t.Job;
        var state = t.Intake.State;
        Detail.IsVisible = true;
        Ticket.Text = $"{job.Ticket}   /   {job.Tag}   /   Due {job.Request.Promised:MMM d, yyyy}";
        Piece.Text = job.Request.Piece;
        State.Text = ((t.Completed || state.Location == null) ? "" : $"{state.Location}   ·   ") + t.Status;
        State.Foreground = Brush.Parse(Hold(t) || t.OpenRework != null ? "#903C26" : "#196E62");
        Next.Text = t.Completed ? "Released to claimant. See Jobs for the practice receipt."
            : t.PickupReady ? "Inspection passed and counter receipt recorded. Verify the claim and balance before any release."
            : t.AwaitingTransfer ? "In Jobs, record Move artwork to Counter after arrival. A different move requires fresh checks."
            : t.AwaitingInspection ? "Inspect the finished piece against the accepted design. Record a pass or send it back for rework."
            : t.NeedsResume ? "Confirm the new checks and explain how work can resume. Finish and inspect again."
            : t.Active ? "Record progress or finish the work for inspection."
            : !state.ChecksMet ? "Open Jobs to verify intake, location and condition."
            : t.Prepared ? "Preparation recorded. Work has not started."
            : "Compare the physical piece and materials with the accepted design.";
        if (state.Condition == IntakeCondition.Concern)
            Next.Text += "\nCondition hold · " + t.Intake.Events.Last(e => e.Request.Condition != null).Request.Note;
        if (t.Last is { } prior && (t.Short || t.Disputed))
            Next.Text += $"\n{Result(prior.Result)} · {prior.Note}";
        var d = job.Request.Review.Design;
        var w = CounterEstimate.Inches(d.Width)!.Value;
        var h = CounterEstimate.Inches(d.Height)!.Value;
        Design.Text = "Opening " + JobsWindow.DesignSummary(d) +
            $"\nGlazing {Inches(w + 2 * d.Border)} × {Inches(h + 2 * d.Border)} in   ·   Rail {Inches(d.Rail)} in   ·   Verify before cutting";
        if (t.OpenRework is { } issue)
            Next.Text += "\nRework · " + issue.Note;
        Form.IsVisible = state.ChecksMet && !t.Prepared;
        WorkPanel.IsVisible = t.Prepared;
        CheckAgain.Content = "Report a hold or recheck";
        Step.IsEnabled = true;
        Step.ItemsSource = t.Allowed.Select(ActionName).ToArray();
        Step.SelectedIndex = t.Allowed.Count == 1 && !t.AwaitingTransfer ? 0 : -1;
        WorkTag.Text = Worker.Text = WorkNote.Text = "";
        UpdateStep();
        WorkCard.IsVisible = t.Work.Count > 0;
        WorkLog.Children.Clear();
        foreach (var e in t.Work.Reverse())
            WorkLog.Children.Add(new TextBlock { Text = $"{e.Recorded.LocalDateTime:MMM d  h:mm tt}   ·   {e.Request.Staff}   ·   {Past(e.Request.Action)}" +
                (e.Request.Note.Length == 0 ? "" : "\n" + e.Request.Note) });
        Form.IsEnabled = Save.IsEnabled = true;
        Match.SelectedIndex = Stock.SelectedIndex = -1;
        TagEntry.Text = Staff.Text = Note.Text = "";
        History.Children.Clear();
        HistoryCard.IsVisible = t.Checks.Count != 0;
        foreach (var entry in t.Checks.Reverse())
            History.Children.Add(new TextBlock { Text =
                $"{entry.Recorded.LocalDateTime:MMM d  h:mm tt}   ·   {entry.Check.Staff}   ·   {Result(entry.Check.Result)}" +
                (entry.Check.Note.Length > 0 ? "\n" + entry.Check.Note : "") });
    }

    private void Submit()
    {
        if (Selected is not { } t || !t.Intake.State.ChecksMet || !Form.IsEnabled) return;
        if (Match.SelectedIndex < 0 || Stock.SelectedIndex < 0)
        {
            Message.Text = "Choose the outcome of both checks.";
            return;
        }
        bool design = Match.SelectedIndex == 0, stock = Stock.SelectedIndex == 0;
        var result = design ? stock ? PrepResult.Prepared : PrepResult.Shortage
            : stock ? PrepResult.DesignConcern : PrepResult.Both;
        var input = new PrepRequest(operation, t.Job.Number, t.Intake.State.Version, t.Checks.Count,
            TagEntry.Text?.Trim() ?? "", Staff.Text?.Trim() ?? "", result, Note.Text?.Trim() ?? "", design, stock);
        try
        {
            store.Prepare(input, t.Work.Count);
            Reload(t.Job.Number);
            if (Selected?.Job.Number == t.Job.Number)
                Message.Text = $"{t.Job.Ticket} saved. {Result(result)}. Review the current stage.";
            else if (Counts.Text?.Length > 0)
                Message.Text = $"{t.Job.Ticket} saved. {Result(result)}. Check All jobs for the latest status.";
        }
        catch (InvalidDataException e)
        {
            try
            {
                var latest = store.Workshop(out _).FirstOrDefault(x => x.Job.Number == t.Job.Number);
                if (latest == null || latest.Intake.State.Version != t.Intake.State.Version || latest.Checks.Count != t.Checks.Count || latest.Work.Count != t.Work.Count)
                {
                    Reload(t.Job.Number);
                    Message.Text = $"{t.Job.Ticket} changed. No checks saved. Review the current ticket before trying again.";
                    return;
                }
                Message.Text = e.Message;
            }
            catch (Exception error) when (FileError(error))
            {
                Form.IsEnabled = false;
                Message.Text = "Cannot verify this ticket. Refresh before continuing.";
            }
        }
        catch (Exception e) when (FileError(e))
        {
            Form.IsEnabled = false;
            Message.Text = "Save not confirmed. Refresh and check the preparation history before retrying.";
        }
    }
}
