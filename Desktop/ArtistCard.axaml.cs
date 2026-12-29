using Avalonia.Controls;

namespace PictureFrame;

public partial class ArtistCard : UserControl
{
    public ArtistCard() => InitializeComponent();

    public void Display(ArtistEntry? entry, bool offline)
    {
        Empty.IsVisible = entry == null;
        Body.IsVisible = entry != null;
        Heading.Text = entry?.Title;
        Byline.Text = entry == null ? null :
            $"{ArtistEntry.Artist}   ·   Artist confirmed   ·   {entry.ConfirmedAt.LocalDateTime:MMM d, yyyy}";
        Original.Text = entry?.Original;
        Story.Text = entry?.Story;
        Edition.Text = entry?.Edition is { } e
            ? $"{e.Material}   ·   {e.Sheet}\n{e.Run} numbered prints   /   {e.Proofs} artist’s proofs" : null;
        Original.IsVisible = Original.Text != null;
        Story.IsVisible = Story.Text != null;
        Edition.IsVisible = Edition.Text != null;
        bool image = entry?.Illustration is IllustrationUse.Gallery or IllustrationUse.Listing;
        Picture.IsVisible = Credit.IsVisible = image;
        Picture.Child = image ? new Landscape(0) : null;
        Credit.Text = !image ? null : entry!.CanListIllustration(offline)
            ? "Sample illustration   ·   Listing allowed" : "Sample illustration   ·   Gallery view only";
    }
}
