using System.Globalization;
using Microsoft.VisualBasic.FileIO;

namespace PictureFrame;

public sealed record PriceFileLine(int Number, string Code, string Detail, string Basis,
    SupplierPrice? Price, string? Problem)
{
    public bool Changed => Price != null && Price.Next != Price.Previous;
    public string Delta => Price switch
    {
        null => "—",
        { Previous: 0 } => Changed ? "From zero" : "Same",
        _ => Changed ? ((Price.Next - Price.Previous) / Price.Previous)
            .ToString("+0.##%;-0.##%;0%", CultureInfo.InvariantCulture) : "Same"
    };
}

public sealed record PriceFile(string Supplier, DateOnly Effective, IReadOnlyList<PriceFileLine> Lines)
{
    public const string Columns = "Supplier,Effective,Code,Kind,WidthIn,HeightIn,Unit,Currency,UnitCost,LengthCost,ChopCost,BoxCost,Retail";
    public int Issues => Lines.Count(l => l.Problem != null);
    public int Updates => Lines.Count(l => l.Changed);
    public bool CanApply => Issues == 0 && Updates > 0;

    // One supplier and one effective date. Bind by header, never by column position.
    public static PriceFile Read(SupplierCatalog catalog, string input)
    {
        if (input.Length > 65536 || input.Contains('\0')) throw new InvalidDataException("Use a small UTF-8 CSV file.");
        using var parser = new TextFieldParser(new StringReader(input.TrimStart('\uFEFF')));
        parser.SetDelimiters(",");
        string[] Next()
        {
            try { return parser.ReadFields() ?? throw new InvalidDataException("Missing CSV header or record."); }
            catch (MalformedLineException) { throw new InvalidDataException($"Check CSV quoting at line {parser.ErrorLineNumber}."); }
        }
        var header = Next();
        var expected = Columns.Split(',');
        if (header.Length != expected.Length || expected.Except(header, StringComparer.OrdinalIgnoreCase).Any())
            throw new InvalidDataException("The headings differ from the Studio template. Check for missing, extra or repeated names.");
        var positions = header.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i, StringComparer.OrdinalIgnoreCase);
        var lines = new List<PriceFileLine>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? supplier = null;
        DateOnly day = default;
        while (!parser.EndOfData)
        {
            if (lines.Count >= 100) throw new InvalidDataException("Review at most 100 products per file.");
            int number = (int)parser.LineNumber;
            var fields = Next();
            if (fields.Length != header.Length || fields.Any(s => s.Any(char.IsControl) || s.Length > 80))
                throw new InvalidDataException($"Line {number} has extra, missing or invalid fields.");
            string Cell(string name) => fields[positions[name]];
            var code = Cell("Code");
            if (!DateOnly.TryParseExact(Cell("Effective"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date)) throw new InvalidDataException($"Use YYYY-MM-DD on line {number}.");
            supplier ??= Cell("Supplier");
            if (lines.Count == 0) day = date;
            if (supplier.Length == 0 || Cell("Supplier") != supplier || day != date)
                throw new InvalidDataException("Each file needs one supplier and one effective date.");
            var item = catalog.Items.Find(i => i.Supplier == supplier && i.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
            var detail = item == null ? "Unmatched" : $"{item.Name} · {item.Size}";
            var basis = item?.Kind == StockKind.Moulding ? "LengthCost" : "UnitCost";
            try
            {
                if (!seen.Add(code)) throw new InvalidDataException("Repeated product code.");
                if (item == null) throw new InvalidDataException("Check supplier and code. Add new products separately.");
                if (!item.Kind.ToString().Equals(Cell("Kind"), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Expected {item.Kind}. Check the material type.");
                bool Fits(string name, decimal size) => size == 0 ? Cell(name) == "" :
                    decimal.TryParse(Cell(name), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n == size;
                if (!Fits("WidthIn", item.Face > 0 ? item.Face : item.Width) || !Fits("HeightIn", item.Height))
                    throw new InvalidDataException($"Check dimensions against {item.Size}.");
                if (Cell("Currency") != "USD" || Cell("Unit") != item.Unit)
                    throw new InvalidDataException($"Expected USD per {item.Unit}. No conversion applied.");
                if (Cell(basis).Length == 0) throw new InvalidDataException($"Missing {basis}. No fallback to another price.");
                if (Cell(basis).Contains(',')) throw new InvalidDataException("Use a decimal point without thousands separators.");
                var price = catalog.Preview(supplier, day, $"{item.Code},{item.Unit},USD,{Cell(basis)}").Single();
                lines.Add(new(number, code, detail, basis, price, null));
            }
            catch (InvalidDataException e)
            {
                lines.Add(new(number, code, detail, basis, null, e.Message.Replace("Line 1 · ", "")));
            }
        }
        if (supplier == null) throw new InvalidDataException("The file has no products.");
        return new(supplier, day, lines);
    }
}
