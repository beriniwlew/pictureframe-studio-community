using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

// Each operation works on a fresh ledger. Publish it only after commit.
public sealed partial class CopyJournal(string directory)
{
    public static CopyJournal Local() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PictureFrameStudio", "PracticeCopies"));

    public CopyLedger Read(IEnumerable<CopyKey> keys)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        using var tx = db.BeginTransaction(deferred: true);
        cmd.Transaction = tx;
        return Load(cmd, keys);
    }

    public (CopyLedger Ledger, Outcome Result) Apply(IEnumerable<CopyKey> keys, CopyLedger displayed,
        CopyKey key, CopyAction action, Place? destination = null, string? scan = null, GalleryFrame? frame = null,
        PrintFinance? figures = null, string? collectorId = null)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: false);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var latest = Load(cmd, keys);
        if (!latest.History(key).SequenceEqual(displayed.History(key)))
            return (latest, Outcome.Changed);

        if (action == CopyAction.Sell && figures == null) return (latest, Outcome.InvalidStep);
        var result = latest.TryApply(key, action, false, destination, scan, frame, figures, collectorId);
        if (result == Outcome.Applied)
        {
            Append(cmd, latest.History(key)[0]);
            if (action == CopyAction.Sell && latest.Read(key).CollectorId is string buyer)
                WriteInterest(cmd, new(buyer, latest.Prints.Single(p => p.Key == key).Fraction), false);
            tx.Commit();
        }
        return (latest, result);
    }

    private static void Append(SqliteCommand cmd, CopyEvent entry)
    {
        cmd.Parameters.Clear();
        cmd.CommandText = "INSERT INTO events(body) VALUES ($body)";
        cmd.Parameters.AddWithValue("$body", JsonSerializer.Serialize(entry));
        cmd.ExecuteNonQuery();
    }

    private static CopyLedger Load(SqliteCommand cmd, IEnumerable<CopyKey> keys, PrintPurchase[]? orders = null)
    {
        var received = (orders ?? Orders(cmd)).Where(o => o.Status == PurchaseStatus.Received).ToArray();
        cmd.CommandText = "SELECT id, body FROM events ORDER BY id";
        using var rows = cmd.ExecuteReader();
        var records = new List<CopyEvent>();
        while (rows.Read())
        {
            if (rows.GetInt64(0) != records.Count + 1)
                throw new InvalidDataException("Incomplete practice history.");
            records.Add(JsonSerializer.Deserialize<CopyEvent>(rows.GetString(1))
                ?? throw new InvalidDataException("Missing practice event."));
        }
        foreach (var order in received)
        {
            var first = records.FirstOrDefault(e => e.Key == order.Key);
            if (first?.Action != CopyAction.RecordFigures || first.After?.Figures != order.Cost)
                throw new InvalidDataException("Receipt does not match print history.");
        }
        return CopyLedger.Restore(keys, records, received.Select(o => o.Print));
    }

    private SqliteConnection Open()
    {
        Directory.CreateDirectory(directory);
        var previous = new[] { "copies-v5.db", "copies-v4.db", "copies-v3.db", "copies-v2.db", "copies-v1.db" }
            .FirstOrDefault(name => File.Exists(Path.Combine(directory, name))) ?? "copies-v3.db";
        var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = PracticeDatabase.Upgrade(directory, previous, "copies-v6.db"), Pooling = false, DefaultTimeout = 2
        }.ToString());
        try
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS events(id INTEGER PRIMARY KEY, body TEXT NOT NULL);
                CREATE TABLE IF NOT EXISTS interests(collector TEXT NOT NULL, item TEXT NOT NULL,
                    PRIMARY KEY(collector,item));
                CREATE TABLE IF NOT EXISTS purchases(id INTEGER PRIMARY KEY, body TEXT NOT NULL);
                """;
            cmd.ExecuteNonQuery();
            return db;
        }
        catch { db.Dispose(); throw; }
    }
}
