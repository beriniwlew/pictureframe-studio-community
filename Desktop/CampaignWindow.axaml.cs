using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using static System.FormattableString;

namespace PictureFrame;

public partial class CampaignWindow : Window
{
    private Artwork[] choices = [];
    private ArtistReport? report;

    public CampaignWindow() : this(null, 7) { }

    public CampaignWindow(string? artist, int days)
    {
        InitializeComponent();
        Opened += async (_, _) =>
        {
            var works = await new Demo().LoadAsync();
            var rows = PerformanceDemo.Generate(works).ToArray();
            var artists = works.Select(w => w.Artist).Distinct().ToArray();
            Artists.ItemsSource = artists;
            Artists.SelectionChanged += (_, _) =>
            {
                if (Artists.SelectedItem is not string selected) return;
                report = new ArtistReport(rows, selected, PerformanceDemo.End, days);
                Period.Text = Invariant($"{report.Start:MMM d} – {PerformanceDemo.End:MMM d, yyyy}   ·   All sources");
                choices = works.Where(w => w.Artist == selected).ToArray();
                Prints.ItemsSource = choices.Select(w => w.Title).ToArray();
                Prints.SelectedIndex = 0;
                Refresh();
            };
            Prints.SelectionChanged += (_, _) => Refresh();
            TitleInput.TextChanging += (_, _) => Refresh();
            Reset.Click += (_, _) => TitleInput.Text = "Summer preview";
            Artists.SelectedItem = artists.FirstOrDefault(a => a == artist) ?? artists[0];
        };
    }

    private void Refresh()
    {
        Links.Children.Clear();
        if (report == null || Prints.SelectedIndex < 0 || Prints.SelectedIndex >= choices.Length) return;
        var work = choices[Prints.SelectedIndex];
        Picture.Child = new Landscape(work.Palette);
        if (Campaign.Code(TitleInput.Text ?? "") is not string code)
        {
            Summary.Text = "Use 1–40 letters (A–Z), digits, spaces or internal hyphens.";
            return;
        }

        bool matched = false;
        foreach (var placement in Enum.GetValues<Placement>())
        {
            var label = placement switch
            {
                Placement.ArtistPost => "Artist Facebook post",
                Placement.GalleryPost => "Gallery Facebook post",
                _ => "Gallery newsletter"
            };
            var url = Campaign.Link(work.Artist, work.Title, code, placement);
            var stats = Campaign.Results(report, url);
            matched |= stats != null;
            var header = new Grid { ColumnDefinitions = new("*,Auto") };
            header.Children.Add(new TextBlock { Text = label, FontSize = 16, FontWeight = FontWeight.SemiBold });
            var result = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Foreground = Brush.Parse("#196E62"),
                Text = stats == null ? "No matching data" :
                    Invariant($"{stats.Sessions} sessions     ·     {stats.Orders} {(stats.Orders == 1 ? "order" : "orders")}     ·     ${stats.Sales:#,0.##}") };
            Grid.SetColumn(result, 1);
            header.Children.Add(result);
            var address = new TextBox { Text = url, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, FontSize = 13 };
            Avalonia.Automation.AutomationProperties.SetName(address, label + " sample link");
            Links.Children.Add(new Border { Classes = { "card" },
                Child = new StackPanel { Spacing = 8, Children = { header, address } } });
        }
        Summary.Text = matched ? "Sample results by link" : "Draft links   ·   No matching data";
    }
}
