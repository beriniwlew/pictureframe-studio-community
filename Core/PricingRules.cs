namespace PictureFrame;

// Markups are percentages above purchase cost. All remaining prices are retail USD.
public sealed record PricingRules(decimal FrameMarkup, decimal MatMarkup, decimal Hardware,
    decimal RegularGlass, decimal UVGlass, decimal Acrylic, decimal Hourly, decimal DefaultHours,
    decimal Corners, decimal Groove, decimal Opening, decimal StandardMount, decimal MuseumMount, decimal ObjectMount)
{
    public static PricingRules Sample { get; } = new(150, 150, 12, 8, 15, 32, 60, 2, 45, 18, 10, 15, 40, 12);

    public bool Valid => DefaultHours is >= 0 and <= 12 && DefaultHours % .5m == 0 &&
        FrameMarkup <= 1000 && MatMarkup <= 1000 &&
        new[] { FrameMarkup, MatMarkup, Hardware, RegularGlass, UVGlass, Acrylic, Hourly, Corners, Groove,
            Opening, StandardMount, MuseumMount, ObjectMount }
            .All(n => n is >= 0 and <= 9999.99m && decimal.Round(n, 2) == n);
}
