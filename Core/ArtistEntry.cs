namespace PictureFrame;

public enum IllustrationUse { Private, Gallery, Listing }

// Only confirmed values cross from the artist's draft to this gallery snapshot.
public sealed record ArtistEntry(string Title, string? Original, string? Story,
    CatalogEdition? Edition, IllustrationUse Illustration, DateTimeOffset ConfirmedAt)
{
    public const string Artist = "Mira Vale";
    public bool CanListIllustration(bool offline) => !offline && Illustration == IllustrationUse.Listing;
}

public sealed class ArtistDraft
{
    public string Title { get; set; } = "Across the Inlet";
    public string Original { get; set; } = "2026 · Oil on linen · 36 × 18 in";
    public string Story { get; set; } = "I painted the last strip of light on the water just before the ferry came in.";
    public string Material { get; set; } = "Cotton paper";
    public string Sheet { get; set; } = "24 × 12 in";
    public string Run { get; set; } = "75";
    public string Proofs { get; set; } = "5";
    public IllustrationUse Illustration { get; set; }

    private string? title, original, story;
    private CatalogEdition? edition;
    public bool TitleConfirmed => title != null && title == Title;
    public bool OriginalConfirmed => original != null && original == Original;
    public bool StoryConfirmed => story != null && story == Story;
    public bool EditionConfirmed => edition != null && edition == ReadEdition();
    public void ConfirmTitle(bool show) => title = show && !string.IsNullOrWhiteSpace(Title) ? Title : null;
    public void ConfirmOriginal(bool show) => original = show && !string.IsNullOrWhiteSpace(Original) ? Original : null;
    public void ConfirmStory(bool show) => story = show && !string.IsNullOrWhiteSpace(Story) ? Story : null;
    public void ConfirmEdition(bool show) => edition = show ? ReadEdition() : null;

    private CatalogEdition? ReadEdition()
    {
        if (string.IsNullOrWhiteSpace(Material) || string.IsNullOrWhiteSpace(Sheet) ||
            !int.TryParse(Run, out int run) || run < 1 || !int.TryParse(Proofs, out int proofs) || proofs < 0)
            return null;
        return new("E-24", Material, Sheet, Sheet, run, proofs);
    }

    public ArtistEntry? Preview() => !TitleConfirmed ? null :
        new(Title.Trim(), OriginalConfirmed ? original : null, StoryConfirmed ? story : null,
            EditionConfirmed ? edition : null, Illustration, DateTimeOffset.UtcNow);
}
