namespace PictureFrame;

// Stable product references keep an old design from silently switching materials.
public sealed record CounterDraft(int Version, DateTimeOffset Saved, EditionKey? Edition,
    string Width, string Height, string Profile, string ProfileCode, decimal Rail, decimal Border,
    string[] Mats, string[] MatCodes, Glazing Glass, bool MuseumMount, decimal Hours, bool Groove,
    bool Corners, int Openings, int Objects, CounterEstimate Estimate)
{
    public bool Valid => Version == 1 && Saved != default &&
        Width.Length <= 14 && Height.Length <= 14 &&
        CounterEstimate.Inches(Width) != null && CounterEstimate.Inches(Height) != null &&
        Profile.Length is > 0 and <= 32 && ProfileCode.Length is > 0 and <= 32 &&
        Mats.Length <= 3 && MatCodes.Length == Mats.Length &&
        Mats.Concat(MatCodes).All(s => s is { Length: > 0 and <= 32 }) &&
        Enum.IsDefined(Glass) && Hours is >= 0 and <= 12 && Hours % .5m == 0 &&
        Openings is >= 0 and <= 20 && Objects is >= 0 and <= 20 &&
        (Mats.Length > 0 || (!Groove && Openings == 0)) &&
        Estimate.Valid;
}
