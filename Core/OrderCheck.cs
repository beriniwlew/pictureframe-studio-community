namespace PictureFrame;

// All borders are cumulative from the artwork opening. This comparison assumes
// concentric rectangles and equal margins on all sides, with no fitting relief.
public sealed record OrderCheck(decimal Width, decimal Height, decimal[] Borders,
    decimal GlassWidth, decimal GlassHeight, decimal OuterWidth, decimal OuterHeight,
    decimal RecordedFeet, decimal[] Charges, decimal Subtotal, decimal Tax, decimal Total)
{
    public decimal BlankWidth => Width + 2 * Borders[^1];
    public decimal BlankHeight => Height + 2 * Borders[^1];
    public bool GlassMatches => BlankWidth == GlassWidth && BlankHeight == GlassHeight;
    public decimal? InferredRail => OuterWidth > GlassWidth &&
        OuterWidth - GlassWidth == OuterHeight - GlassHeight ? (OuterWidth - GlassWidth) / 2 : null;
    public decimal Perimeter => 2 * (OuterWidth + OuterHeight);
    public decimal DifferenceInches => RecordedFeet * 12 - Perimeter;
    public decimal Itemized => Charges.Sum();
    public decimal WithTax => Itemized + Tax;

    public bool Valid => Borders.Length is >= 1 and <= 3 && Borders[0] >= .5m &&
        Borders.Zip(Borders.Skip(1)).All(pair => pair.First < pair.Second) &&
        Borders[^1] >= .5m + (Borders.Length - 1) * FrameLayout.Reveal && Borders[^1] < FrameLayout.Margin && Width is > 0 and <= 500 && Height is > 0 and <= 500 &&
        GlassWidth > Width && GlassHeight > Height && OuterWidth > GlassWidth && OuterHeight > GlassHeight &&
        OuterWidth <= 600 && OuterHeight <= 600 && RecordedFeet is > 0 and <= 500 &&
        Charges.Length > 0 && Charges.Append(Subtotal).Append(Tax).Append(Total).All(ValidMoney);

    public static bool ValidMoney(decimal value) =>
        value is >= 0 and <= 999999.99m && decimal.Round(value, 2) == value;

    public FrameLayout Layout(decimal rail) => new(Width, Height, rail, Borders[^1], Borders.Length);

    public LineComparison CompareLines(IReadOnlyList<decimal?> trial)
    {
        if (trial.Count != Charges.Length) throw new ArgumentException("A trial slot is required for every charge.");
        var deltas = trial.Select((amount, i) => amount - Charges[i]).ToArray();
        var changed = Enumerable.Range(0, deltas.Length)
            .Where(i => deltas[i] is < 0 or > 0)
            .OrderByDescending(i => Math.Abs(deltas[i]!.Value)).ToArray();
        return new(deltas, trial.Sum() ?? 0, changed.Length, changed.FirstOrDefault(-1));
    }

    // Trial rates never fall back to recorded charges.
    public static decimal? Line(decimal? quantity, decimal? rate) =>
        quantity.HasValue && rate.HasValue
            ? decimal.Round(quantity.Value * rate.Value, 2, MidpointRounding.AwayFromZero) : null;
}

public sealed record LineComparison(decimal?[] Deltas, decimal Partial, int Changed, int Largest)
{
    public int Known => Deltas.Count(d => d.HasValue);
    public int Missing => Deltas.Length - Known;
}
