using System.Text;
namespace TaskFlow.Web.Controllers;

public class TimeController : AppController
{
    private readonly ITimeTrackingService _time;
    private readonly ITaskService _tasks;
    private readonly UserOverviewService _overview;

    public TimeController(ITimeTrackingService time, ITaskService tasks, UserOverviewService overview)
    {
        _time = time;
        _tasks = tasks;
        _overview = overview;
    }

    /// <summary>My timer, my open tasks (to start a timer) and the timesheet of a project.</summary>
    public async Task<IActionResult> Index(int? projectId, DateTime? from, DateTime? to)
    {
        var projects = await _overview.ProjectsWithTasksAsync(UserId);
        var running = await _time.GetRunningAsync(UserId);

        TaskResponseDto? runningTask = null;
        if (running != null)
        {
            try { runningTask = await _tasks.GetAsync(running.TaskItemId, UserId); }
            catch (Exception ex) when (ex is NotFoundException or UnauthorizedOperationException) { }
        }

        var selected = projects.FirstOrDefault(p => p.Project.Id == projectId) ?? projects.FirstOrDefault();
        var fromDay = (from ?? DateTime.UtcNow.Date.AddDays(-6)).Date;
        var toDay = (to ?? DateTime.UtcNow.Date).Date;

        return View(new TimeIndexVM
        {
            Running = running,
            RunningTask = runningTask,
            Projects = projects,
            Selected = selected,
            From = fromDay,
            To = toDay,
            MyOpenTasks = projects
                .SelectMany(p => p.Tasks.Where(t => t.AssigneeId == UserId && t.Status != WorkStatus.Done).Select(t => new MyTaskRow(t, p.Project, p.Workspace)))
                .ToList(),
            Sheet = selected == null ? new List<TimesheetEntryDto>() : await _time.GetTimesheetAsync(selected.Project.Id, UserId, fromDay, toDay)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Export(int projectId, DateTime? from, DateTime? to)
    {
        // GetAsync performs the same workspace/project access check used by the timesheet page.
        await _tasks.GetByProjectAsync(projectId, UserId);
        var fromDay = (from ?? DateTime.UtcNow.Date.AddDays(-6)).Date;
        var toDay = (to ?? DateTime.UtcNow.Date).Date;
        if (toDay < fromDay || (toDay - fromDay).TotalDays > 366)
            return BadRequest("Choose a valid date range of at most one year.");
        var rows = await _time.GetTimesheetAsync(projectId, UserId, fromDay, toDay);
        static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var csv = new StringBuilder("Date,User,Task ID,Task,Minutes,Note\r\n");
        foreach (var row in rows)
            csv.AppendLine(string.Join(",", Csv(row.Date.ToString("yyyy-MM-dd")), Csv(row.UserName), row.TaskId, Csv(row.TaskTitle), row.Minutes, Csv(row.Note)));
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"taskflow-timesheet-{projectId}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpPost]
    public async Task<IActionResult> Start(int taskId, string? returnUrl)
    {
        var result = await _time.StartTimerAsync(UserId, new StartTimeEntryDto { TaskId = taskId });
        Success("Timer started.");
        if (result.Stopped != null) Info($"Your previous timer was stopped ({TaskFlow.Web.Infrastructure.UserExtensions.Minutes(result.Stopped.Minutes)} logged).");
        return Back(returnUrl, nameof(Index), "Time");
    }

    [HttpPost]
    public async Task<IActionResult> Stop(string? returnUrl)
    {
        var stopped = await _time.StopTimerAsync(UserId);
        Success(stopped == null ? "No timer was running." : $"Timer stopped: {TaskFlow.Web.Infrastructure.UserExtensions.Minutes(stopped.Minutes)} logged.");
        return Back(returnUrl, nameof(Index), "Time");
    }

    [HttpPost]
    public async Task<IActionResult> AddManual(AddManualTimeEntryDto dto, string? returnUrl)
    {
        await _time.AddManualEntryAsync(UserId, dto);
        Success("Time entry added.");
        return Back(returnUrl, nameof(Index), "Time");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int entryId, string? returnUrl)
    {
        await _time.DeleteEntryAsync(entryId, UserId);
        Success("Time entry deleted.");
        return Back(returnUrl, nameof(Index), "Time");
    }
}
