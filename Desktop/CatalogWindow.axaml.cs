using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using static PictureFrame.CatalogTrial;

namespace PictureFrame;

public partial class CatalogWindow : Window
{
    private readonly CatalogTrial trial = new();
    private readonly CatalogWork?[] works = [Prints, Original, Both, null];
    private IEnumerable<string> Titles => works.Select(w => w?.Title ?? "Salt Marsh   ·   Local only");
    private GalleryReview Current => Gallery.SelectedIndex == 0 ? trial.North : trial.South;

    private ArtistDesk desk = new();
    private ArtistEntry? snapshot;

    public CatalogWindow() : this(false) { }

    public CatalogWindow(bool offline)
    {
        InitializeComponent();
        trial.Offline = offline;
        Offline.IsChecked = offline;
        Gallery.ItemsSource = new[] { trial.North.Copy.Key.Gallery, trial.South.Copy.Key.Gallery };
        Work.ItemsSource = Titles.ToArray();
        Gallery.SelectedIndex = Work.SelectedIndex = 0;
        Gallery.SelectionChanged += (_, _) => Refresh();
        Work.SelectionChanged += (_, _) => Refresh();
        Offline.IsCheckedChanged += (_, _) => { trial.Offline = Offline.IsChecked == true; Refresh(); };
        LinkPaper.Click += (_, _) => Link(Prints.Editions[0]);
        LinkCanvas.Click += (_, _) => Link(Prints.Editions[1]);
        Unlink.Click += (_, _) => { trial.Unlink(Current); Refresh(); };
        Issue.Click += (_, _) => { trial.IssueRevision(); Refresh(); };
        desk.Submitted += PublishSample;
        AsArtist.Click += (_, _) => ArtistMode(true);
        Back.Click += (_, _) =>
        {
            if (ArtistScroll.IsVisible) ArtistMode(false);
            else Close();
        };
        Withdraw.Click += (_, _) => ClearSample(false);
        Erase.Click += (_, _) => ClearSample(true);
        Refresh();
    }

    private void ArtistMode(bool active)
    {
        if (active && trial.Offline) return;
        GalleryScroll.IsVisible = Gallery.IsVisible = Connection.IsVisible = !active;
        ArtistScroll.IsVisible = Erase.IsVisible = active;
        Withdraw.IsVisible = active && snapshot != null;
        ModeTitle.Text = active ? "Artist workspace" : "Artwork hub";
        Back.Content = active ? "View galleries" : "Back to inventory";
        DeskHost.Content = active ? desk : null;
        desk.HasSnapshot = snapshot != null;
        desk.Update();
        ArtistScroll.Offset = GalleryScroll.Offset = default;
    }

    private void PublishSample(ArtistEntry entry)
    {
        if (!ArtistScroll.IsVisible || trial.Offline) return;
        snapshot = entry;
        Work.ItemsSource = Titles
            .Append(entry.Title + "   ·   Artist trial").ToArray();
        Work.SelectedIndex = works.Length;
        ArtistMode(false);
        Refresh();
    }

    private void ClearSample(bool reset)
    {
        snapshot = null;
        Discovered.Display(null, false);
        Work.ItemsSource = Titles.ToArray();
        Work.SelectedIndex = 0;
        if (reset)
        {
            desk.Submitted -= PublishSample;
            desk = new ArtistDesk();
            desk.Submitted += PublishSample;
        }
        ArtistMode(true);
        Refresh();
    }

    private void Link(CatalogEdition edition)
    {
        bool linked = trial.Link(Current, edition.Id);
        Refresh();
        if (!linked && !trial.Offline)
            Hint.Text = "Material mismatch. Both editions have a 7/60. Check the material on the physical print.";
    }

    private static string Summary(CatalogEdition edition) =>
        $"{edition.Id}   ·   {edition.Material}   ·   {edition.Sheet} in\n{edition.Run} numbered   /   {edition.Proofs} artist’s proofs";

