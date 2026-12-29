using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

public sealed partial class PracticeBook
{
    private string Database() => PracticeDatabase.Upgrade(directory, "materials-v1.db", "materials-v2.db");

    public SupplierCatalog Read()
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        return Read(cmd);
    }

    private static SupplierCatalog Read(SqliteCommand cmd)
    {
        var catalog = new SupplierCatalog([.. Samples], [], []);
        cmd.CommandText = "SELECT sku,spec FROM products ORDER BY rowid";
        using (var r = cmd.ExecuteReader())
        while (r.Read())
        {
            var item = JsonSerializer.Deserialize<StockItem>(r.GetString(1));
            if (item == null || item.Key != r.GetString(0)) throw new InvalidDataException("Invalid product.");
            catalog.Items.Add(catalog.ValidateNew(item));
        }
        cmd.CommandText = "SELECT sku,day,active FROM availability ORDER BY day DESC";
        using (var r = cmd.ExecuteReader())
        while (r.Read()) catalog.Events.Add(new(r.GetString(0), DateOnly.FromDayNumber(r.GetInt32(1)), r.GetBoolean(2)));
        cmd.CommandText = "SELECT id,sku,day,cents FROM changes ORDER BY id DESC";
        using (var r = cmd.ExecuteReader())
        while (r.Read())
        {
            var key = r.GetString(1);
            if (!catalog.Items.Any(i => i.Key == key)) throw new InvalidDataException("Unknown product.");
            catalog.Changes.Add(new(r.GetInt64(0), key, DateOnly.FromDayNumber(r.GetInt32(2)), r.GetInt64(3) / 100m));
        }
        return catalog;
    }

    private void Write(Action<SupplierCatalog, SqliteCommand> action, int? expected = null)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var catalog = Read(cmd);
        if (expected != null && catalog.Version != expected)
            throw new InvalidDataException("Catalog changed. Close and reopen the supplier screen.");
        action(catalog, cmd);
        tx.Commit();
    }

    private static void InsertCost(SqliteCommand cmd, StockItem item, DateOnly date, decimal cost)
    {
        cmd.Parameters.Clear();
        cmd.CommandText = "INSERT INTO changes(sku,day,cents) VALUES ($sku,$day,$cents)";
        cmd.Parameters.AddWithValue("$sku", item.Key);
        cmd.Parameters.AddWithValue("$day", date.DayNumber);
        cmd.Parameters.AddWithValue("$cents", (long)(cost * 100));
        cmd.ExecuteNonQuery();
    }

    public void Apply(string supplier, DateOnly date, string text, int expected) =>
        Write((catalog, cmd) =>
        {
            foreach (var change in catalog.Preview(supplier, date, text))
                InsertCost(cmd, change.Item, date, change.Next);
        }, expected);

    public void ApplyFile(string contents, int expected) => Write((catalog, cmd) =>
    {
        var file = PriceFile.Read(catalog, contents);
        if (!file.CanApply) throw new InvalidDataException("Resolve all issues before applying changes.");
        foreach (var row in file.Lines.Where(l => l.Changed))
            InsertCost(cmd, row.Price!.Item, file.Effective, row.Price.Next);
    }, expected);

    private static void SetStatus(SqliteCommand cmd, string key, DateOnly date, bool active)
    {
        cmd.Parameters.Clear();
        cmd.CommandText = "INSERT INTO availability(sku,day,active) VALUES ($sku,$day,$active)";
        cmd.Parameters.AddWithValue("$sku", key);
        cmd.Parameters.AddWithValue("$day", date.DayNumber);
        cmd.Parameters.AddWithValue("$active", active);
        cmd.ExecuteNonQuery();
    }

    public void Add(StockItem item, DateOnly date, int expected) => Write((catalog, cmd) =>
    {
        var row = catalog.ValidateNew(item);
        cmd.CommandText = "INSERT INTO products VALUES ($sku,$spec)";
        cmd.Parameters.AddWithValue("$sku", row.Key);
        cmd.Parameters.AddWithValue("$spec", JsonSerializer.Serialize(row));
        cmd.ExecuteNonQuery();
        SetStatus(cmd, row.Key, date, true);
    }, expected);

    public void Status(StockItem item, DateOnly day, bool active, int expected) => Write((catalog, cmd) =>
    {
        if (!catalog.Items.Contains(item) || catalog.Events.Any(e => e.Key == item.Key && e.Day >= day)
            || catalog.Active(item, day) == active)
            throw new InvalidDataException("Choose a later date and a different status.");
        SetStatus(cmd, item.Key, day, active);
    }, expected);
}
