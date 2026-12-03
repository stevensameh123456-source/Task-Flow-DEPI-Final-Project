using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Attachments.DTOs;

namespace TaskFlow.Services.Features.Attachments.Mappers;

public static class AttachmentMapper
{
    /// <summary>The stored name is NOT part of the answer: it is an internal detail of the file storage.</summary>
    public static AttachmentResponseDto ToDto(Attachment a) => new()
    {
        Id = a.Id, TaskItemId = a.TaskItemId, UploadedById = a.UploadedById, FileName = a.FileName,
        ContentType = a.ContentType, SizeBytes = a.SizeBytes, UploadedAt = a.UploadedAt
    };
}
