using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Attachments.DTOs;
using TaskFlow.Services.Features.Attachments.Interfaces;
using TaskFlow.Services.Features.Attachments.Mappers;
using TaskFlow.Services.Features.Attachments.Policies;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Tasks.Services;

namespace TaskFlow.Services.Features.Attachments.Services;

public class AttachmentService : IAttachmentService
{
    private readonly IUnitOfWork _uow;
    private readonly TaskAccess _access;
    private readonly IFileStorage _storage;
    private readonly IClock _clock;
    private readonly ITaskChangeNotifier _notifier;
    private readonly IAuditLogger _audit;
    private readonly IValidator<UploadAttachmentDto> _validator;

    public AttachmentService(IUnitOfWork uow, TaskAccess access, IFileStorage storage, IClock clock, ITaskChangeNotifier notifier, IAuditLogger audit,
                             IValidator<UploadAttachmentDto> validator)
    {
        _uow = uow;
        _access = access;
        _storage = storage;
        _clock = clock;
        _notifier = notifier;
        _audit = audit;
        _validator = validator;
    }

    public async Task<AttachmentResponseDto> UploadAsync(int taskId, string userId, UploadAttachmentDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        if (task.IsArchived) throw new BusinessRuleException("You cannot attach files to an archived task.");

        // 1) is the file acceptable? (name, type, size: the validator)
        await _validator.EnsureValidAsync(dto);
        var cleanName = AttachmentPolicy.CleanName(dto.FileName);
        var extension = Path.GetExtension(cleanName);

        // 2) is there room?
        if ((await _uow.Attachments.GetByTaskAsync(taskId)).Count >= AttachmentPolicy.MaxPerTask)
            throw new BusinessRuleException($"A task can have at most {AttachmentPolicy.MaxPerTask} attachments.");

        // 3) store the bytes under a random name, then the database row. If the row fails, remove the bytes.
        var storedName = await _storage.SaveAsync(dto.Content, extension.ToLowerInvariant());
        Attachment attachment;
        try
        {
            attachment = new Attachment
            {
                TaskItemId = taskId, UploadedById = userId, FileName = cleanName, StoredName = storedName,
                ContentType = AttachmentPolicy.ContentTypeFor(extension), SizeBytes = dto.Size, UploadedAt = _clock.UtcNow
            };
            await _uow.Attachments.AddAsync(attachment);
            await _uow.SaveChangesAsync();
        }
        catch
        {
            // Delete the physical file only when the database row was not persisted.
            await _storage.DeleteAsync(storedName);
            throw;
        }

        await _audit.LogAsync(userId, "AttachmentUploaded", nameof(Attachment), attachment.Id, $"Task #{taskId}; {cleanName}", workspaceId);
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, taskId, "AttachmentAdded", userId, cleanName));
        return AttachmentMapper.ToDto(attachment);
    }

    public async Task<AttachmentDownloadDto> DownloadAsync(int attachmentId, string userId)
    {
        var attachment = await _uow.Attachments.GetByIdAsync(attachmentId) ?? throw new NotFoundException("Attachment not found.");
        await _access.RequireAsync(attachment.TaskItemId, userId, Permission.ViewProjects);
        return new AttachmentDownloadDto
        {
            Content = await _storage.OpenReadAsync(attachment.StoredName), FileName = attachment.FileName, ContentType = attachment.ContentType
        };
    }

    public async Task DeleteAsync(int attachmentId, string userId)
    {
        var attachment = await _uow.Attachments.GetByIdAsync(attachmentId) ?? throw new NotFoundException("Attachment not found.");
        var (_, workspaceId, member) = await _access.RequireAsync(attachment.TaskItemId, userId, Permission.EditTasks);
        if (attachment.UploadedById != userId && member.Role < WorkspaceRole.Admin)
            throw new UnauthorizedOperationException("Only the person who uploaded the file, an Admin or the Owner can delete it.");

        _uow.Attachments.Remove(attachment);
        await _uow.SaveChangesAsync();
        await _storage.DeleteAsync(attachment.StoredName);
        await _audit.LogAsync(userId, "AttachmentDeleted", nameof(Attachment), attachment.Id, $"Task #{attachment.TaskItemId}; {attachment.FileName}", workspaceId);
    }

    public async Task<List<AttachmentResponseDto>> GetForTaskAsync(int taskId, string userId)
    {
        await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        return (await _uow.Attachments.GetByTaskAsync(taskId)).Select(AttachmentMapper.ToDto).ToList();
    }
}
