namespace TaskFlow.Web.Controllers;

/// <summary>HTTP adapter for the single Team Leader approval gate.</summary>
public class TaskApprovalsController : AppController
{
    private readonly ITaskApprovalService _approvals;

    public TaskApprovalsController(ITaskApprovalService approvals) => _approvals = approvals;

    [HttpPost]
    public async Task<IActionResult> DecideReview(int id, bool accept, string? feedback)
    {
        await _approvals.DecideAsync(id, UserId, accept, feedback);
        Success(accept ? "Task approved and moved to Done." : "Changes requested. The task returned to In Progress.");
        return RedirectToAction("Details", "Tasks", new { id });
    }
}
