namespace TaskFlow.Web.Controllers;

public class CommentsController : AppController
{
    private readonly ICommentService _comments;

    public CommentsController(ICommentService comments) => _comments = comments;

    [HttpPost]
    public async Task<IActionResult> Add(int taskId, CreateCommentDto dto)
    {
        await _comments.AddAsync(taskId, UserId, dto);
        return ToTask(taskId);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int taskId, int commentId, UpdateCommentDto dto)
    {
        await _comments.EditAsync(commentId, UserId, dto);
        Success("Comment updated.");
        return ToTask(taskId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int taskId, int commentId)
    {
        await _comments.DeleteAsync(commentId, UserId);
        Success("Comment deleted.");
        return ToTask(taskId);
    }

    private IActionResult ToTask(int taskId) => RedirectToAction("Details", "Tasks", new { id = taskId }, "comments");
}
