using Microsoft.Data.Sqlite;

namespace PictureFrame;

public sealed partial class CopyJournal
{
    public CollectorBook Collectors()
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var orders = Orders(cmd);
        var stock = new PurchaseReview(Load(cmd, Originals, orders), orders);
        cmd.CommandText = "SELECT collector,item FROM interests";
        using var rows = cmd.ExecuteReader();
        var interests = new List<Interest>();
        while (rows.Read())
        {
            var interest = new Interest(rows.GetString(0), rows.GetString(1));
            if (!interest.Valid) throw new InvalidDataException("Unknown collector or request.");
            interests.Add(interest);
        }
        return new(stock, interests);
    }

    public bool ChangeInterest(Interest interest, bool add)
    {
        if (!interest.Valid) return false;
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: false);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        if (add && Collector.Marks.Contains(interest.Item))
        {
            var stock = Load(cmd, Originals);
            var print = stock.Prints.SingleOrDefault(p => p.Fraction == interest.Item);
            if (print != null && stock.Read(print.Key) is { Commitment: Claim.Sold } sold &&
                sold.CollectorId == interest.CollectorId) return false;
        }
        var changed = WriteInterest(cmd, interest, add);
        tx.Commit();
        return changed;
    }

    private static bool WriteInterest(SqliteCommand cmd, Interest interest, bool add)
    {
        cmd.Parameters.Clear();
        cmd.CommandText = add ? "INSERT OR IGNORE INTO interests(collector,item) VALUES ($id,$item)"
            : "DELETE FROM interests WHERE collector=$id AND item=$item";
        cmd.Parameters.AddWithValue("$id", interest.CollectorId);
        cmd.Parameters.AddWithValue("$item", interest.Item);
        return cmd.ExecuteNonQuery() == 1;
    }
}
