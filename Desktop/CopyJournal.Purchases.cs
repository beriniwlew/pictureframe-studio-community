using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace PictureFrame;

public sealed partial class CopyJournal
{
    private static readonly JsonSerializerOptions PurchaseJson = new() { IgnoreReadOnlyProperties = true };
    private static readonly CopyKey[] Originals = GalleryPrint.Samples.Select(p => p.Key).ToArray();

    private static PrintPurchase[] Orders(SqliteCommand cmd)
    {
        cmd.CommandText = "SELECT id,body FROM purchases ORDER BY id";
        using var rows = cmd.ExecuteReader();
        var orders = new List<PrintPurchase>();
        while (rows.Read())
        {
            var order = JsonSerializer.Deserialize<PrintPurchase>(rows.GetString(1));
            if (order == null || !order.Valid || order.Id != rows.GetInt64(0) ||
                order.Id != orders.Count + 1 || (order with { Status = PurchaseStatus.OnOrder,
                    Actual = null, Received = null }).Blocked(orders) != null)
                throw new InvalidDataException("Inconsistent purchase records.");
            orders.Add(order);
        }
        return orders.ToArray();
    }

    public PurchaseReview ReviewPurchases()
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var orders = Orders(cmd);
        return new(Load(cmd, Originals, orders), orders);
    }

    public PrintPurchase Order(Kind run, int number, string supplier, decimal expected) =>
        SavePurchase(null, orders =>
        {
            var order = new PrintPurchase(orders.Length + 1, run, number, supplier, expected, PurchaseStatus.OnOrder);
            if (order.Blocked(orders) is string message) throw new InvalidOperationException(message);
            return order;
        });

    public PrintPurchase CancelOrder(PrintPurchase selected) =>
        SavePurchase(selected, _ => selected with { Status = PurchaseStatus.Canceled });

    public PrintPurchase Receive(PrintPurchase selected, string marking, decimal cost) =>
        SavePurchase(selected, _ =>
        {
            if (!string.Equals(marking.Trim(), selected.Fraction, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The marking does not match. Set the print aside and check the order.");
            if (cost <= 0 || !OrderCheck.ValidMoney(cost)) throw new InvalidOperationException("Check the invoice cost.");
            return selected with { Status = PurchaseStatus.Received, Actual = cost, Received = DateOnly.FromDateTime(DateTime.Today) };
        });

    private PrintPurchase SavePurchase(PrintPurchase? selected, Func<PrintPurchase[], PrintPurchase> create)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: false);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var orders = Orders(cmd);
        var ledger = Load(cmd, Originals, orders);
        if (selected != null && (selected.Status != PurchaseStatus.OnOrder || !orders.Contains(selected)))
            throw new InvalidOperationException("This order changed. Refresh before continuing.");
        var order = create(orders);
        cmd.CommandText = selected == null ? "INSERT INTO purchases(id,body) VALUES ($id,$body)" :
            "UPDATE purchases SET body=$body WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", order.Id);
        cmd.Parameters.AddWithValue("$body", JsonSerializer.Serialize(order, PurchaseJson));
        cmd.ExecuteNonQuery();
        if (order.Status == PurchaseStatus.Received)
        {
            var copy = new CopyLedger([order.Key]);
            if (ledger.Prints.Any(p => p.Key == order.Key) ||
                copy.TryApply(order.Key, CopyAction.RecordFigures, false, figures: order.Cost) != Outcome.Applied)
                throw new InvalidDataException("Cannot create this copy.");
            Append(cmd, copy.History(order.Key)[0]);
        }
        tx.Commit();
        return order;
    }
}
