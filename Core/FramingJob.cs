namespace PictureFrame;

// One customer-owned piece per ticket. No sale, physical receipt or real payment.
public sealed record JobReview(CounterDraft Design, int PricingRevision, DateTimeOffset MaterialsSaved,
    CounterEstimate SavedPrice)
{
    public static JobReview Prepare(CounterDraft saved, MaterialRates rates, PricingRules pricing, int revision)
    {
        if (!saved.Valid || saved.Edition != null || !rates.Valid || !pricing.Valid || revision < 0 ||
            !rates.Mouldings.TryGetValue(saved.Profile, out var rail) || rail.Code != saved.ProfileCode ||
            saved.Mats.Where((name, i) => !rates.Boards.TryGetValue(name, out var mat) ||
                mat.Code != saved.MatCodes[i]).Any())
            throw new InvalidDataException("Check the design and material codes.");

        var layout = new FrameLayout(CounterEstimate.Inches(saved.Width)!.Value,
            CounterEstimate.Inches(saved.Height)!.Value, saved.Rail, saved.Border, saved.Mats.Length);
        var price = CounterEstimate.Practice(rates.Calculate(layout, saved.Profile, saved.Mats), saved.Glass,
            saved.MuseumMount, saved.Hours, saved.Groove, saved.Corners, saved.Openings, saved.Objects, pricing);
        if (price == null || !price.Valid) throw new InvalidDataException("A complete current price is required.");
        return new(saved with { Mats = [.. saved.Mats], MatCodes = [.. saved.MatCodes], Estimate = price },
            revision, rates.Saved, saved.Estimate);
    }
}

public sealed record JobRequest(JobReview Review, string Alias, string Piece, string Claim,
    DateOnly Promised, decimal Deposit)
{
    // Absent on older tickets. Never infer a reference from an alias.
    public string? CustomerReference { get; init; }
    public string CustomerLabel => CustomerReference == null ? Alias : $"{Alias} · {CustomerReference}";
    public decimal Balance => Review.Design.Estimate.Total - Deposit;

    public void Validate(DateOnly today)
    {
        if (CustomerReference != null && (CustomerDirectory.Find(CustomerReference) is not { } profile || profile.Alias != Alias))
            throw new InvalidDataException("Check the customer reference and alias together.");
        if (string.IsNullOrWhiteSpace(Alias) || string.IsNullOrWhiteSpace(Piece) || string.IsNullOrWhiteSpace(Claim)
            || Alias.Length > 32 || Piece.Length > 64 || Claim.Length > 24)
            throw new InvalidDataException("Enter a fictional alias, piece description and claim reference.");
        if (Promised < today) throw new InvalidDataException("Choose today or a later promise date.");
        if (Deposit < 0 || Balance < 0 || decimal.Round(Deposit, 2) != Deposit)
            throw new InvalidDataException("Enter a deposit from zero to the agreed total, in dollars and cents.");
    }
}

public sealed record FramingJob(long Number, DateTimeOffset Accepted, JobRequest Request)
{
    public string Ticket => $"J-{Number:D5}";
    public string Tag => $"ART-{Number:D5}";
}

public interface IJobStore
{
    FramingJob Accept(JobRequest request);
    IReadOnlyList<FramingJob> List();
}
