namespace PictureFrame;

// Catalog identity is independent of the display color and the unit of purchase.
public enum StockKind { Moulding, Standard, Suede, Glazing, Backing, Hardware }

public sealed record StockItem(StockKind Kind, string Supplier, string Code, string Name, decimal Initial,
    int Width = 0, int Height = 0, decimal Face = 0)
{
    public string Unit => Kind switch
    {
        StockKind.Moulding => "ft",
        StockKind.Hardware => "kit",
        _ => "sheet"
    };
    public string Size => Width > 0 ? $"{Width} × {Height} in" : Face > 0 ? $"{Face:0.##} in face" : "One per frame";
    public string Key => Supplier + "/" + Code;
}

public sealed record CostChange(long Number, string Key, DateOnly Effective, decimal Cost);
public sealed record StockRow(StockItem Item, decimal Cost, string Since);
public sealed record Comparison(decimal Feet, decimal BlankWidth, decimal BlankHeight, decimal Rail,
    decimal Glass, decimal Backing, decimal Hardware, decimal Standard, decimal Suede, decimal Share)
{
    public decimal Common => Rail + Glass + Backing + Hardware;
    public decimal StandardTotal => Common + Standard;
    public decimal SuedeTotal => Common + Suede;
}

public static class MaterialBook
{
    public static bool ValidCost(decimal cost) => cost >= 0 && cost <= 9999.99m && decimal.Round(cost, 2) == cost;

    public static StockRow AsOf(StockItem item, IEnumerable<CostChange> changes, DateOnly day)
    {
        var latest = changes.Where(c => c.Key == item.Key && c.Effective <= day)
            .OrderByDescending(c => c.Effective).ThenByDescending(c => c.Number).FirstOrDefault();
        return latest == null ? new(item, item.Initial, "Starting cost") :
            new(item, latest.Cost, $"{latest.Effective:MMM d, yyyy}  ·  #{latest.Number}");
    }

    // Compare one standard sheet with one specialty sheet, holding the rest of the job fixed.
    public static Comparison Compare(IEnumerable<StockRow> rows, decimal width, decimal height, decimal waste, bool whole)
    {
        var stock = rows.ToDictionary(r => r.Item.Kind);
        var rail = stock[StockKind.Moulding];
        var layout = new FrameLayout(width, height, rail.Item.Face, 3, 1);
        var boards = stock.Values.Where(r => r.Item.Width > 0).ToDictionary(r => r.Item.Key,
            r => new MaterialRate(r.Item.Code, r.Cost, r.Item.Width, r.Item.Height));
        var rates = new MaterialRates(DateTimeOffset.MinValue, waste, whole,
            new() { [rail.Item.Key] = new(rail.Item.Code, rail.Cost) }, boards);
        MaterialCost Layer(StockKind kind) => rates.Calculate(layout, rail.Item.Key, [stock[kind].Item.Key]);
        decimal Cost(StockKind kind) => Layer(kind).Mats.Single().Amount ??
            throw new InvalidDataException($"The blank does not fit {stock[kind].Item.Code}. Check sheet size.");
        var standard = Layer(StockKind.Standard);
        return new(standard.Feet, standard.Width, standard.Height, standard.RailCost!.Value,
            Cost(StockKind.Glazing), Cost(StockKind.Backing), stock[StockKind.Hardware].Cost,
            Cost(StockKind.Standard), Cost(StockKind.Suede), standard.Mats[0].Share);
    }
}
