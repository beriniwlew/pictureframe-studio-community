using Microsoft.Data.Sqlite;

namespace PictureFrame;

public sealed partial class PracticeBook(string directory)
{
    public static readonly IReadOnlyList<StockItem> Samples = Array.AsReadOnly<StockItem>([
        new(StockKind.Standard, "Alder Paper", "I-01", "Ivory · Standard", 16, 32, 40),
        new(StockKind.Suede, "Alder Paper", "IS-01", "Ivory · Suede", 38, 32, 40),
        new(StockKind.Moulding, "Fox Mill", "W-100", "Walnut", 4, Face: 2),
        new(StockKind.Glazing, "Fox Mill", "G-20", "UV glass", 65, 32, 40),
        new(StockKind.Backing, "Alder Paper", "B-14", "Backing board", 12, 32, 40),
        new(StockKind.Hardware, "Fox Mill", "K-11", "Hanging kit", 3.50m)
    ]);

    public static string LocalFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PictureFrameStudio", "PracticeMaterials");

    // Quote the two sample mat options together. A retired alternative must not block the other.
    public static GalleryFrame? PreviewFrame(SupplierCatalog catalog, DateOnly day, GalleryPrint print, bool suede)
    {
        var selected = Samples.Where(i => i.Kind != (suede ? StockKind.Standard : StockKind.Suede)).ToArray();
        if (selected.Any(i => !catalog.Active(i, day))) return null;
        var rows = Samples.Select(i => MaterialBook.AsOf(i, catalog.Changes, day));
        var c = MaterialBook.Compare(rows, 16, 12, 10, false);
        return new(print, suede, c.Rail, suede ? c.Suede : c.Standard, c.Glass, c.Backing, c.Hardware);
    }

    private SqliteConnection Open()
    {
        Directory.CreateDirectory(directory);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = Database(), Pooling = false, DefaultTimeout = 2
        }.ToString());
        try
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS changes(id INTEGER PRIMARY KEY, sku TEXT NOT NULL,
                    day INTEGER NOT NULL, cents INTEGER NOT NULL CHECK(cents BETWEEN 0 AND 999999));
                CREATE TABLE IF NOT EXISTS products(sku TEXT PRIMARY KEY, spec TEXT NOT NULL);
                CREATE TABLE IF NOT EXISTS availability(sku TEXT NOT NULL, day INTEGER NOT NULL,
                    active INTEGER NOT NULL, PRIMARY KEY(sku,day));
                CREATE TABLE IF NOT EXISTS comparisons(id INTEGER PRIMARY KEY, body TEXT NOT NULL);
                """;
            cmd.ExecuteNonQuery();
            return db;
        }
        catch { db.Dispose(); throw; }
    }

    public List<CostChange> Changes() => Read().Changes;

    public void Record(StockItem item, DateOnly date, decimal cost, long expected)
    {
        if (!MaterialBook.ValidCost(cost)) throw new ArgumentException("Check item and cost.");
        Write((catalog, cmd) =>
        {
            if (!catalog.Items.Contains(item) || !catalog.Active(item, date))
                throw new InvalidDataException("Item unavailable on that date.");
            if ((catalog.Changes.FirstOrDefault()?.Number ?? 0) != expected)
                throw new InvalidDataException("Costs have changed. Reopen the window.");
            InsertCost(cmd, item, date, cost);
        });
    }

    public void Save(string body, int expected) => Write((_, cmd) =>
    {
        cmd.CommandText = "INSERT INTO comparisons(body) VALUES ($body)";
        cmd.Parameters.AddWithValue("$body", body);
        cmd.ExecuteNonQuery();
    }, expected);

    public List<string> Saved()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id,body FROM comparisons ORDER BY id DESC";
        using var reader = cmd.ExecuteReader();
        var list = new List<string>();
        while (reader.Read()) list.Add($"Comparison #{reader.GetInt64(0)}\n{reader.GetString(1)}");
        return list;
    }
}
