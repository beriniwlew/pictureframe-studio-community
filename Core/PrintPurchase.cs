namespace PictureFrame;

public enum PurchaseStatus { OnOrder, Received, Canceled }

// This exercise covers one artwork and two distinct runs.
public sealed record PrintPurchase(long Id, Kind Run, int Number, string Supplier, decimal Expected,
    PurchaseStatus Status, decimal? Actual = null, DateOnly? Received = null)
{
    public static readonly IReadOnlyList<string> Suppliers = Array.AsReadOnly<string>(["Riverbend Editions", "Pine Hill Press"]);
    public static int Limit(Kind run) => run == Kind.Numbered ? 60 : 10;
    public static string Mark(Kind run, int n) => run == Kind.Numbered ? $"{n}/60" : $"AP {n}/10";
    public string Fraction => Mark(Run, Number);
    public string Reference => $"PO-{Id:000}";
    public CopyKey Key => new("Practice", $"SK-P{Id:000}");
    public GalleryPrint Print => new(Key, Fraction, Actual!.Value, $"GF-P{Id:000}")
        { PurchaseSource = $"{Reference} · {Supplier}" };
    public PrintFinance Cost => new(Actual!.Value, 0, 0, 0, 0, null) { Acquired = Received };

    public bool Valid => Id > 0 && Enum.IsDefined(Run) && Enum.IsDefined(Status) &&
        Number >= 1 && Number <= Limit(Run) && Suppliers.Contains(Supplier) &&
        Expected > 0 && OrderCheck.ValidMoney(Expected) &&
        (Status == PurchaseStatus.Received
            ? Actual is decimal cost && cost > 0 && OrderCheck.ValidMoney(cost) && Received.HasValue
            : Actual == null && Received == null);

    public string? Blocked(IEnumerable<PrintPurchase> existing)
    {
        if (!Valid || Status != PurchaseStatus.OnOrder) return "Check the print number, supplier and expected cost.";
        if (GalleryPrint.Samples.Any(p => p.Fraction == Fraction) ||
            existing.Any(p => p.Fraction == Fraction && p.Status != PurchaseStatus.Canceled))
            return $"{Fraction} is already on file or on order. Check its history.";
        return null;
    }
}

public sealed record PurchaseReview(CopyLedger Ledger, IReadOnlyList<PrintPurchase> Orders)
{
    public StockReview Review(Kind run, int target)
    {
        var stock = Ledger.Prints.Where(p => p.Fraction.StartsWith("AP ", StringComparison.Ordinal) ==
            (run == Kind.Proof)).Select(p => Ledger.Read(p.Key)).ToArray();
        var available = stock.Count(s => s.CanOffer);
        var pending = stock.Count(s => s.OnSite && !s.Checked && !s.HasProblem && s.Commitment == Claim.None);
        var incoming = Orders.Count(o => o.Run == run && o.Status == PurchaseStatus.OnOrder);
        return new(available, pending, incoming, Math.Max(0, target - available - incoming - pending));
    }
}

public record StockReview(int Available, int PendingCheck, int Ordered, int Shortfall);
