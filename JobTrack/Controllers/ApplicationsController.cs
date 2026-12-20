using JobTrack.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Controllers;

public class ApplicationsController(TrackerContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Applications.AsNoTracking().Include(a => a.Sessions).OrderByDescending(a => a.AppliedOn)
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

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0) return View(new Application());
        var job = await db.Applications.FindAsync(id);
        return job == null ? NotFound() : View(job);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Application job)
    {
        if (!ModelState.IsValid) return View(job);
        if (job.Id == 0) db.Applications.Add(job);
        else
        {
            var current = await db.Applications.FindAsync(job.Id);
            if (current == null) return NotFound();
            db.Entry(current).CurrentValues.SetValues(job);
        }
        await db.SaveChangesAsync();
        TempData["Message"] = "Application saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var job = await db.Applications.FindAsync(id);
        if (job == null) return NotFound();
        db.Applications.Remove(job);
        await db.SaveChangesAsync();
        TempData["Message"] = "Application deleted.";
        return RedirectToAction(nameof(Index));
    }
}
