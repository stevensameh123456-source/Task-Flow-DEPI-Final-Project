namespace TaskFlow.Web.Controllers;

public class AttachmentsController : AppController
{
    private readonly IAttachmentService _attachments;

    public AttachmentsController(IAttachmentService attachments) => _attachments = attachments;

    [HttpPost, RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int taskId, IFormFile? file)
    {
        if (file == null || file.Length == 0) throw new BusinessRuleException("Choose a file to upload.");
        await using var stream = file.OpenReadStream();
        await _attachments.UploadAsync(taskId, UserId, new UploadAttachmentDto { FileName = file.FileName, Content = stream, Size = file.Length });
        Success("File uploaded.");
        return RedirectToAction("Details", "Tasks", new { id = taskId }, "files");
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var file = await _attachments.DownloadAsync(id, UserId);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, int taskId)
    {
        await _attachments.DeleteAsync(id, UserId);
        Success("File deleted.");
        return RedirectToAction("Details", "Tasks", new { id = taskId }, "files");
    }
}
