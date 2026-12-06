using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;

namespace TaskFlow.Web.Controllers;

public class SavedFiltersController : AppController
{
    private readonly AppDbContext _db;
    public SavedFiltersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _db.SavedTaskFilters.AsNoTracking()
        .Where(x => x.UserId == UserId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? query, WorkStatus? status, bool onlyMine, bool overdueOnly)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80 || (query?.Length ?? 0) > 300)
        { Info("Enter a filter name (up to 80 characters) and a search text up to 300 characters."); return RedirectToAction(nameof(Index)); }
        if (status.HasValue && !Enum.IsDefined(status.Value)) status = null;
        _db.SavedTaskFilters.Add(new SavedTaskFilter { UserId = UserId, Name = name.Trim(), Query = query?.Trim(),
            Status = status, OnlyMine = onlyMine, OverdueOnly = overdueOnly });
        await _db.SaveChangesAsync();
        Success("Filter saved."); return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.SavedTaskFilters.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (item == null) return NotFound();
        _db.SavedTaskFilters.Remove(item); await _db.SaveChangesAsync();
        Success("Saved filter deleted."); return RedirectToAction(nameof(Index));
    }
}
