namespace PictureFrame;

// Stable references within one fictional gallery. A job can also stand alone.
public sealed record CustomerProfile(string Reference, string Alias, string? CollectorId)
{
    public string Role => CollectorId == null ? "Framing only" : $"Collector {CollectorId}";
    public string Caption => $"{Alias}   ·   {Reference}   ·   {Role}";
}

// Deliberately excludes the pickup claim, payment details and staff notes.
public sealed record DirectoryJob(long Number, string Ticket, string Piece, DateOnly Promised, string Status, bool Completed);
public sealed record CustomerSummary(CustomerProfile Person, string[] Interests,
    CollectorActivity[] Activity, DirectoryJob[] Jobs);

public static class CustomerDirectory
{
    public static readonly IReadOnlyList<CustomerProfile> Profiles = Array.AsReadOnly<CustomerProfile>([
        new("D01", "Aspen", "C01"),
        new("D04", "Aspen", null),
        new("D02", "Cedar", "C02"),
        new("D03", "Willow", "C03")
    ]);

    public static CustomerProfile? Find(string? reference) =>
        Profiles.SingleOrDefault(p => p.Reference == reference);

    public static CustomerSummary? Read(string reference, CollectorBook? book, IEnumerable<WorkshopTicket> tickets)
    {
        if (Find(reference) is not { } person) return null;
        var jobs = tickets.Where(t => t.Job.Request.CustomerReference == reference)
            .OrderBy(t => t.Completed).ThenBy(t => t.Job.Request.Promised)
            .Select(t => new DirectoryJob(t.Job.Number, t.Job.Ticket, t.Job.Request.Piece,
                t.Job.Request.Promised, t.Status, t.Completed)).ToArray();
        if (person.CollectorId is not string id || book == null) return new(person, [], [], jobs);
        return new(person, book.Interests.Where(i => i.CollectorId == id).Select(i => i.Item).ToArray(),
            book.Activity(id), jobs);
    }
}
