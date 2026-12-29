using Avalonia.Controls;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

public partial class IntakeWindow : Window
{
    // Avalonia's markup loader needs a default constructor.
    public IntakeWindow() { InitializeComponent(); SaveEntry.IsEnabled = false; }

    internal IntakeWindow(JobStore store, IntakeHistory history, IntakeAction action) : this()
    {
        var job = history.Job;
        var state = history.State;
        var operation = Guid.NewGuid();
        var title = action switch
        {
            IntakeAction.Receive => "Receive artwork",
            IntakeAction.Move => "Move artwork",
            _ => "Review condition"
        };
        Heading.Text = title;
        Subject.Text = $"{job.Ticket}   ·   {job.Request.Piece}   ·   {job.Request.CustomerLabel}";
        PlacePanel.IsVisible = action != IntakeAction.Review;
        ConditionPanel.IsVisible = action != IntakeAction.Move;
        if (action == IntakeAction.Move) NoteLabel.Text = "Movement note (optional)";
        Condition.ItemsSource = new[] { "Clear after inspection", "Needs review · hold for condition" };
        var button = action switch
        {
            IntakeAction.Receive => "Record receipt",
            IntakeAction.Move => "Record move",
            _ => "Record review"
        };
        void Update()
        {
            var last = history.Events.LastOrDefault();
            Current.Text = last == null ? "Awaiting intake   ·   Match the label before receiving." :
                $"{state.Location}   ·   {state.Status}   ·   Last entry by {last.Request.Staff}" +
                (last.Request.Note.Length > 0 ? $"\n{last.Request.Note}" : "");
            var concern = history.Events.LastOrDefault(e => e.Request.Condition != null);
            if (state.Condition == IntakeCondition.Concern && concern != null && concern != last)
                Current.Text += $"\nOpen concern · {concern.Request.Note}";
            Place.ItemsSource = Enum.GetValues<IntakePlace>().Where(p => p != state.Location).ToArray();
        }
        Update();
        SaveEntry.IsEnabled = true;
        SaveEntry.Content = button;
        TagEntry.TextChanging += (_, _) =>
        {
            if (Message.Text?.StartsWith("Tag mismatch", StringComparison.Ordinal) == true)
                Message.Text = "";
        };
        Cancel.Click += (_, _) => Close(false);
        Opened += (_, _) => TagEntry.Focus();
        SaveEntry.Click += (_, _) =>
        {
            SaveEntry.IsEnabled = false;
            try
            {
                var input = new IntakeRequest(operation, job.Number, state.Version, action,
                    TagEntry.Text?.Trim() ?? "", Staff.Text?.Trim() ?? "",
                    Place.SelectedItem is IntakePlace p ? p : null,
                    Condition.SelectedIndex < 0 ? null : (IntakeCondition)Condition.SelectedIndex,
                    Note.Text?.Trim() ?? "");
                if (PlacePanel.IsVisible && input.Location == null || ConditionPanel.IsVisible && input.Condition == null)
                    throw new InvalidDataException("Choose each required option.");
                store.Record(input);
                Close(true);
            }
            catch (InvalidDataException e)
            {
                Message.Text = e.Message;
                SaveEntry.IsEnabled = true;
                try
                {
                    var latest = store.History(job.Number);
                    if (latest.State.Version == state.Version) return;
                    if (latest.Events.Any(entry => entry.Request.Operation == operation))
                    {
                        SaveEntry.IsEnabled = false;
                        Message.Text = "The previous entry was saved. Close to review its details.";
                        return;
                    }
                    var target = Place.SelectedItem;
                    if (action == IntakeAction.Review && state.Condition != latest.State.Condition)
                        Condition.SelectedIndex = -1;
                    history = latest;
                    state = latest.State;
                    Update();
                    operation = Guid.NewGuid();
                    if (action == IntakeAction.Receive)
                    {
                        SaveEntry.IsEnabled = false;
                        Message.Text = "Already received. Close this form to review the history.";
                        return;
                    }
                    if (target is IntakePlace place && place != state.Location) Place.SelectedItem = place;
                    Message.Text = "History changed. Check the latest entry and confirm again.";
                    SaveEntry.Content = "Confirm updated entry";
                }
                catch (Exception error) when (ReadFailure(error))
                {
                    SaveEntry.IsEnabled = false;
                    Message.Text = "History unavailable. Close and refresh Jobs.";
                }
            }
            catch (Exception e) when (ReadFailure(e))
            {
                TagEntry.IsReadOnly = Staff.IsReadOnly = Note.IsReadOnly = true;
                Place.IsEnabled = Condition.IsEnabled = false;
                SaveEntry.IsEnabled = true;
                SaveEntry.Content = "Retry same entry";
                Message.Text = "Save not confirmed. Retry unchanged or close and check the history.";
            }
        };
    }

    private static bool ReadFailure(Exception e) => e is IOException or SqliteException or UnauthorizedAccessException
        or InvalidDataException or JsonException or FormatException or InvalidCastException or OverflowException;
}
