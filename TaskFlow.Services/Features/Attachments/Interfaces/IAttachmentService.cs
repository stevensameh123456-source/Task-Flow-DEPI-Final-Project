using TaskFlow.Services.Features.Attachments.DTOs;

namespace TaskFlow.Services.Features.Attachments.Interfaces;

public interface IAttachmentService
{
    /// <summary>Rules: not empty, up to 10 MB, an allowed extension, at most 20 files per task.</summary>
    Task<AttachmentResponseDto> UploadAsync(int taskId, string userId, UploadAttachmentDto dto);
    Task<AttachmentDownloadDto> DownloadAsync(int attachmentId, string userId);
    /// <summary>The uploader, or an Admin / Owner, can delete.</summary>
    Task DeleteAsync(int attachmentId, string userId);
    Task<List<AttachmentResponseDto>> GetForTaskAsync(int taskId, string userId);
}
