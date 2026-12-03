using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Identity;

namespace TaskFlow.Web.Controllers;

[Authorize(Roles = "HR,SuperAdmin")]
[Route("hr")]
public class HRController : AppController
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public HRController(AppDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewBag.EmployeeCount = await _db.Users.CountAsync(u => u.IsActive && u.JobRole != TaskFlow.Data.Entities.JobRole.SystemAdministrator);
        ViewBag.HrCount = (await _users.GetUsersInRoleAsync("HR")).Count;
        ViewBag.TeamCount = await _db.Teams.CountAsync();
        ViewBag.OpenTasks = await _db.TaskItems.CountAsync(t => !t.IsArchived && t.Status != TaskFlow.Data.Entities.WorkStatus.Done);
        ViewBag.CompletedTasks = await _db.TaskItems.CountAsync(t => !t.IsArchived && t.Status == TaskFlow.Data.Entities.WorkStatus.Done);
        ViewBag.RecentEmployees = await _db.Users.AsNoTracking()
            .Where(u => u.IsActive && u.JobRole != TaskFlow.Data.Entities.JobRole.SystemAdministrator)
            .OrderByDescending(u => u.CreatedAt).Take(6).ToListAsync();
        return View();
    }

    [HttpGet("employees")]
    public async Task<IActionResult> Employees(string? q, string? status)
    {
        var query = _db.Users.AsNoTracking()
            .Where(u => u.JobRole != TaskFlow.Data.Entities.JobRole.SystemAdministrator);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(u => u.FullName.Contains(q) || (u.Email ?? "").Contains(q));
        if (status == "active") query = query.Where(u => u.IsActive);
        if (status == "inactive") query = query.Where(u => !u.IsActive);

        ViewBag.Query = q;
        ViewBag.Status = status;
        return View(await query.OrderBy(u => u.FullName).Take(500).ToListAsync());
    }

    [HttpGet("performance")]
    public async Task<IActionResult> Performance()
    {
        var users = await _db.Users.AsNoTracking()
            .Where(u => u.IsActive && u.JobRole != TaskFlow.Data.Entities.JobRole.SystemAdministrator)
            .OrderBy(u => u.FullName).ToListAsync();
        var tasks = await _db.TaskItems.AsNoTracking().Where(t => !t.IsArchived && t.AssigneeId != null).ToListAsync();
        var times = await _db.TimeEntries.AsNoTracking().ToListAsync();
        var today = DateTime.UtcNow.Date;

        ViewBag.Rows = users.Select(u =>
        {
            var assigned = tasks.Where(t => t.AssigneeId == u.Id).ToList();
            return new
            {
                User = u,
                Total = assigned.Count,
                Done = assigned.Count(t => t.Status == TaskFlow.Data.Entities.WorkStatus.Done),
                Overdue = assigned.Count(t => t.Status != TaskFlow.Data.Entities.WorkStatus.Done && t.DueDate.HasValue && t.DueDate.Value.Date < today),
                Minutes = times.Where(t => t.UserId == u.Id).Sum(t => t.Minutes)
            };
        }).ToList();
        return View();
    }

    [HttpGet("time-reports")]
    public async Task<IActionResult> TimeReports(string? q)
    {
        var entries = await (from time in _db.TimeEntries.AsNoTracking()
                             join task in _db.TaskItems.AsNoTracking() on time.TaskItemId equals task.Id
                             join user in _db.Users.AsNoTracking() on time.UserId equals user.Id
                             where user.JobRole != TaskFlow.Data.Entities.JobRole.SystemAdministrator
                             select new { time.Id, time.StartedAt, time.EndedAt, time.Minutes, time.Note, TaskTitle = task.Title, Employee = user.FullName, Email = user.Email })
                            .OrderByDescending(x => x.StartedAt).Take(1000).ToListAsync();
        if (!string.IsNullOrWhiteSpace(q))
            entries = entries.Where(x => x.Employee.Contains(q) || x.TaskTitle.Contains(q) || (x.Email ?? "").Contains(q)).ToList();
        ViewBag.Query = q;
        ViewBag.TotalMinutes = entries.Sum(x => x.Minutes);
        return View(entries);
    }
}
