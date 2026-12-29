namespace PictureFrame;

internal static class PracticeRates
{
    // Keys identify demo products. Colors are for rendering only.
    public static MaterialRates Sample() => new(DateTimeOffset.MinValue, 0, false,
        new()
        {
            ["Walnut"] = new("W-100", 4m), ["Black ash"] = new("B-200", 3.25m),
            ["Natural oak"] = new("O-300", 3.75m), ["White maple"] = new("M-400", 4.25m)
        },
        new()
        {
            ["Ivory"] = new("I-01", 16m, 32, 40), ["Linen"] = new("L-02", 24m, 32, 40),
            ["Navy"] = new("N-03", 20m, 32, 40), ["Sage"] = new("S-04", 18m, 32, 40),
            ["Brass"] = new("B-05", 22m, 32, 40), ["Graphite"] = new("G-06", 21m, 32, 40),
            ["Sand"] = new("S-07", 19m, 32, 40), ["Pearl"] = new("P-08", 17m, 32, 40)
        });

    public static bool Supports(MaterialRates rates)
    {
        var expected = Sample();
        return rates.Valid && expected.Boards.Keys.ToHashSet().SetEquals(rates.Boards.Keys)
            && expected.Mouldings.Keys.ToHashSet().SetEquals(rates.Mouldings.Keys);
    }
}
