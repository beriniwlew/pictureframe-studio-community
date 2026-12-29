using System.Text.RegularExpressions;

namespace PictureFrame;

public enum Placement { ArtistPost, GalleryPost, Newsletter }

public static class Campaign
{
    public static string? Code(string name)
    {
        var code = Regex.Replace(name.Trim().ToLowerInvariant(), @"[ -]+", "-");
        return code.Length is > 0 and <= 40 && Regex.IsMatch(code, @"^[a-z0-9]+(-[a-z0-9]+)*\z")
            ? code : null;
    }

    public static string Link(string artist, string title, string name, Placement placement)
    {
        var code = Code(name) ?? throw new ArgumentException("Invalid campaign name.", nameof(name));
        var (source, medium, content) = placement switch
        {
            Placement.ArtistPost => ("facebook", "social", "artist-post"),
            Placement.GalleryPost => ("facebook", "social", "gallery-post"),
            Placement.Newsletter => ("gallery", "email", "newsletter"),
            _ => throw new ArgumentOutOfRangeException(nameof(placement))
        };
        return $"https://gallery.example/prints/{Uri.EscapeDataString(artist)}/{Uri.EscapeDataString(title)}" +
            $"?utm_source={source}&utm_medium={medium}&utm_campaign={code}&utm_content={content}";
    }

    public static PerformanceTotals? Results(ArtistReport report, string link)
    {
        var rows = report.Current.Where(r => r.TaggedUrl == link).ToArray();
        return rows.Length == 0 ? null : PerformanceTotals.Sum(rows);
    }
}
