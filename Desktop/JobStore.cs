using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace PictureFrame;

// Each row is the entire first acceptance, including its simulated receipt.
// A saved design can produce one ticket. Saving a copy starts another job.
public sealed partial class JobStore(DraftFolder folder, string directory) : IJobStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        IgnoreReadOnlyProperties = true, RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    private SqliteConnection Open()
    {
        Directory.CreateDirectory(directory);
        var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(directory, "practice.db"), Pooling = false, ForeignKeys = true, DefaultTimeout = 2
        }.ToString());
        try
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS accepted (
                    ticket INTEGER PRIMARY KEY AUTOINCREMENT,
                    design_ticks INTEGER NOT NULL UNIQUE,
                    accepted TEXT NOT NULL,
                    snapshot TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS production_steps (
                    ticket INTEGER NOT NULL REFERENCES accepted(ticket),
                    sequence INTEGER NOT NULL,
                    operation TEXT NOT NULL UNIQUE,
                    recorded TEXT NOT NULL,
                    payload TEXT NOT NULL,
                    PRIMARY KEY(ticket,sequence)
                );
                CREATE TABLE IF NOT EXISTS workshop_checks (
                    ticket INTEGER NOT NULL REFERENCES accepted(ticket),
                    sequence INTEGER NOT NULL,
                    operation TEXT NOT NULL UNIQUE,
                    recorded TEXT NOT NULL,
                    payload TEXT NOT NULL,
                    PRIMARY KEY(ticket,sequence)
                );
                CREATE TABLE IF NOT EXISTS intake_events (
                    ticket INTEGER NOT NULL REFERENCES accepted(ticket),
                    version INTEGER NOT NULL,
                    operation TEXT NOT NULL UNIQUE,
                    recorded TEXT NOT NULL,
                    payload TEXT NOT NULL,
                    PRIMARY KEY(ticket,version)
                );
                CREATE TABLE IF NOT EXISTS pickup_entries (
                    ticket INTEGER NOT NULL REFERENCES accepted(ticket),
                    kind TEXT NOT NULL CHECK(kind IN ('Settle','Release')),
                    operation TEXT NOT NULL UNIQUE,
                    recorded TEXT NOT NULL,
                    payload TEXT NOT NULL,
                    PRIMARY KEY(ticket,kind)
                );
                CREATE TRIGGER IF NOT EXISTS closed_piece BEFORE INSERT ON intake_events
                  WHEN EXISTS(SELECT 1 FROM pickup_entries WHERE ticket=NEW.ticket AND kind='Release')
                  BEGIN SELECT RAISE(ABORT, 'Already picked up.'); END;
                CREATE TRIGGER IF NOT EXISTS pickup_no_update BEFORE UPDATE ON pickup_entries
                  BEGIN SELECT RAISE(ABORT, 'Keep pickup history intact.'); END;
                CREATE TRIGGER IF NOT EXISTS pickup_no_delete BEFORE DELETE ON pickup_entries
                  BEGIN SELECT RAISE(ABORT, 'Keep pickup history intact.'); END;
                CREATE TRIGGER IF NOT EXISTS intake_no_update BEFORE UPDATE ON intake_events
                  BEGIN SELECT RAISE(ABORT, 'Append a correction instead.'); END;
                CREATE TRIGGER IF NOT EXISTS intake_no_delete BEFORE DELETE ON intake_events
                  BEGIN SELECT RAISE(ABORT, 'Keep intake history intact.'); END;
                """;
            cmd.ExecuteNonQuery();
            return db;
        }
        catch { db.Dispose(); throw; }
    }

    public JobReview Review(CounterDraft draft)
    {
        var sheet = folder.LatestPricing();
        return JobReview.Prepare(draft, folder.LatestRates(), sheet.Rules, sheet.Revision);
    }

    private static FramingJob Read(SqliteDataReader reader)
    {
        var request = JsonSerializer.Deserialize<JobRequest>(reader.GetString(2), Options);
        if (request == null || !request.Review.Design.Valid || request.Review.Design.Edition != null)
            throw new InvalidDataException("Check the practice ticket file.");
        request.Validate(DateOnly.MinValue);
        return new(reader.GetInt64(0), reader.GetDateTimeOffset(1), request);
    }

    public FramingJob Accept(JobRequest request)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        var design = request.Review.Design;
        cmd.Parameters.AddWithValue("$key", design.Saved.UtcTicks);
        cmd.CommandText = "SELECT ticket, accepted, snapshot FROM accepted WHERE design_ticks=$key";
        using (var reader = cmd.ExecuteReader())
        {
            if (reader.Read())
            {
                var prior = Read(reader);
                if (JsonSerializer.Serialize(prior.Request, Options) == JsonSerializer.Serialize(request, Options))
                    return prior;
                throw new InvalidDataException($"{prior.Ticket} already uses this design. Save a copy for another job.");
            }
        }

        request.Validate(DateOnly.FromDateTime(DateTime.Today));
        var saved = folder.ReadCounter(null, out _).Where(d => d.Saved == design.Saved).ToArray();
        if (saved.Length != 1 || JsonSerializer.Serialize(Review(saved[0]), Options) !=
            JsonSerializer.Serialize(request.Review, Options))
            throw new InvalidDataException("Design or rates changed. Close this review and reopen the saved design.");

        cmd.CommandText = """
            INSERT INTO accepted(design_ticks, accepted, snapshot) VALUES ($key, $time, $data)
            RETURNING ticket, accepted, snapshot
            """;
        cmd.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow);
        cmd.Parameters.AddWithValue("$data", JsonSerializer.Serialize(request, Options));
        FramingJob job;
        using (var reader = cmd.ExecuteReader())
        {
            if (!reader.Read()) throw new InvalidDataException("Could not create the practice ticket.");
            job = Read(reader);
        }
        tx.Commit();
        folder.OnPracticeStep?.Invoke(GuideStep.Accepted);
        return job;
    }

    public IReadOnlyList<FramingJob> List()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT ticket, accepted, snapshot FROM accepted ORDER BY ticket DESC";
        using var reader = cmd.ExecuteReader();
        var jobs = new List<FramingJob>();
        while (reader.Read()) jobs.Add(Read(reader));
        return jobs.OrderBy(j => j.Request.Promised).ToArray();
    }
}
