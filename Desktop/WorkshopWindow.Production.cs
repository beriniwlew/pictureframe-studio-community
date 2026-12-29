namespace PictureFrame;

public partial class WorkshopWindow
{
    private static string ActionName(WorkAction action) => action switch
    {
        WorkAction.Start => "Start work",
        WorkAction.Resume => "Resume work",
        WorkAction.Progress => "Log progress",
        WorkAction.Finish => "Finish for inspection",
        WorkAction.Fail => "Fail and request rework",
        WorkAction.Pass => "Pass inspection",
        WorkAction.Rework => "Return for rework",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private static string Past(WorkAction action) => action switch
    {
        WorkAction.Start => "Work started",
        WorkAction.Resume => "Work resumed",
        WorkAction.Progress => "Progress recorded",
        WorkAction.Finish => "Finished for inspection",
        WorkAction.Fail => "Inspection failed",
        WorkAction.Pass => "Inspection passed",
        WorkAction.Rework => "Returned for rework",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    private void UpdateStep()
    {
        var allowed = Selected?.Allowed;
        var i = Step.SelectedIndex;
        Record.IsEnabled = !Form.IsVisible && allowed != null && i >= 0 && i < allowed.Count;
        Record.Content = Record.IsEnabled ? ActionName(allowed![i]) : "Record step";
        Hint.Text = !Record.IsEnabled ? "Choose the next action." :
            allowed![i] == WorkAction.Start ? "Confirm the tag, design and materials before starting." :
            "A note is required for this step.";
    }

    private void SubmitStep()
    {
        if (!Record.IsEnabled || Selected is not { } t || Step.SelectedIndex < 0) return;
        var action = t.Allowed[Step.SelectedIndex];
        var request = new WorkRequest(operation, t.Job.Number, t.Intake.State.Version, t.Checks.Count,
            t.Work.Count, action, WorkTag.Text?.Trim() ?? "", Worker.Text?.Trim() ?? "", WorkNote.Text?.Trim() ?? "");
        try
        {
            t.ValidateWork(request);
        }
        catch (InvalidDataException e)
        {
            Message.Text = e.Message;
            return;
        }

        Record.IsEnabled = false;
        try
        {
            store.RecordWork(request);
            Reload(t.Job.Number);
            if (Counts.Text?.Length > 0)
                Message.Text = $"{t.Job.Ticket} · {Past(action)}. See All jobs for the latest status.";
        }
        catch (Exception e) when (FileError(e))
        {
            Reload(t.Job.Number);
            Message.Text = "Step not confirmed. Review the current ticket and work history before retrying.";
        }
    }
}
