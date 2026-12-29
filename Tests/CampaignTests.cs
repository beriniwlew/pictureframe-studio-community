using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;

using PictureFrame;
using Xunit;

public class CampaignTests
{
    [Fact]
    public void AddressesSeparatePlacementsAndEscapePathCharacters()
    {
        string Link(Placement p) => Campaign.Link("A & B", "Rain/Sun?", "  Summer   Preview ", p);
        var links = Enum.GetValues<Placement>().Select(Link).ToArray();
        Assert.Equal(3, links.Distinct().Count());
        Assert.All(links, l =>
        {
            Assert.StartsWith("https://gallery.example/prints/A%20%26%20B/Rain%2FSun%3F?", l);
            Assert.Contains("&utm_campaign=summer-preview&", l);
        });
        Assert.Contains("utm_source=facebook&utm_medium=social", links[0]);
        Assert.Contains("utm_medium=email", links[2]);
        Assert.Null(Campaign.Code(" "));
        Assert.Null(Campaign.Code("draft&other=1"));
        Assert.Null(Campaign.Code(new string('a', 41)));
    }

    [Fact]
    public void OnlyExactLinksWithinReportCount()
    {
        var day = new DateOnly(2026, 6, 28);
        var link = Campaign.Link("A", "B", "Test", Placement.ArtistPost);
        var row = new Traffic(day, "A", "B", "Social", "Test", 40, 30, 0, 0, link);
        var report = new ArtistReport([row, row with { TaggedUrl = null }, row with { Day = day.AddDays(-7) },
            row with { TaggedUrl = link + "-other" }], "A", day, 7);
        Assert.Equal(new PerformanceTotals(40, 30, 0, 0), Campaign.Results(report, link));
        Assert.Null(Campaign.Results(report, Campaign.Link("A", "B", "Test", Placement.GalleryPost)));
    }

    [Fact]
    public async Task SocialSplitPreservesDashboardTotals()
    {
        var rows = PerformanceDemo.Generate(await new Demo().LoadAsync());
        var report = new ArtistReport(rows, "Ada Mercer", PerformanceDemo.End, 7);
        Assert.Equal(new PerformanceTotals(878, 641, 9, 1155), report.Total);
        var social = report.Current.Where(r => r.Source == "Social" && r.TaggedUrl != null).ToArray();
        Assert.Equal(4, social.DistinctBy(r => r.TaggedUrl).Count());
        var tagged = PerformanceTotals.Sum(social);
        Assert.Equal(571, tagged.Sessions);
        Assert.Equal(4, tagged.Orders);
        Assert.Equal(500, tagged.Sales);
    }

    [AvaloniaFact]
    public void ChangingDraftOrWorkClearsOldResults()
    {
        var window = new CampaignWindow();
        window.Show();
        try
        {
            T Find<T>(string name) where T : Control => window.FindControl<T>(name)!;
            string[] Links()
            {
                var cards = Find<StackPanel>("Links").Children;
                Assert.Equal(3, cards.Count);
                return cards.Cast<Border>().Select(card => ((StackPanel)card.Child!).Children.OfType<TextBox>().Single().Text!).ToArray();
            }
            using var frame = window.CaptureRenderedFrame();
            if (Environment.GetEnvironmentVariable("PFS_CAMPAIGN") is string path) frame!.Save(path);
            Assert.Equal(3, Links().Length);
            Assert.Contains("Sample results", Find<TextBlock>("Summary").Text);
            Find<ComboBox>("Prints").SelectedIndex = 1;
            Assert.All(Links(), l => Assert.Contains("Before%20the%20Tide", l));
            Find<TextBox>("TitleInput").Text = "Fall show";
            Assert.Contains("No matching data", Find<TextBlock>("Summary").Text);
            Assert.All(Links(), l => Assert.Contains("fall-show", l));
            Find<ComboBox>("Artists").SelectedItem = "Mira Bell";
            Assert.Single(Find<ComboBox>("Prints").Items);
            Assert.All(Links(), l => Assert.Contains("Mira%20Bell", l));
            Find<TextBox>("TitleInput").Text = "";
            Assert.Empty(Find<StackPanel>("Links").Children);
        }
        finally { window.Close(); }
    }
}
