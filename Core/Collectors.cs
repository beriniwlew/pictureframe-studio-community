namespace PictureFrame;

// Stable aliases only. All print requests refer to Invented Sky in this exercise.
public sealed record Collector(string Id, string Alias)
{
    public static readonly IReadOnlyList<Collector> Samples = Array.AsReadOnly<Collector>([
        new("C01", "Aspen"), new("C02", "Cedar"), new("C03", "Willow")
    ]);
    public static Collector? Find(string? id) => Samples.SingleOrDefault(c => c.Id == id);
    public static readonly IReadOnlyList<string> Artists = Array.AsReadOnly(["Eden Lake", "Iris Vale", "Milo Reed"]);
    public static readonly IReadOnlyList<string> Marks = Enum.GetValues<Kind>()
        .SelectMany(run => Enumerable.Range(1, PrintPurchase.Limit(run)).Select(n => PrintPurchase.Mark(run, n)))
        .ToArray();
}

public sealed record Interest(string CollectorId, string Item)
{
    public bool Valid => Collector.Find(CollectorId) != null &&
        (Collector.Artists.Contains(Item) || Collector.Marks.Contains(Item));
}

public sealed record CollectorActivity(GalleryPrint Print, DateTimeOffset Started, CopyState Last, DateTimeOffset? ReturnedAt)
{
    public bool Returned => ReturnedAt.HasValue;
    public bool Purchased => Last.Commitment == Claim.Sold;
    public string Finish => Last.Frame != null
        ? $"Walnut W-100 · {(Last.Frame.Suede ? "Suede IS-01" : "Ivory I-01")} · UV G-20"
        : Last.Figures?.Format switch
        {
            SaleFormat.Framed => "Framed · Design unknown",
            SaleFormat.Unframed => "Unframed",
            _ => "Frame choice unknown"
        };
}

public sealed record CollectorBook(PurchaseReview Stock, IReadOnlyList<Interest> Interests)
{
    public IEnumerable<Collector> Waiting(string mark) =>
        Collector.Samples.Where(c => Interests.Contains(new Interest(c.Id, mark)));

    // The selected mark can be a request for a print we have yet to receive.
    public string? PreferredMark(Collector collector)
    {
        var records = Stock.Ledger.Prints.Where(p => Stock.Ledger.Read(p.Key).CollectorId == collector.Id).ToArray();
        return records.FirstOrDefault(p => Stock.Ledger.Read(p.Key).Commitment is Claim.Phone or Claim.Counter)?.Fraction
            ?? Interests.FirstOrDefault(i => i.CollectorId == collector.Id && Collector.Marks.Contains(i.Item))?.Item
            ?? records.FirstOrDefault()?.Fraction;
    }

    public string Status(string mark)
    {
        var p = Stock.Ledger.Prints.SingleOrDefault(p => p.Fraction == mark);
        if (p == null) return Stock.Orders.Any(o => o.Fraction == mark && o.Status == PurchaseStatus.OnOrder)
            ? "On order" : "Not on file";
        var state = Stock.Ledger.Read(p.Key);
        var alias = Collector.Find(state.CollectorId)?.Alias;
        return $"{p.Key.Label} · {state.Availability}" + (alias == null ? "" : $" · {alias}");
    }

    public CollectorActivity[] Activity(string id)
    {
        var result = new List<CollectorActivity>();
        foreach (var p in Stock.Ledger.Prints)
        {
            // Follow each sale through corrections, then end it at the return.
            CollectorActivity? current = null;
            foreach (var e in Stock.Ledger.History(p.Key).Reverse())
            {
                if (e.Action == CopyAction.BuyerReturn && current != null)
                    result.Add(current with { ReturnedAt = e.RecordedAt });
                if (e.After.CollectorId != id) { current = null; continue; }
                current = current == null || e.Action == CopyAction.Sell
                    ? new(p, e.RecordedAt, e.After, null) : current with { Last = e.After };
            }
            if (current != null) result.Add(current);
        }
        return result.OrderByDescending(a => a.Started).ToArray();
    }
}
