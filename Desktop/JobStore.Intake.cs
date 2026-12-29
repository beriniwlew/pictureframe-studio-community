using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace PictureFrame;

public sealed partial class JobStore
{
    private static IntakeHistory ReadHistory(SqliteCommand cmd, FramingJob job)
    {
        cmd.Parameters.Clear();
        cmd.Parameters.AddWithValue("$ticket", job.Number);
        cmd.CommandText = "SELECT version, recorded, payload, operation FROM intake_events WHERE ticket=$ticket ORDER BY version";
        using var reader = cmd.ExecuteReader();
        var events = new List<IntakeEvent>();
        var state = IntakeState.Empty;
        while (reader.Read())
        {
            var input = JsonSerializer.Deserialize<IntakeRequest>(reader.GetString(2), Options);
            if (input == null || input.Operation.ToString("N") != reader.GetString(3) ||
                reader.GetInt32(0) != state.Version + 1)
                throw new InvalidDataException("Check the intake history.");
            state = state.Apply(job, input);
            events.Add(new(input, reader.GetDateTimeOffset(1)));
        }
        return new(job, state, events);
    }

    public IntakeHistory History(long ticket)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        return History(cmd, ticket);
    }

    private static IntakeHistory History(SqliteCommand cmd, long ticket)
    {
        cmd.CommandText = "SELECT ticket, accepted, snapshot FROM accepted WHERE ticket=$ticket";
        cmd.Parameters.AddWithValue("$ticket", ticket);
        FramingJob job;
        using (var reader = cmd.ExecuteReader())
        {
            if (!reader.Read()) throw new InvalidDataException("Ticket missing. Refresh Jobs.");
            job = Read(reader);
        }
        return ReadHistory(cmd, job);
    }

    public IntakeEvent Record(IntakeRequest input)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var history = History(cmd, input.Ticket);
        var prior = history.Events.SingleOrDefault(e => e.Request.Operation == input.Operation);
        if (prior != null)
        {
            if (prior.Request != input) throw new InvalidDataException("This action was already saved with different details.");
            return prior;
        }
        var next = history.State.Apply(history.Job, input);
        var result = new IntakeEvent(input, DateTimeOffset.UtcNow);
        cmd.CommandText = """
            INSERT INTO intake_events(ticket, version, operation, recorded, payload)
            VALUES ($ticket, $version, $operation, $recorded, $payload)
            """;
        cmd.Parameters.AddWithValue("$version", next.Version);
        cmd.Parameters.AddWithValue("$operation", input.Operation.ToString("N"));
        cmd.Parameters.AddWithValue("$recorded", result.Recorded);
        cmd.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(input, Options));
        cmd.ExecuteNonQuery();
        var counterMove = next.Location == IntakePlace.Counter && input.Action == IntakeAction.Move;
        var ready = folder.OnPracticeStep != null && counterMove && ReadWorkshop(cmd, input.Ticket).PickupReady;
        tx.Commit();
        folder.OnPracticeStep?.Invoke(next.Condition == IntakeCondition.Concern ? GuideStep.Hold :
            next.Location == IntakePlace.Workshop ? GuideStep.CheckMaterials :
            counterMove ? (ready ? GuideStep.Counter : GuideStep.Ask) : GuideStep.Received);
        return result;
    }

    public IReadOnlyList<IntakeHistory> Queue(out List<long> unreadable) =>
        ReadQueue(History, item => item.Job.Request.Promised, out unreadable);

    private IReadOnlyList<T> ReadQueue<T>(Func<SqliteCommand, long, T> read, Func<T, DateOnly> due,
        out List<long> unreadable)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT ticket FROM accepted ORDER BY ticket DESC";
        var ids = new List<long>();
        using (var reader = cmd.ExecuteReader())
            while (reader.Read()) ids.Add(reader.GetInt64(0));
        unreadable = [];
        var items = new List<T>();
        foreach (var id in ids)
        {
            cmd.Parameters.Clear();
            try { items.Add(read(cmd, id)); }
            catch (Exception e) when (e is JsonException or InvalidDataException or FormatException
                or InvalidCastException or OverflowException or ArgumentException)
            {
                unreadable.Add(id);
            }
        }
        return items.OrderBy(due).ToArray();
    }
}