    private void Refresh()
    {
        if (Work.SelectedIndex < 0) return;
        AsArtist.IsEnabled = !trial.Offline;
        NewRecord.IsVisible = Work.SelectedIndex == works.Length && snapshot != null;
        Existing.IsVisible = !NewRecord.IsVisible;
        if (NewRecord.IsVisible)
        {
            Exercise.IsVisible = false;
            Discovered.Display(snapshot, trial.Offline);
            Audience.Text = Current.Copy.Key.Gallery.ToUpperInvariant();
            Snapshot.Text = trial.Offline ? "Offline   ·   Saved trial" : "Artist trial   ·   Shared locally";
            return;
        }
        if (Work.SelectedIndex >= works.Length) return;
        var work = works[Work.SelectedIndex];
        var gallery = Current;
        var copy = gallery.Copy;
        bool practice = work == Prints;
        bool proof = work == Both && gallery == trial.North;
        bool replacement = practice && gallery.Replacement;
        Snapshot.Text = work == null ? "Local only   ·   Saved Dec 26, 2026" :
            (trial.Offline ? "Offline   ·   Saved details only   ·   " : "Catalog snapshot   ·   ") +
            (practice && trial.Issued ? "Dec 27, 2026" : "Dec 26, 2026");
        Source.Text = work == null ? "LOCAL RECORD" : $"ARTIST RECORD   /   {work.Id}   ·   TITLE CONFIRMED";
        TitleText.Text = work?.Title ?? "Salt Marsh";
        Artist.Text = work == null ? "Artist unknown" : $"{work.Artist}   ·   {work.Year}";
        Art.Child = new Landscape(new[] { 1, 0, 2, 3 }[Work.SelectedIndex], replacement ? 3 : null);
        Rights.Text = work == null ? "Private study" : replacement ? "Study B · Internal only" : "Study A · Listing allowed";
        Description.Text = practice ? "Two print editions share this image. Compare material and sheet size." :
            work == null ? "Gallery sketch · No shared record" :
            work.Original + (work.Editions.Count == 0 ? "\nOriginal only" : "\n" + Summary(work.Editions[0]));
        PrivateLabel.Text = $"PRIVATE   /   {copy.Key.Gallery.ToUpperInvariant()}";
        Inscription.Text = practice ? $"{copy.Key.Label}   ·   Inscribed {copy.Inscription}" :
            work == null ? "Local inventory" : proof ? "PS-07   ·   Inscribed AP 7/10" : "No copies recorded";
        Observation.Text = practice ? $"{copy.Material}   ·   Measured {copy.Measured} in" :
            work == null ? (gallery == trial.North ? "NM-04   ·   Drawer 2" : "SM-12   ·   Shelf 6") :
            proof ? "E-23   ·   Artist’s proof   ·   Flat file 3" : "Viewing a shared work leaves your inventory unchanged.";
        Local.IsVisible = Sale.IsVisible = Listing.IsVisible = Exercise.IsVisible = practice;
        Rows.Children.Clear();
        if (!practice)
        {
            Events.Text = Local.Text = Sale.Text = Listing.Text = Step.Text = Hint.Text = "";
            return;
        }
        Local.Text = $"{copy.Location}   ·   {copy.Price:0} USD   ·   {copy.Commitment}";
        Sale.Text = $"Previous sale   /   {copy.PreviousSale}";
        Listing.Text = "Listing preview   ·   " + (trial.ListingImage(gallery) ?? "Image withheld");
        var edition = gallery.Linked;
        Candidates.IsVisible = edition == null;
        Paper.Text = Summary(Prints.Editions[0]);
        Canvas.Text = Summary(Prints.Editions[1]);
        Candidates.IsEnabled = Unlink.IsEnabled = Issue.IsEnabled = !trial.Offline;
        Unlink.IsVisible = edition != null;
        Issue.IsVisible = edition != null && !trial.Issued;
        Changes.IsVisible = edition != null && trial.Issued;
        Step.Text = edition == null ? "Which edition matches your print?" :
            $"{edition.Id}   ·   {edition.Material}   /   Saved sheet {gallery.SavedSheet} in";
        Log.IsVisible = gallery.History.Count > 0;
        Events.Text = string.Join("\n", gallery.History.Reverse().Select(e => $"{e.EditionId}   ·   {e.Action}"));
        Hint.Text = trial.Offline ? "Saved information only. Reconnect to review or link an edition." :
            edition == null ? "Use the material to link the copy. The original sheet dimensions may need correction." :
            !trial.Issued ? "Simulate a correction from Mira Vale for both editions. Each gallery reviews it independently." :
            "The revised run conflicts with the inscription. Keep 7/60 and verify the run before describing this copy.";
        if (edition == null || !trial.Issued) return;

        AddRow(CatalogField.Sheet, "Sheet size", $"{edition.Sheet} → {edition.RevisedSheet} in", "Margin included");
        AddRow(CatalogField.ReferenceImage, "Image", "Study A → B", "Color correction · Internal only");
        AddRow(CatalogField.Run, "Run size", $"{edition.Run} → 50", "Recount · Conflicts with 7/60");
    }

    private void AddRow(CatalogField field, string label, string change, string reason)
    {
        var gallery = Current;
        var editionId = gallery.Linked!.Id;
        var row = new Grid { ColumnDefinitions = new("115,*,90,Auto"), ColumnSpacing = 8 };
        var decision = gallery.Decision(field);
        string status = decision switch
        {
            ReviewChoice.Accept => "Accepted", ReviewChoice.Defer => "Deferred",
            ReviewChoice.Dispute => "Disputed", _ => "Pending"
        };
        row.Children.Add(new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var detail = new TextBlock { Text = change + "\n" + reason, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(detail, 1);
        row.Children.Add(detail);
        var state = new TextBlock { Text = status, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(state, 2);
        row.Children.Add(state);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        Grid.SetColumn(actions, 3);
        row.Children.Add(actions);
        foreach (var option in new[] { ReviewChoice.Accept, ReviewChoice.Defer, ReviewChoice.Dispute })
        {
            var button = new Button { Content = option.ToString(), IsEnabled = !trial.Offline && decision != option &&
                !(field == CatalogField.Run && option == ReviewChoice.Accept) };
            Avalonia.Automation.AutomationProperties.SetName(button, $"{option} {label}");
            button.Click += (_, _) =>
            {
                if (Current == gallery && trial.Review(gallery, editionId, field, option)) Refresh();
            };
            actions.Children.Add(button);
        }
        Rows.Children.Add(row);
    }
}
