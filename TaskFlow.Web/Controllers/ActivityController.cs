using Microsoft.EntityFrameworkCore;
using System.Text;
using TaskFlow.Data.Context;

namespace TaskFlow.Web.Controllers;

public class ActivityController : AppController
{
    private readonly AppDbContext _db;
    private readonly UserOverviewService _overview;
    public ActivityController(AppDbContext db, UserOverviewService overview) { _db = db; _overview = overview; }

    [HttpGet]
    public async Task<IActionResult> Index(int? workspaceId, string? actionName, string? userQuery, int? entityId, int page = 1)
    {
        var workspaces = await _overview.WorkspacesAsync(UserId);
        var allowedIds = workspaces.Select(w => w.Id).ToList();
        if (workspaceId.HasValue && !allowedIds.Contains(workspaceId.Value)) return Forbid();
        var query = _db.ActivityLogs.AsNoTracking().Where(x => x.WorkspaceId.HasValue && allowedIds.Contains(x.WorkspaceId.Value));
        if (workspaceId.HasValue) query = query.Where(x => x.WorkspaceId == workspaceId.Value);
        if (!string.IsNullOrWhiteSpace(actionName)) query = query.Where(x => x.Action.Contains(actionName));
        if (entityId.HasValue) query = query.Where(x => x.EntityId == entityId.Value);
        if (!string.IsNullOrWhiteSpace(userQuery))
            query = query.Where(x => _db.Users.Any(u => u.Id == x.UserId && (u.FullName.Contains(userQuery) || (u.Email ?? "").Contains(userQuery))));
        var total = await query.CountAsync();
        var rows = await (from log in query orderby log.CreatedAtUtc descending
                          join user in _db.Users.AsNoTracking() on log.UserId equals user.Id into users
                          from user in users.DefaultIfEmpty()
                          select new ActivityRowVM { Id = log.Id, UserName = user == null ? "Deleted user" : user.FullName,
                              Action = log.Action, EntityType = log.EntityType, EntityId = log.EntityId,
                              Details = log.Details, CreatedAtUtc = log.CreatedAtUtc, WorkspaceId = log.WorkspaceId })
                          .Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync();
        return View(new ActivityIndexVM { Rows = rows, Workspaces = workspaces, WorkspaceId = workspaceId,
            ActionName = actionName, UserQuery = userQuery, EntityId = entityId,
            Page = Math.Max(1, page), TotalPages = Math.Max(1, (int)Math.Ceiling(total / 50d)) });
    }

    [HttpGet]
    public async Task<IActionResult> Export(int? workspaceId, string? actionName, string? userQuery, int? entityId)
    {
        var allowedIds = (await _overview.WorkspacesAsync(UserId)).Select(w => w.Id).ToList();
        if (workspaceId.HasValue && !allowedIds.Contains(workspaceId.Value)) return Forbid();
        var query = _db.ActivityLogs.AsNoTracking().Where(x => x.WorkspaceId.HasValue && allowedIds.Contains(x.WorkspaceId.Value));
        if (workspaceId.HasValue) query = query.Where(x => x.WorkspaceId == workspaceId.Value);
        if (!string.IsNullOrWhiteSpace(actionName)) query = query.Where(x => x.Action.Contains(actionName));
        if (entityId.HasValue) query = query.Where(x => x.EntityId == entityId.Value);
        if (!string.IsNullOrWhiteSpace(userQuery))
            query = query.Where(x => _db.Users.Any(u => u.Id == x.UserId && (u.FullName.Contains(userQuery) || (u.Email ?? "").Contains(userQuery))));
        var rows = await (from log in query orderby log.CreatedAtUtc descending
                          join user in _db.Users.AsNoTracking() on log.UserId equals user.Id into users
                          from user in users.DefaultIfEmpty()
                          select new { User = user == null ? "Deleted user" : user.FullName, log.Action, log.EntityType, log.EntityId, log.Details, log.CreatedAtUtc })
                          .Take(10000).ToListAsync();
        static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        var csv = new StringBuilder("When UTC,User,Action,Entity,Entity ID,Details\r\n");
        foreach (var row in rows) csv.AppendLine(string.Join(",", Csv(row.CreatedAtUtc.ToString("O")), Csv(row.User), Csv(row.Action), Csv(row.EntityType), row.EntityId?.ToString() ?? "", Csv(row.Details)));
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"taskflow-activity-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

}
