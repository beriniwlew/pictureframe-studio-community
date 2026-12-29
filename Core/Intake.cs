namespace PictureFrame;

public enum IntakeAction { Receive, Move, Review }
public enum IntakePlace { Counter, Storage, Workshop }
public enum IntakeCondition { Clear, Concern }

public sealed record IntakeRequest(Guid Operation, long Ticket, int Version, IntakeAction Action,
    string Tag, string Staff, IntakePlace? Location, IntakeCondition? Condition, string Note);

public sealed record IntakeEvent(IntakeRequest Request, DateTimeOffset Recorded);

public sealed record IntakeState(int Version, IntakePlace? Location, IntakeCondition? Condition)
{
    public static IntakeState Empty => new(0, null, null);
    public bool ChecksMet => Location == IntakePlace.Workshop && Condition == IntakeCondition.Clear;
    public string Status => Version == 0 ? "Awaiting intake" : Condition == IntakeCondition.Concern
        ? "Condition hold" : ChecksMet ? "Intake checks met" : "Received";

    public IntakeState Apply(FramingJob job, IntakeRequest input)
    {
        if (input.Ticket != job.Number || input.Tag != job.Tag)
            throw new InvalidDataException("Tag mismatch. Check the physical label and the selected ticket.");
        if (input.Version != Version)
            throw new InvalidDataException("History changed. Review the latest entry before confirming again.");
        if (input.Operation == Guid.Empty || string.IsNullOrWhiteSpace(input.Staff) ||
            input.Staff.Length > 32 || input.Note.Length > 180)
            throw new InvalidDataException("Enter a staff alias and keep the note within 180 characters.");
        if (input.Location is { } place && !Enum.IsDefined(place) ||
            input.Condition is { } condition && !Enum.IsDefined(condition))
            throw new InvalidDataException("Unknown location or condition.");
        switch (input.Action)
        {
            case IntakeAction.Receive when Version == 0 && input.Location != null && input.Condition != null:
                break;
            case IntakeAction.Move when Version > 0 && input.Location != null &&
                input.Location != Location && input.Condition == null:
                break;
            case IntakeAction.Review when Version > 0 && input.Condition != null && input.Location == null:
                break;
            default:
                throw new InvalidDataException("Check the action, condition and new location. Receive a piece only once.");
        }
        if ((input.Action == IntakeAction.Review || input.Condition == IntakeCondition.Concern) &&
            string.IsNullOrWhiteSpace(input.Note))
            throw new InvalidDataException("Describe the concern or explain the condition review.");
        return new(Version + 1, input.Location ?? Location, input.Condition ?? Condition);
    }
}

public sealed record IntakeHistory(FramingJob Job, IntakeState State, IReadOnlyList<IntakeEvent> Events);
