using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

public sealed partial class JobStore
{
    private static WorkshopTicket ReadWorkshop(SqliteCommand cmd, long ticket)
    {
        cmd.Parameters.Clear();
        var intake = History(cmd, ticket);
        var checks = new List<PrepEntry>();
        cmd.CommandText = "SELECT sequence, operation, recorded, payload FROM workshop_checks WHERE ticket=$ticket ORDER BY sequence";
        using var reader = cmd.ExecuteReader();
        var state = IntakeState.Empty;
        while (reader.Read())
        {
            var check = JsonSerializer.Deserialize<PrepRequest>(reader.GetString(3), Options);
            if (check == null || check.Operation.ToString("N") != reader.GetString(1) ||
                reader.GetInt32(0) != checks.Count + 1 || check.IntakeVersion > intake.State.Version)
                throw new InvalidDataException("Check the workshop history.");
            while (state.Version < check.IntakeVersion)
                state = state.Apply(intake.Job, intake.Events[state.Version].Request);
            new WorkshopTicket(intake with { State = state }, checks).Validate(check);
            checks.Add(new(check, reader.GetDateTimeOffset(2)));
        }
        reader.Close();
        return ReadProduction(cmd, new(intake, checks));
    }

    public PrepEntry Prepare(PrepRequest input, int? expectedSteps = null)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var ticket = ReadWorkshop(cmd, input.Ticket);
        var prior = ticket.Checks.SingleOrDefault(x => x.Check.Operation == input.Operation);
        if (prior != null)
        {
            if (prior.Check != input) throw new InvalidDataException("Check already saved with different details. Refresh.");
            return prior;
        }
        if (expectedSteps != null && expectedSteps != ticket.Work.Count)
            throw new InvalidDataException("Production changed. Refresh the ticket.");
        ticket.Validate(input);
        var entry = new PrepEntry(input, DateTimeOffset.UtcNow);
        cmd.CommandText = """
            INSERT INTO workshop_checks(ticket, sequence, operation, recorded, payload)
            VALUES ($ticket, $sequence, $operation, $recorded, $payload)
            """;
        cmd.Parameters.AddWithValue("$sequence", ticket.Checks.Count + 1);
        cmd.Parameters.AddWithValue("$operation", input.Operation.ToString("N"));
        cmd.Parameters.AddWithValue("$recorded", entry.Recorded);
        cmd.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(input, Options));
        cmd.ExecuteNonQuery();
        tx.Commit();
        folder.OnPracticeStep?.Invoke(input.Result == PrepResult.Prepared ? GuideStep.Prepared : GuideStep.Hold);
        return entry;
    }

    public IReadOnlyList<WorkshopTicket> Workshop(out List<long> unreadable) =>
        ReadQueue(ReadWorkshop, item => item.Job.Request.Promised, out unreadable);
}
