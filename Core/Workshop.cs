namespace PictureFrame;

public enum PrepResult { Prepared, Shortage, DesignConcern, Both }

public sealed record PrepRequest(Guid Operation, long Ticket, int IntakeVersion, int PreviousChecks,
    string Tag, string Staff, PrepResult Result, string Note, bool DesignMatches, bool MaterialsSetAside);

public sealed record PrepEntry(PrepRequest Check, DateTimeOffset Recorded);

public sealed partial record WorkshopTicket(IntakeHistory Intake, IReadOnlyList<PrepEntry> Checks)
{
    public FramingJob Job => Intake.Job;
    public PrepRequest? Last => Checks.LastOrDefault()?.Check;
    public bool Short => Last?.Result is PrepResult.Shortage or PrepResult.Both;
    public bool Disputed => Last?.Result is PrepResult.DesignConcern or PrepResult.Both;
    public bool Prepared => Intake.State.ChecksMet && Last?.Result == PrepResult.Prepared &&
        Last.IntakeVersion == Intake.State.Version;
    private string PrepStatus => !Intake.State.ChecksMet ? Intake.State.Status :
        Short && Disputed ? "Shortage and design hold" : Short ? "Material shortage" :
        Disputed ? "Design hold" : Prepared ? "Prepared · Work pending" :
        Last == null ? "Needs checks" : "Recheck required";

    public void Validate(PrepRequest input)
    {
        if (input.Ticket != Job.Number || input.IntakeVersion != Intake.State.Version ||
            input.PreviousChecks != Checks.Count)
            throw new InvalidDataException("This ticket changed. Refresh and review it again.");
        if (!Intake.State.ChecksMet)
            throw new InvalidDataException("Check the location and condition in Jobs first.");
        if (input.Tag != Job.Tag || input.Operation == Guid.Empty)
            throw new InvalidDataException("Check the artwork tag against this ticket.");
        if (string.IsNullOrWhiteSpace(input.Staff) || input.Staff.Length > 32 || input.Note.Length > 180)
            throw new InvalidDataException("Enter a practice staff alias and keep the note within 180 characters.");
        if (!Enum.IsDefined(input.Result) ||
            input.DesignMatches != (input.Result is PrepResult.Prepared or PrepResult.Shortage) ||
            input.MaterialsSetAside != (input.Result is PrepResult.Prepared or PrepResult.DesignConcern))
            throw new InvalidDataException("Confirm both checks or record what is missing.");
        if ((input.Result != PrepResult.Prepared || Short || Disputed) && string.IsNullOrWhiteSpace(input.Note))
            throw new InvalidDataException("Explain the problem or how the previous hold was resolved.");
    }
}
