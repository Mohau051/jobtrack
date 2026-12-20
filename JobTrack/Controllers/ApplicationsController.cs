using JobTrack.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Controllers;

public class ApplicationsController(TrackerContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Applications.AsNoTracking().OrderByDescending(a => a.AppliedOn)
            .ThenByDescending(a => a.Id).ToListAsync());

    public async Task<IActionResult> Report() =>
        View(await db.Applications.AsNoTracking().OrderByDescending(a => a.Spent).ToListAsync());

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
