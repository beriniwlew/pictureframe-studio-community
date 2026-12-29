using System.Globalization;

namespace PictureFrame;

public sealed record Availability(string Key, DateOnly Day, bool Active);
public sealed record SupplierPrice(StockItem Item, decimal Previous, decimal Next)
{
    public bool Review => Next == 0 || Math.Abs(Next - Previous) > Previous / 2;
}

public sealed record SupplierCatalog(List<StockItem> Items, List<CostChange> Changes, List<Availability> Events)
{
    public int Version => Changes.Count + Events.Count;
    public bool Active(StockItem item, DateOnly date) =>
        Events.Where(e => e.Key == item.Key && e.Day <= date).OrderByDescending(e => e.Day)
            .FirstOrDefault()?.Active ?? (date >= Introduced(item));

    public DateOnly Introduced(StockItem item)
    {
        var first = Events.Where(e => e.Key == item.Key).OrderBy(e => e.Day).FirstOrDefault();
        return first is { Active: true } ? first.Day : DateOnly.MinValue;
    }

    public StockItem ValidateNew(StockItem item)
    {
        static bool Safe(string s, int max) => s.Length > 0 && s.Length <= max && s == s.Trim() &&
            !s.Any(char.IsControl) && s.IndexOfAny(['/', ',']) < 0;
        if (!Safe(item.Supplier, 32) || !Safe(item.Code, 24) || !Safe(item.Name, 36) ||
            !MaterialBook.ValidCost(item.Initial) || !Enum.IsDefined(item.Kind))
            throw new InvalidDataException("Check supplier, code, name and starting cost. Avoid commas and slashes.");
        if (Items.Any(i => i.Key.Equals(item.Key, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Supplier and code already exist. Use the price list for cost changes.");
        if (item.Kind == StockKind.Moulding ? item.Face is < 1 or >= 3 || item.Width != 0 || item.Height != 0 :
            item.Kind == StockKind.Hardware ? item.Face != 0 || item.Width != 0 || item.Height != 0 :
            item.Width is < 1 or > 200 || item.Height is < 1 or > 200 || item.Face != 0)
            throw new InvalidDataException("Check sheet size (1–200 whole inches) or face width (1 to under 3 inches in this trial).");
        var supplier = Items.FirstOrDefault(i => i.Supplier.Equals(item.Supplier, StringComparison.OrdinalIgnoreCase))?.Supplier;
        return item with { Supplier = supplier ?? item.Supplier };
    }

    public List<SupplierPrice> Preview(string supplier, DateOnly date, string text)
    {
        if (text.Length > 20000) throw new InvalidDataException("List too long. Use fewer than 20,001 characters.");
        var prices = new List<SupplierPrice>();
        var seen = new HashSet<string>();
        var n = 0;
        foreach (var line in text.Split('\n'))
        {
            n++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            InvalidDataException Error(string message) => new($"Line {n} · {message}");
            var fields = line.Split(line.Contains('\t') ? '\t' : ',', StringSplitOptions.TrimEntries);
            if (fields.Length != 4 || fields[2] != "USD" || !decimal.TryParse(fields[3],
                NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cost) || !MaterialBook.ValidCost(cost))
                throw Error("Use code, unit, USD, cost as in I-01,sheet,USD,18.00");
            var item = Items.SingleOrDefault(i => i.Supplier == supplier && i.Code.Equals(fields[0], StringComparison.OrdinalIgnoreCase))
                ?? throw Error("Unknown code for this supplier. Add new items separately.");
            if (!seen.Add(item.Key)) throw Error("Duplicate product code.");
            if (!Active(item, date)) throw Error("This product is unavailable on that date.");
            if (fields[1] != item.Unit) throw Error($"Expected {item.Unit} for {item.Code}.");
            if (Changes.Any(c => c.Key == item.Key && c.Effective >= date))
                throw Error("A cost already exists on or after that date. Review the history before correcting an item.");
            prices.Add(new(item, MaterialBook.AsOf(item, Changes, date).Cost, cost));
        }
        if (prices.Count == 0) throw new InvalidDataException("Enter at least one price.");
        return prices;
    }
}
