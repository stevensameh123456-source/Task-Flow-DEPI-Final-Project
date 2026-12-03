using System.Diagnostics;
using TaskFlow.Web.Models;

namespace TaskFlow.Web.Controllers;

public class HomeController : AppController
{
    private readonly UserOverviewService _overview;
    private readonly INotificationService _notifications;

    public HomeController(UserOverviewService overview, INotificationService notifications)
    {
        _overview = overview;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _overview.ProjectsWithTasksAsync(UserId);
        var today = DateTime.UtcNow.Date;
        var mine = projects
            .SelectMany(p => p.Tasks.Where(t => t.AssigneeId == UserId).Select(t => new MyTaskRow(t, p.Project, p.Workspace)))
            .ToList();
        var open = mine.Where(r => r.Task.Status != WorkStatus.Done).ToList();

        var vm = new DashboardVM
        {
            FirstName = User.FullName().Split(' ')[0],
            WorkspacesCount = (await _overview.WorkspacesAsync(UserId)).Count,
            ProjectsCount = projects.Count,
            MyTotal = mine.Count,
            MyOpen = open.Count,
            MyDone = mine.Count - open.Count,
            MyOverdue = open.Count(r => r.Task.DueDate != null && r.Task.DueDate.Value.Date < today),
            MyByStatus = Enum.GetValues<WorkStatus>().ToDictionary(s => s, s => mine.Count(r => r.Task.Status == s)),
            Upcoming = open.Where(r => r.Task.DueDate != null).OrderBy(r => r.Task.DueDate).Take(5).ToList(),
            Recent = (await _notifications.GetForUserAsync(UserId)).Take(5).ToList(),
            Projects = projects.OrderByDescending(p => p.Project.CreatedAt).Take(6).ToList()
        };
        return View(vm);
    }

    /// <summary>The friendly page for "not found" / "not allowed" (the exception filter redirects here).</summary>
    public IActionResult Oops()
    {
        ViewBag.Status = TempData["ProblemStatus"] ?? 404;
        ViewBag.Message = TempData["ProblemMessage"] ?? "The page you are looking for does not exist.";
        return View();
    }

    [AllowAnonymous, ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
