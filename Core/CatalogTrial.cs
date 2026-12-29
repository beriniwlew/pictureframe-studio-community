namespace PictureFrame;

// Shared descriptions contain no holdings. A work can have an original, editions, or both.
public record CatalogEdition(string Id, string Material, string Sheet, string RevisedSheet, int Run, int Proofs);
public record CatalogWork(string Id, string Title, string Artist, int Year, string? Original,
    IReadOnlyList<CatalogEdition> Editions);
public record Holding(CopyKey Key, string Inscription, string Material, string Measured,
    string Location, decimal Price, string Commitment, string PreviousSale);

public enum CatalogField { Sheet, ReferenceImage, Run }
public enum ReviewChoice { Pending, Accept, Defer, Dispute }
public record ReviewEvent(string EditionId, string Action);

public sealed class CatalogTrial
{
    public static readonly CatalogWork Prints = new("W-12", "Blue Passage", "Mira Vale", 2025, null,
        Array.AsReadOnly<CatalogEdition>([
            new("E-21", "Cotton paper", "20 × 10", "21 × 11", 60, 10),
            new("E-22", "Canvas", "30 × 15", "32 × 17", 60, 10)
        ]));
    public static readonly CatalogWork Original = new("W-11", "Last Light", "Mira Vale", 2024,
        "Oil on panel · 18 × 9 in", []);
    public static readonly CatalogWork Both = new("W-13", "Pine Sound", "Mira Vale", 2026,
        "Acrylic on wood · 24 × 12 in", Array.AsReadOnly<CatalogEdition>([
            new("E-23", "Rag paper", "18 × 9", "18 × 9", 40, 10)
        ]));

    public GalleryReview North { get; } = new(new(new("North Gallery", "PF-07"), "7/60",
        "Cotton paper", "21 × 11", "Cabinet A2", 340, "Phone hold", "Returned · $310"));
    public GalleryReview South { get; } = new(new(new("South Gallery", "PF-07"), "7/60",
        "Canvas", "32 × 17", "Cabinet B4", 525, "Uncommitted", "Returned · $490"));

    public string? ListingImage(GalleryReview gallery) =>
        Offline || !Owns(gallery) || gallery.Linked == null || gallery.Replacement ? null : "Study A";

    public bool Offline { get; set; }
    public bool Issued { get; private set; }
    public void IssueRevision()
    {
        if (!Offline) Issued = true;
    }

    // A single fictional release proposes changes for both editions of Blue Passage.
    public bool Link(GalleryReview gallery, string editionId)
    {
        if (Offline || !Owns(gallery) || gallery.Linked != null) return false;
        var match = Prints.Editions.SingleOrDefault(e => e.Id == editionId);
        if (match == null || match.Material != gallery.Copy.Material) return false;
        gallery.SetEdition(match);
        return true;
    }

    public void Unlink(GalleryReview gallery)
    {
        if (!Offline && Owns(gallery) && gallery.Linked != null) gallery.SetEdition(null);
    }

    private bool Owns(GalleryReview gallery) => gallery == North || gallery == South;

    public bool Review(GalleryReview gallery, string editionId, CatalogField field, ReviewChoice choice)
    {
        if (Offline || !Issued || !Owns(gallery) || gallery.Linked?.Id != editionId ||
            !Enum.IsDefined(field) || !Enum.IsDefined(choice) || choice == ReviewChoice.Pending ||
            (field == CatalogField.Run && choice == ReviewChoice.Accept)) return false;
        gallery.Record(field, choice);
        return true;
    }
}

public sealed class GalleryReview
{
    internal GalleryReview(Holding copy) => Copy = copy;
    public Holding Copy { get; }
    public CatalogEdition? Linked { get; private set; }
    private readonly List<ReviewEvent> history = [];
    private readonly Dictionary<CatalogField, ReviewChoice> choices = [];
    public IReadOnlyList<ReviewEvent> History => history.AsReadOnly();
    public ReviewChoice Decision(CatalogField field) => choices.GetValueOrDefault(field);
    public string? SavedSheet => Decision(CatalogField.Sheet) == ReviewChoice.Accept
        ? Linked?.RevisedSheet : Linked?.Sheet;
    public bool Replacement => Decision(CatalogField.ReferenceImage) == ReviewChoice.Accept;

    internal void SetEdition(CatalogEdition? edition)
    {
        history.Add(new((edition ?? Linked!).Id, edition == null ? "Unlinked" : $"Linked by {Copy.Material}"));
        Linked = edition;
        choices.Clear();
    }

    internal void Record(CatalogField field, ReviewChoice choice)
    {
        choices[field] = choice;
        history.Add(new(Linked!.Id, $"v2 · {field} · {choice}"));
    }
}
