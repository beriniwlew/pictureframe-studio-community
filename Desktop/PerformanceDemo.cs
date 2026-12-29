namespace PictureFrame;

public static class PerformanceDemo
{
    public static readonly DateOnly End = new(2026, 6, 28);

    public static IEnumerable<Traffic> Generate(IEnumerable<Artwork> works)
    {
        foreach (var work in works)
        for (int day = 1; day <= 28; day++)
        {
            int key = day + work.Palette * 3;
            Traffic Row(string source, string? tag, int visits, bool sold)
            {
                int orders = sold && work.Palette != 2 ? 1 : 0;
                return new(End.AddDays(day - 28), work.Artist, work.Title, source, tag, visits,
                    visits * (source == "Social" ? 4 : 3) / 5, orders, orders * (95 + work.Palette * 20));
            }

            yield return Row("Search", null, 6 + key % 6, key % 11 == 0);
            yield return Row("Direct / unknown", null, 3 + key % 4, key % 16 == 0);
            yield return Row("Social", null, 4 + key % 7, key % 13 == 0);
            string Link(Placement placement) => Campaign.Link(work.Artist, work.Title, "Summer preview", placement);
            if (day % 7 == 2)
                yield return Row("Email", "Newsletter", 10 + key % 8, key % 2 == 0) with
                {
                    TaggedUrl = day == 23 ? Link(Placement.Newsletter) : null
                };
            if (day >= 24 && work.Palette != 2)
            {
                var total = Row("Social", "Summer preview", 120 / (day - 23) + key % 6, day == 24 || key % 7 == 0);
                var gallery = Row("Social", "Summer preview", total.Sessions / 3, day != 24 && total.Orders == 1);
                yield return gallery with { TaggedUrl = Link(Placement.GalleryPost) };
                yield return total with
                {
                    Sessions = total.Sessions - gallery.Sessions, Mobile = total.Mobile - gallery.Mobile,
                    Orders = total.Orders - gallery.Orders, Sales = total.Sales - gallery.Sales,
                    TaggedUrl = Link(Placement.ArtistPost)
                };
            }
        }
    }
}
