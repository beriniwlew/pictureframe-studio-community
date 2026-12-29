using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

public sealed partial class JobStore
{
    private static WorkshopTicket ReadPickup(SqliteCommand cmd, WorkshopTicket ticket)
    {
        cmd.CommandText = "SELECT kind,operation,recorded,payload FROM pickup_entries WHERE ticket=$ticket ORDER BY CASE kind WHEN 'Settle' THEN 0 ELSE 1 END";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var r = JsonSerializer.Deserialize<PickupRequest>(reader.GetString(3), Options);
            if (r == null || r.Action.ToString() != reader.GetString(0) ||
                r.Operation.ToString("N") != reader.GetString(1) || r.Ticket != ticket.Job.Number ||
                r.Tag != ticket.Job.Tag || r.Operation == Guid.Empty || string.IsNullOrWhiteSpace(r.Staff))
                throw new InvalidDataException("Invalid pickup record.");
            var entry = new PickupEntry(r, reader.GetDateTimeOffset(2));
            if (r.Action == PickupAction.Settle)
            {
                // A later condition hold must never erase a recorded payment.
                if (r.Amount <= 0 || r.Amount != ticket.Job.Request.Balance || r.HandoffConfirmed)
                    throw new InvalidDataException("Invalid simulated payment.");
                ticket = ticket with { Settlement = entry };
            }
            else
            {
                ticket.ValidatePickup(r);
                ticket = ticket with { Release = entry };
            }
        }
        return ticket;
    }

    public void VerifyRelease(PickupRequest input, string claim)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var ticket = ReadWorkshop(cmd, input.Ticket);
        ticket.VerifyClaim(input, claim);
        ticket.ValidatePickup(input);
    }

    public WorkshopTicket Pickup(PickupRequest input, string claim)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var ticket = ReadWorkshop(cmd, input.Ticket);
        ticket.VerifyClaim(input, claim);
        var prior = input.Action == PickupAction.Settle ? ticket.Settlement : ticket.Release;
        if (prior != null)
        {
            if (prior.Request == input) return ticket;
            throw new InvalidDataException("Already recorded. Close and refresh Jobs.");
        }
        ticket.ValidatePickup(input);
        cmd.CommandText = """
            INSERT INTO pickup_entries(ticket,kind,operation,recorded,payload)
            VALUES ($ticket,$kind,$operation,$time,$payload)
            """;
        cmd.Parameters.AddWithValue("$kind", input.Action.ToString());
        cmd.Parameters.AddWithValue("$operation", input.Operation.ToString("N"));
        cmd.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow);
        cmd.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(input, Options));
        cmd.ExecuteNonQuery();
        var updated = ReadWorkshop(cmd, input.Ticket);
        tx.Commit();
        folder.OnPracticeStep?.Invoke(updated.Completed ? GuideStep.Completed : GuideStep.Paid);
        return updated;
    }
}
