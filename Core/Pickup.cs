namespace PictureFrame;

public enum PickupAction { Settle, Release }

// Keep the presented claim out of the event and the customer receipt.
public sealed record PickupRequest(Guid Operation, long Ticket, int IntakeVersion, int CheckCount,
    int WorkCount, PickupAction Action, string Tag, string Staff, decimal Amount, bool HandoffConfirmed);
public sealed record PickupEntry(PickupRequest Request, DateTimeOffset Recorded);

public sealed partial record WorkshopTicket
{
    public PickupEntry? Settlement { get; init; }
    public PickupEntry? Release { get; init; }
    public decimal FinalPayment => Settlement?.Request.Amount ?? 0;
    public decimal Remaining => Job.Request.Balance - FinalPayment;
    public bool Completed => Release != null;

    public void VerifyClaim(PickupRequest request, string claim)
    {
        if (request.Ticket != Job.Number || request.Tag != Job.Tag ||
            string.IsNullOrWhiteSpace(claim) || claim != Job.Request.Claim)
            throw new InvalidDataException("Check the claim and artwork tag. Both must match this ticket.");
    }

    public void ValidatePickup(PickupRequest input)
    {
        if (input.Operation == Guid.Empty || input.Ticket != Job.Number || input.Tag != Job.Tag ||
            string.IsNullOrWhiteSpace(input.Staff) || input.Staff.Length > 32)
            throw new InvalidDataException("Check the tag and enter a practice staff alias.");
        if (!PickupReady || input.IntakeVersion != Intake.State.Version ||
            input.CheckCount != Checks.Count || input.WorkCount != Work.Count)
            throw new InvalidDataException("Pickup status changed. Close and refresh Jobs before continuing.");
        switch (input.Action)
        {
            case PickupAction.Settle when !input.HandoffConfirmed && Settlement == null &&
                Remaining > 0 && input.Amount == Remaining:
                return;
            case PickupAction.Release when input.HandoffConfirmed && Remaining == 0 && input.Amount == 0:
                return;
            default:
                throw new InvalidDataException("Verify the exact outstanding balance and confirm handoff separately.");
        }
    }
}
