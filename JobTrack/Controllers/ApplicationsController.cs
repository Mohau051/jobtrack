using JobTrack.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Controllers;

public class ApplicationsController(TrackerContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Applications.Where(a => a.Status != Stage.Todo).AsNoTracking().Include(a => a.Sessions).OrderByDescending(a => a.AppliedOn)
            .ThenByDescending(a => a.Id).ToListAsync());

    public async Task<IActionResult> Report() =>
        View(await db.Applications.AsNoTracking().Include(a => a.Sessions).ToListAsync());

    public async Task<IActionResult> Timer(int? id)
    {
        ViewData["Selected"] = id;
        return View(await db.Applications.AsNoTracking().Include(a => a.Sessions)
            .OrderByDescending(a => a.Id).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Start(int applicationId, int minutes)
    {
        if (!ModelState.IsValid || minutes is < 1 or > 240) return BadRequest();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        // Serialize simultaneous starts across tabs before reading the active session.
        // SQLite already obtains a write lock when this transaction begins.
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = 'JobTrack.StartSession',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction';
                IF @result < 0 THROW 51000, 'Unable to lock timer.', 1;
                """);
        if (!await db.Applications.AnyAsync(a => a.Id == applicationId)) return NotFound();
        var now = FocusSession.Now;
        if (await db.Sessions.AnyAsync(s => s.FinishedAt == null &&
            (s.PausedAt != null || s.Deadline > now)))
        {
            TempData["Message"] = "A session is already open. Finish it before starting another.";
        }
        else
        {
            db.Sessions.Add(new FocusSession {
                ApplicationId = applicationId, Started = now,
                TargetSeconds = minutes * 60, Deadline = now + minutes * 60000L
            });
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Timer), new { id = applicationId });
    }

    [HttpPost]
    public async Task<IActionResult> Change(int id, int revision, string command)
    {
        var session = await db.Sessions.FindAsync(id);
        if (session == null) return RedirectToAction(nameof(Timer));
        if (ModelState.IsValid && revision == session.Revision && session.Change(command, FocusSession.Now))
        {
            try
            {
                await db.SaveChangesAsync();
                if (command == "finish") TempData["Message"] = "Session saved to your application.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Message"] = "Session changed elsewhere. Showing the latest timer.";
            }
        }
        return RedirectToAction(nameof(Timer), new { id = session.ApplicationId });
    }

    public async Task<IActionResult> Plan()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var first = new DateOnly(today.Year, today.Month, 1);
        var dates = await db.Applications.Where(a => a.Status != Stage.Todo &&
            a.AppliedOn >= first && a.AppliedOn <= today).Select(a => a.AppliedOn).ToListAsync();
        var tasks = await db.Applications.AsNoTracking().Where(a => a.Status == Stage.Todo)
            .OrderBy(a => a.ReminderAt == null).ThenBy(a => a.ReminderAt).ThenByDescending(a => a.Id).ToListAsync();
        return View(new Planner(tasks, await db.Goals.FindAsync(1) ?? new Goals(),
            dates.Count(date => date == today), dates.Count));
    }

    [HttpPost]
    public async Task<IActionResult> SaveGoals([Bind(Prefix = "Targets")] Goals targets)
    {
        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Use whole numbers from 1 to 9999, or leave a goal blank.";
            return RedirectToAction(nameof(Plan));
        }
        var goals = await db.Goals.FindAsync(1) ?? db.Goals.Add(new Goals()).Entity;
        goals.Daily = targets.Daily;
        goals.Monthly = targets.Monthly;
        await db.SaveChangesAsync();
        TempData["Message"] = "Goals updated.";
        return RedirectToAction(nameof(Plan));
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var changed = await db.Applications.Where(a => a.Id == id && a.Status == Stage.Todo)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, Stage.Applied)
                .SetProperty(a => a.AppliedOn, today).SetProperty(a => a.ReminderAt, (DateTime?)null));
        if (changed > 0) TempData["Message"] = "Marked as applied. You'll find it in Applications.";
        return RedirectToAction(nameof(Plan));
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Due()
    {
        var now = DateTime.Now;
        return Json(await db.Applications.AsNoTracking()
            .Where(a => a.Status == Stage.Todo && a.ReminderAt <= now)
            .OrderBy(a => a.ReminderAt)
            .Select(a => new { a.Id, a.Role, a.Company, a.ReminderAt }).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Reminder(int id, bool snooze)
    {
        var now = DateTime.Now;
        DateTime? next = snooze ? now.AddMinutes(10) : null;
        await db.Applications.Where(a => a.Id == id && a.Status == Stage.Todo && a.ReminderAt <= now)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.ReminderAt, next));
        return Json(new { next });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0, bool todo = false)
    {
        if (id == 0) return View(new Application { Status = todo ? Stage.Todo : Stage.Applied });
        var job = await db.Applications.FindAsync(id);
        return job == null ? NotFound() : View(job);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Application job)
    {
        var todo = job.Status == Stage.Todo;
        if (!todo) job.ReminderAt = null;
        if (!ModelState.IsValid) return View(job);
        if (job.Id == 0) db.Applications.Add(job);
        else
        {
            var current = await db.Applications.FindAsync(job.Id);
            if (current == null) return NotFound();
            if ((current.Status == Stage.Todo) != todo)
                return Conflict("This job changed. Refresh the list before editing.");
            db.Entry(current).CurrentValues.SetValues(job);
        }
        await db.SaveChangesAsync();
        TempData["Message"] = todo ? "To-do saved." : "Application saved.";
        return RedirectToAction(todo ? nameof(Plan) : nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var job = await db.Applications.FindAsync(id);
        if (job == null) return NotFound();
        db.Applications.Remove(job);
        await db.SaveChangesAsync();
        TempData["Message"] = "Application deleted.";
        return RedirectToAction(job.Status == Stage.Todo ? nameof(Plan) : nameof(Index));
    }
}
