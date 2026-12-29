namespace PictureFrame;

// The sample labels are fixed. A single gallery order stays with its print through resale.
public sealed record GalleryPrint(CopyKey Key, string Fraction, decimal Acquisition, string Order)
{
    public string? PurchaseSource { get; init; }
    public static readonly IReadOnlyList<GalleryPrint> Samples = Array.AsReadOnly<GalleryPrint>([
        new(new("Practice", "SK-701"), "7/60", 80, "GF-01"),
        new(new("Practice", "SK-802"), "8/60", 80, "GF-02"),
        new(new("Practice", "SK-703"), "AP 7/10", 125, "GF-03")
    ]);
}

public sealed record GalleryFrame(GalleryPrint Print, bool Suede, decimal Rail, decimal Mat,
    decimal Glass, decimal Backing, decimal Hardware, WorkAction Stage = WorkAction.Start)
{
    public decimal Materials => Rail + Mat + Glass + Backing + Hardware;
    public decimal Combined => Print.Acquisition + Materials;
    public bool CanStart(CopyKey key) => Stage == WorkAction.Start && Print?.Key == key &&
        new[] { Rail, Mat, Glass, Backing, Hardware }.All(n => n >= 0 && n <= 999999 && decimal.Round(n, 2) == n);
}
