using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Models;

public class Goals
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; set; } = 1;

    [Range(1, 9999), Display(Name = "Daily goal")]
    public int? Daily { get; set; }

    [Range(1, 9999), Display(Name = "Monthly goal")]
    public int? Monthly { get; set; }

    public static async Task UpgradeAsync(TrackerContext db)
    {
        if (db.Database.IsSqlite())
        {
            var exists = await db.Database.SqlQuery<int>(
                $"SELECT COUNT(*) AS Value FROM pragma_table_info('Applications') WHERE name = 'ReminderAt'").SingleAsync();
            if (exists == 0)
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE Applications ADD COLUMN ReminderAt TEXT NULL");
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS Goals (Id INTEGER PRIMARY KEY, Daily INTEGER NULL, Monthly INTEGER NULL)
                """);
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync("""
                IF COL_LENGTH('Applications', 'ReminderAt') IS NULL
                    ALTER TABLE Applications ADD ReminderAt datetime2 NULL;
                IF OBJECT_ID(N'Goals', N'U') IS NULL
                    CREATE TABLE Goals (Id int PRIMARY KEY, Daily int NULL, Monthly int NULL);
                """);
        }
    }
}

public record Planner(List<Application> Tasks, Goals Targets, int Today, int ThisMonth);
