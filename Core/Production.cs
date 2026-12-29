namespace PictureFrame;

public enum WorkAction { Start, Progress, Finish, Fail, Pass, Resume, Rework }

public sealed record WorkRequest(Guid Operation, long Ticket, int IntakeVersion, int CheckCount,
    int PreviousSteps, WorkAction Action, string Tag, string Staff, string Note);
public sealed record WorkEntry(WorkRequest Request, DateTimeOffset Recorded);

public sealed partial record WorkshopTicket
{
    public IReadOnlyList<WorkEntry> Work { get; init; } = [];
    private WorkRequest? Latest => Work.LastOrDefault()?.Request;
    private bool Current => Prepared && Latest?.CheckCount == Checks.Count &&
        Latest.IntakeVersion == Intake.State.Version;

    // A direct handoff after a pass is the only movement that advances inspection.
    public bool PickupReady => !Completed && Latest is { Action: WorkAction.Pass } pass &&
        pass.CheckCount == Checks.Count && Intake.State.Version == pass.IntakeVersion + 1 &&
        Intake.State is { Location: IntakePlace.Counter, Condition: IntakeCondition.Clear } &&
        Intake.Events[^1].Request.Action == IntakeAction.Move;

    public bool AwaitingTransfer => Current && Latest?.Action == WorkAction.Pass;
    public bool AwaitingInspection => Current && Latest?.Action == WorkAction.Finish;
    public bool Active => Current && !AwaitingInspection && !AwaitingTransfer;
    public WorkRequest? OpenRework => Work.Reverse()
        .TakeWhile(e => e.Request.Action != WorkAction.Finish)
        .FirstOrDefault(e => e.Request.Action is WorkAction.Fail or WorkAction.Rework)?.Request;
    public bool NeedsResume => Prepared && Latest != null && !Current;
    public string Status => Completed ? "Picked up" : PickupReady && Remaining == 0 ? "Ready for pickup · Paid, awaiting release" :
        PickupReady ? "Ready for pickup" :
        AwaitingTransfer ? "Awaiting counter transfer" :
        AwaitingInspection ? "Awaiting inspection" :
        NeedsResume ? "Resume required" :
        Active ? OpenRework != null ? "Rework required" : "In progress" :
        Latest == null ? PrepStatus : $"Paused · {PrepStatus}";

    public IReadOnlyList<WorkAction> Allowed => !Prepared ? [] :
        Latest == null ? [WorkAction.Start] :
        NeedsResume ? [WorkAction.Resume] :
        AwaitingTransfer ? [WorkAction.Rework] :
        AwaitingInspection ? [WorkAction.Pass, WorkAction.Fail] :
        [WorkAction.Progress, WorkAction.Finish];

    public void ValidateWork(WorkRequest input)
    {
        if (input.Ticket != Job.Number || input.IntakeVersion != Intake.State.Version ||
            input.CheckCount != Checks.Count || input.PreviousSteps != Work.Count)
            throw new InvalidDataException("Ticket changed. Refresh and check the current stage.");
        if (!Allowed.Contains(input.Action))
            throw new InvalidDataException("This step is unavailable. Review the current ticket.");
        if (input.Operation == Guid.Empty || input.Tag != Job.Tag)
            throw new InvalidDataException("Check the physical tag against the ticket.");
        if (string.IsNullOrWhiteSpace(input.Staff) || input.Staff.Length > 32 || input.Note.Length > 180)
            throw new InvalidDataException("Enter a staff alias and keep notes within 180 characters.");
        if (input.Action != WorkAction.Start && string.IsNullOrWhiteSpace(input.Note))
            throw new InvalidDataException("Describe the work, inspection result or reason for this step.");
    }
}
