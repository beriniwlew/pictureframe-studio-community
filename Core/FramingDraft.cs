namespace PictureFrame;

// USD totals entered per job. Blank means unknown, including on a customer-supplied print.
public sealed record Estimate(decimal? PrintCost, decimal? Materials, decimal? Labor,
    decimal? EditionPrice, decimal? FramingCharge, bool ReviewNeeded = false)
{
    public decimal? Cost => PrintCost + Materials + Labor;
    public decimal? Price => EditionPrice + FramingCharge;
    public decimal? Profit => ReviewNeeded ? null : Price - Cost;
    public decimal? Margin => Price > 0 ? Profit / Price : null;

    public bool Valid => new[] { PrintCost, Materials, Labor, EditionPrice, FramingCharge }
        .All(v => v is null || (v >= 0 && v <= 999999.99m && decimal.Round(v.Value, 2) == v));
}

// The demo inventory has one edition per work. Reject mismatched snapshots on reopen.
public sealed record EditionKey(string Title, string Artist, int Year, int Width, int Height,
    string Medium, int Run, int Proofs, int Palette)
{
    public static EditionKey From(Artwork work) => new(work.Title, work.Artist, work.Year, work.Width,
        work.Height, work.Medium, work.Edition.Size, work.Edition.Proofs, work.Palette);
}

public sealed record FramePlan(string Preset, string Finish, decimal Rail, decimal MatWidth,
    int Layers, string[] Colors, Estimate Estimate);

public sealed record FramingDraft(int Version, string Name, DateTimeOffset Saved,
    EditionKey Edition, FramePlan Left, FramePlan Right, MaterialRates? Rates = null)
{
    public override string ToString() => $"{Name}  ·  {Saved.LocalDateTime:MMM d, yyyy HH:mm:ss.fff}";
}
