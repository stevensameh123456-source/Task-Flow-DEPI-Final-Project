using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Identity;
using TaskFlow.Data.Entities;

namespace TaskFlow.Web.Controllers;

/// <summary>System-wide administration. Access is restricted to the ASP.NET Identity SuperAdmin role.</summary>
[Authorize(Roles = "SuperAdmin")]
[Route("admin")]
public class AdminController : AppController
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AdminController(AppDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewBag.Users = await _db.Users.CountAsync();
        ViewBag.ActiveUsers = await _db.Users.CountAsync(u => u.IsActive);
        ViewBag.Workspaces = await _db.Workspaces.CountAsync();
        ViewBag.Projects = await _db.Projects.CountAsync(p => !p.IsArchived);
        ViewBag.Tasks = await _db.TaskItems.CountAsync(t => !t.IsArchived);
        ViewBag.RecentUsers = await _db.Users.OrderByDescending(u => u.CreatedAt).Take(8).ToListAsync();
        ViewBag.Settings = await _db.SystemSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value);
        return View();
    }

    [HttpGet("users")]
    public async Task<IActionResult> UsersList(string? q)
    {
        var query = _db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(u => u.FullName.Contains(q) || (u.Email ?? "").Contains(q));
        ViewBag.Query = q;
        ViewBag.HrUserIds = (await _users.GetUsersInRoleAsync("HR")).Select(u => u.Id).ToHashSet();
        ViewBag.SuperAdminIds = (await _users.GetUsersInRoleAsync("SuperAdmin")).Select(u => u.Id).ToHashSet();
        return View(await query.OrderBy(u => u.FullName).Take(250).ToListAsync());
    }

    [HttpPost("users/{id}/toggle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == UserId) { Info("You cannot deactivate your own account."); return RedirectToAction(nameof(UsersList)); }
        user.IsActive = !user.IsActive;
        await _users.UpdateAsync(user);
        Success(user.IsActive ? "User account activated." : "User account deactivated.");
        return RedirectToAction(nameof(UsersList));
    }

    [HttpPost("users/{id}/job-role")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetJobRole(string id, JobRole jobRole)
    {
        if (!Enum.IsDefined(jobRole) || jobRole == JobRole.SystemAdministrator)
        {
            Info("Choose a valid job role.");
            return RedirectToAction(nameof(UsersList));
        }

        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == UserId)
        {
            Info("You cannot change your own job role. Ask another Super Admin to do it.");
            return RedirectToAction(nameof(UsersList));
        }
        user.JobRole = jobRole;
        var result = await _users.UpdateAsync(user);
        if (result.Succeeded)
        {
            if (jobRole == JobRole.HR && !await _users.IsInRoleAsync(user, "HR"))
                result = await _users.AddToRoleAsync(user, "HR");
            else if (jobRole != JobRole.HR && await _users.IsInRoleAsync(user, "HR"))
                result = await _users.RemoveFromRoleAsync(user, "HR");
        }
        if (!result.Succeeded)
        {
            Info(string.Join(" ", result.Errors.Select(e => e.Description)));
            return RedirectToAction(nameof(UsersList));
        }
        Success($"Job role updated for {user.FullName}.");
        return RedirectToAction(nameof(UsersList));
    }

    // HR is a separate Identity access role. A job title alone never grants HR access.
    [HttpPost("users/{id}/hr-access")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetHrAccess(string id, bool enabled)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (user.Id == UserId || await _users.IsInRoleAsync(user, "SuperAdmin"))
        {
            Info("Super Admin accounts cannot be changed from this screen.");
            return RedirectToAction(nameof(UsersList));
        }

        var isHr = await _users.IsInRoleAsync(user, "HR");
        IdentityResult result = IdentityResult.Success;

        if (enabled && !isHr)
            result = await _users.AddToRoleAsync(user, "HR");
        else if (!enabled && isHr)
            result = await _users.RemoveFromRoleAsync(user, "HR");

        if (!result.Succeeded)
        {
            Info(string.Join(" ", result.Errors.Select(e => e.Description)));
            return RedirectToAction(nameof(UsersList));
        }

        if (enabled)
            user.JobRole = JobRole.HR;
        else if (user.JobRole == JobRole.HR)
            user.JobRole = JobRole.Employee;

        var update = await _users.UpdateAsync(user);
        if (!update.Succeeded)
        {
            Info(string.Join(" ", update.Errors.Select(e => e.Description)));
            return RedirectToAction(nameof(UsersList));
        }

        Success(enabled ? $"HR access granted to {user.FullName}." : $"HR access removed from {user.FullName}.");
        return RedirectToAction(nameof(UsersList));
    }

    [HttpGet("settings")]
    public async Task<IActionResult> Settings()
    {
        ViewBag.Settings = await _db.SystemSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value);
        return View();
    }

    [HttpPost("settings"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettings(bool allowRegistrations)
    {
        var setting = await _db.SystemSettings.FirstOrDefaultAsync(x => x.Key == "AllowRegistrations");
        if (setting == null) _db.SystemSettings.Add(new SystemSetting { Key = "AllowRegistrations", Value = allowRegistrations.ToString(), UpdatedById = UserId });
        else { setting.Value = allowRegistrations.ToString(); setting.UpdatedById = UserId; setting.UpdatedAtUtc = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
        Success("System settings saved.");
        return RedirectToAction(nameof(Settings));
    }

    [HttpGet("export/tasks.csv")]
    public async Task<IActionResult> ExportTasksCsv()
    {
        var rows = await (from task in _db.TaskItems.AsNoTracking()
                          join project in _db.Projects.AsNoTracking() on task.ProjectId equals project.Id
                          select new { project.Key, Project = project.Name, task.Id, task.Title, task.Status, task.AssigneeId, task.CreatedAt, task.DueDate, task.IsArchived }).ToListAsync();
        static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder("Project Key,Project,Task ID,Task,Status,Assignee ID,Created At,Due Date,Archived\r\n");
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", Csv(row.Key), Csv(row.Project), row.Id, Csv(row.Title), Csv(row.Status.ToString()), Csv(row.AssigneeId), Csv(row.CreatedAt.ToString("O")), Csv(row.DueDate?.ToString("O")), row.IsArchived));
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"taskflow-tasks-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        var data = new
        {
            exportedAtUtc = DateTime.UtcNow,
            users = await _db.Users.AsNoTracking().Select(u => new { u.Id, u.FullName, u.Email, u.IsActive, u.CreatedAt, u.JobRole }).ToListAsync(),
            workspaces = await _db.Workspaces.AsNoTracking().ToListAsync(),
            workspaceMembers = await _db.WorkspaceMembers.AsNoTracking().ToListAsync(),
            teams = await _db.Teams.AsNoTracking().ToListAsync(),
            teamMembers = await _db.TeamMembers.AsNoTracking().ToListAsync(),
            invitations = await _db.Invitations.AsNoTracking().ToListAsync(),
            projects = await _db.Projects.AsNoTracking().ToListAsync(),
            boards = await _db.Boards.AsNoTracking().ToListAsync(),
            columns = await _db.Columns.AsNoTracking().ToListAsync(),
            tasks = await _db.TaskItems.AsNoTracking().ToListAsync(),
            comments = await _db.Comments.AsNoTracking().ToListAsync(),
            attachments = await _db.Attachments.AsNoTracking().ToListAsync(),
            timeEntries = await _db.TimeEntries.AsNoTracking().ToListAsync(),
            notifications = await _db.Notifications.AsNoTracking().ToListAsync(),
            activityLogs = await _db.ActivityLogs.AsNoTracking().ToListAsync(),
            taskTemplates = await _db.TaskTemplates.AsNoTracking().ToListAsync(),
            savedTaskFilters = await _db.SavedTaskFilters.AsNoTracking().ToListAsync(),
            systemSettings = await _db.SystemSettings.AsNoTracking().ToListAsync()
        };
        var json = System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        return File(Encoding.UTF8.GetBytes(json), "application/json", $"taskflow-backup-{DateTime.UtcNow:yyyyMMdd-HHmm}.json");
    }
}
