using TaskFlow.Data;
using TaskFlow.Services.Common.Abstractions;

namespace TaskFlow.Web.Controllers;

public class GanttController : AppController
{
    private readonly IProjectService _projects;
    private readonly ITaskService _tasks;
    private readonly IUserDirectory _users;
    public GanttController(IProjectService projects, ITaskService tasks, IUserDirectory users)
    {
        _projects = projects;
        _tasks = tasks;
        _users = users;
    }

    [HttpPost]
    public async Task<IActionResult> Reschedule(int taskId, DateTime start, DateTime end)
    {
        await _tasks.UpdateScheduleAsync(taskId, UserId, start, end);
        return Json(new { ok = true });
    }

    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var project = await _projects.GetAsync(id, UserId);
        var tasks = (await _tasks.GetByProjectAsync(id, UserId)).Where(t => !t.IsArchived).ToList();
        var today = DateTime.UtcNow.Date;
        var start = tasks.Count == 0 ? today : tasks.Min(t => (t.StartDate ?? t.CreatedAt).Date);
        var end = tasks.Count == 0 ? today.AddDays(14) : tasks.Max(t => (t.DueDate ?? (t.StartDate ?? t.CreatedAt).AddDays(1)).Date);
        if (end <= start) end = start.AddDays(1);
        var span = Math.Max(1, (end - start).TotalDays);
        var assigneeNames = await _users.NamesAsync(tasks
            .Where(t => !string.IsNullOrWhiteSpace(t.AssigneeId))
            .Select(t => t.AssigneeId!));
        var rows = tasks.Select(t =>
        {
            var s = t.StartDate?.Date ?? t.CreatedAt.Date;
            var e = t.DueDate?.Date ?? s.AddDays(1);
            if (e <= s) e = s.AddDays(1);
            var left = Math.Clamp((s - start).TotalDays / span * 100d, 0, 99);
            var right = Math.Clamp((e - start).TotalDays / span * 100d, left + 1, 100);
            return new GanttRowVM
            {
                Task = t,
                Left = left,
                Width = Math.Max(1, right - left),
                AssigneeName = !string.IsNullOrWhiteSpace(t.AssigneeId) && assigneeNames.TryGetValue(t.AssigneeId, out var name)
                    ? name
                    : "Unassigned"
            };
        }).ToList();
        return View(new GanttVM { Project = project, Start = start, End = end,
            Ticks = Enumerable.Range(0, Math.Min(15, (int)Math.Ceiling(span) + 1)).Select(i => start.AddDays(i)).ToList(), Rows = rows });
    }
}
