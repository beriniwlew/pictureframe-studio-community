using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

public sealed partial class JobStore
{
    private static WorkshopTicket ReadProduction(SqliteCommand cmd, WorkshopTicket ticket)
    {
        var entries = new List<WorkEntry>();
        cmd.CommandText = "SELECT sequence, operation, recorded, payload FROM production_steps WHERE ticket=$ticket ORDER BY sequence";
        using var reader = cmd.ExecuteReader();
        var state = IntakeState.Empty;
        int checkedCount = 0;
        while (reader.Read())
        {
            var input = JsonSerializer.Deserialize<WorkRequest>(reader.GetString(3), Options);
            if (input == null || input.Operation.ToString("N") != reader.GetString(1) ||
                reader.GetInt32(0) != entries.Count + 1 || input.IntakeVersion > ticket.Intake.State.Version ||
                input.CheckCount < checkedCount || input.CheckCount > ticket.Checks.Count)
                throw new InvalidDataException("Check production history.");
            while (state.Version < input.IntakeVersion)
                state = state.Apply(ticket.Job, ticket.Intake.Events[state.Version].Request);
            checkedCount = input.CheckCount;
            var then = new WorkshopTicket(ticket.Intake with { State = state },
                ticket.Checks.Take(checkedCount).ToArray()) { Work = entries };
            then.ValidateWork(input);
            entries.Add(new(input, reader.GetDateTimeOffset(2)));
        }
        reader.Close();
        return ReadPickup(cmd, ticket with { Work = entries });
    }

    public WorkEntry RecordWork(WorkRequest input)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var ticket = ReadWorkshop(cmd, input.Ticket);
        var prior = ticket.Work.SingleOrDefault(x => x.Request.Operation == input.Operation);
        if (prior != null)
        {
            if (prior.Request != input) throw new InvalidDataException("Step already recorded with different details.");
            return prior;
        }
        ticket.ValidateWork(input);
        var entry = new WorkEntry(input, DateTimeOffset.UtcNow);
        cmd.CommandText = """
            INSERT INTO production_steps(ticket, sequence, operation, recorded, payload)
            VALUES ($ticket, $sequence, $operation, $recorded, $payload)
            """;
        cmd.Parameters.AddWithValue("$sequence", ticket.Work.Count + 1);
        cmd.Parameters.AddWithValue("$operation", input.Operation.ToString("N"));
        cmd.Parameters.AddWithValue("$recorded", entry.Recorded);
        cmd.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(input, Options));
        cmd.ExecuteNonQuery();
        tx.Commit();
        folder.OnPracticeStep?.Invoke(input.Action switch
        {
            WorkAction.Pass => GuideStep.Transfer,
            WorkAction.Fail or WorkAction.Rework => GuideStep.Rework,
            WorkAction.Finish => GuideStep.Inspect,
            _ => GuideStep.Working
        });
        return entry;
    }
}
