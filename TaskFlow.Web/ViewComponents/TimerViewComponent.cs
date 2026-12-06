using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.Web.ViewComponents;

/// <summary>The running timer of the user, shown in the top bar on every page.</summary>
public class TimerViewComponent : ViewComponent
{
    private readonly ITimeTrackingService _time;
    private readonly ITaskService _tasks;

    public TimerViewComponent(ITimeTrackingService time, ITaskService tasks)
    {
        _time = time;
        _tasks = tasks;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.UserId();
        if (string.IsNullOrEmpty(userId)) return Content(string.Empty);

        var running = await _time.GetRunningAsync(userId);
        if (running == null) return Content(string.Empty);

        var title = "Task";
        try { title = (await _tasks.GetAsync(running.TaskItemId, userId)).Title; }
        catch (Exception ex) when (ex is NotFoundException or UnauthorizedOperationException) { }

        return View(new TimerPillVM
        {
            TaskId = running.TaskItemId,
            Title = title,
            StartedAtUtc = DateTime.SpecifyKind(running.StartedAt, DateTimeKind.Utc)
        });
    }
}
