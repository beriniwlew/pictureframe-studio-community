using System.Globalization;

namespace PictureFrame;

public enum Glazing { Regular, UV, MuseumAcrylic }

public sealed record CounterEstimate(decimal Frame, decimal Glass, decimal Mats, decimal Labor,
    decimal BrassCorners, decimal ExtraCuts, decimal Mounting)
{
    public decimal Total => Frame + Glass + Mats + Labor + BrassCorners + ExtraCuts + Mounting;

    public bool Valid => new[] { Frame, Glass, Mats, Labor, BrassCorners, ExtraCuts, Mounting }.All(OrderCheck.ValidMoney);

    // Fictional retail assumptions for a usability exercise only.
    public static CounterEstimate? Practice(MaterialCost materials, Glazing glazing, bool museumMount,
        decimal hours, bool groove, bool corners, int extraOpenings, int objects, PricingRules? rules = null)
    {
        rules ??= PricingRules.Sample;
        if (!rules.Valid || materials.Total is not decimal cost || hours is < 0 or > 12 ||
            extraOpenings is < 0 or > 20 || objects is < 0 or > 20 ||
            ((groove || extraOpenings > 0) && materials.Mats.Length == 0)) return null;
        decimal perFoot = glazing switch
        {
            Glazing.Regular => rules.RegularGlass, Glazing.UV => rules.UVGlass, Glazing.MuseumAcrylic => rules.Acrylic,
            _ => throw new ArgumentOutOfRangeException(nameof(glazing))
        };
        var glazingPrice = OrderCheck.Line(materials.Width * materials.Height / 144m, perFoot)!.Value;
        static decimal Retail(decimal n, decimal markup) => OrderCheck.Line(n, 1 + markup / 100)!.Value;
        var frame = materials.RailCost!.Value;
        var estimate = new CounterEstimate(Retail(frame, rules.FrameMarkup) + rules.Hardware,
            glazingPrice, Retail(cost - frame, rules.MatMarkup),
            OrderCheck.Line(hours, rules.Hourly)!.Value, corners ? rules.Corners : 0,
            (groove ? rules.Groove : 0) + extraOpenings * rules.Opening,
            (museumMount ? rules.MuseumMount : rules.StandardMount) + objects * rules.ObjectMount);
        return estimate.Valid ? estimate : null;
    }

    public static decimal? Inches(string? input)
    {
        var text = input?.Trim().TrimEnd('"', '″').Trim();
        if (string.IsNullOrEmpty(text)) return null;
        var culture = CultureInfo.InvariantCulture;
        const string fractions = "⅛¼⅜½⅝¾⅞";
        int eighths = fractions.IndexOf(text[^1]) + 1;
        if (eighths > 0) text = text[..^1].TrimEnd() + $" {eighths}/8";
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        decimal value;
        if (parts.Length == 1 && !text.Contains('/'))
        {
            if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, culture, out value) ||
                value != decimal.Round(value, 4)) return null;
        }
        else
        {
            int whole = 0;
            if (parts.Length > 2 || parts.Length == 2 && !int.TryParse(parts[0], NumberStyles.None, culture, out whole))
                return null;
            var fraction = parts[^1].Split('/');
            if (fraction.Length != 2 || !int.TryParse(fraction[0], NumberStyles.None, culture, out var n) ||
                !int.TryParse(fraction[1], NumberStyles.None, culture, out var d) ||
                d is not (2 or 4 or 8 or 16) || n <= 0 || n >= d) return null;
            value = whole + (decimal)n / d;
        }
        return value is >= 1 and <= 60 ? value : null;
    }
}
