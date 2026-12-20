using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Models;

public class FocusSession
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public long Started { get; set; }
    public int TargetSeconds { get; set; }
    public long Deadline { get; set; }
    public long? PausedAt { get; set; }
    public long? FinishedAt { get; set; }
    [ConcurrencyCheck] public int Revision { get; set; }

    // Store the deadline up front so expiration requires neither a browser nor a worker.
    public long Remaining(long now) =>
        Math.Clamp(Deadline - (FinishedAt ?? PausedAt ?? now), 0L, TargetSeconds * 1000L);
    public long Elapsed(long now) => TargetSeconds * 1000L - Remaining(now);
    public bool Active(long now) => FinishedAt == null && Remaining(now) > 0;

    public bool Change(string command, long now)
    {
        if (!Active(now)) return false;
        switch (command)
        {
            case "pause" when PausedAt == null:
                PausedAt = now;
                break;
            case "resume" when PausedAt != null:
                Deadline += now - PausedAt.Value;
                PausedAt = null;
                break;
            case "finish":
                FinishedAt = PausedAt ?? now;
                PausedAt = null;
                break;
            default:
                return false;
        }
        Revision++;
        return true;
    }

    public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    // EnsureCreated does not add tables to an existing v1 database.
    public static async Task UpgradeAsync(TrackerContext db)
    {
        if (db.Database.IsSqlite())
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS Sessions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ApplicationId INTEGER NOT NULL REFERENCES Applications(Id) ON DELETE CASCADE,
                    Started INTEGER NOT NULL, TargetSeconds INTEGER NOT NULL, Deadline INTEGER NOT NULL,
                    PausedAt INTEGER, FinishedAt INTEGER, Revision INTEGER NOT NULL
                );
                CREATE INDEX IF NOT EXISTS IX_Sessions_ApplicationId ON Sessions(ApplicationId);
                """);
        else
            await db.Database.ExecuteSqlRawAsync("""
                IF OBJECT_ID(N'Sessions', N'U') IS NULL
                BEGIN
                    CREATE TABLE Sessions (
                        Id int IDENTITY PRIMARY KEY,
                        ApplicationId int NOT NULL REFERENCES Applications(Id) ON DELETE CASCADE,
                        Started bigint NOT NULL, TargetSeconds int NOT NULL, Deadline bigint NOT NULL,
                        PausedAt bigint NULL, FinishedAt bigint NULL, Revision int NOT NULL
                    );
                    CREATE INDEX IX_Sessions_ApplicationId ON Sessions(ApplicationId);
                END
                """);
    }
}
