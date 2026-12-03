using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Comments.DTOs;
using TaskFlow.Services.Features.Comments.Interfaces;
using TaskFlow.Services.Features.Comments.Mappers;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Tasks.Services;

namespace TaskFlow.Services.Features.Comments.Services;

public class CommentService : ICommentService
{
    public const int MaxLength = 2000;

    private readonly IUnitOfWork _uow;
    private readonly TaskAccess _access;
    private readonly IUserDirectory _users;
    private readonly IClock _clock;
    private readonly ITaskChangeNotifier _notifier;
    private readonly IAuditLogger _audit;
    private readonly IValidator<CreateCommentDto> _createValidator;
    private readonly IValidator<UpdateCommentDto> _updateValidator;

    public CommentService(IUnitOfWork uow, TaskAccess access, IUserDirectory users, IClock clock, ITaskChangeNotifier notifier, IAuditLogger audit,
                          IValidator<CreateCommentDto> createValidator, IValidator<UpdateCommentDto> updateValidator)
    {
        _uow = uow;
        _access = access;
        _users = users;
        _clock = clock;
        _notifier = notifier;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<CommentResponseDto> AddAsync(int taskId, string userId, CreateCommentDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks); // a Viewer cannot comment
        if (task.IsArchived) throw new BusinessRuleException("You cannot comment on an archived task.");
        await _createValidator.EnsureValidAsync(dto);

        if (dto.ParentCommentId is int parentId)
        {
            var parent = await _uow.Comments.GetByIdAsync(parentId);
            if (parent == null || parent.TaskItemId != taskId)
                throw new BusinessRuleException("A reply must reference a comment on the same task.");
            if (parent.ParentCommentId != null)
                throw new BusinessRuleException("Replies can only be one level deep.");
        }
        var comment = new Comment { TaskItemId = taskId, ParentCommentId = dto.ParentCommentId, AuthorId = userId, Text = dto.Text.Trim(), CreatedAt = _clock.UtcNow };
        await _uow.Comments.AddAsync(comment);
        await _uow.SaveChangesAsync();

        await _audit.LogAsync(userId, "CommentAdded", nameof(Comment), comment.Id, $"Task #{taskId}", workspaceId);
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, taskId, "CommentAdded", userId, null));
        return await ToResponseAsync(comment);
    }

    public async Task<CommentResponseDto> EditAsync(int commentId, string userId, UpdateCommentDto dto)
    {
        var comment = await _uow.Comments.GetByIdAsync(commentId) ?? throw new NotFoundException("Comment not found.");
        var (_, workspaceId, _) = await _access.RequireAsync(comment.TaskItemId, userId, Permission.EditTasks);
        if (comment.AuthorId != userId) throw new UnauthorizedOperationException("You can only edit your own comments.");
        await _updateValidator.EnsureValidAsync(dto);

        comment.Text = dto.Text.Trim();
        comment.EditedAt = _clock.UtcNow;
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "CommentEdited", nameof(Comment), comment.Id, $"Task #{comment.TaskItemId}", workspaceId);
        return await ToResponseAsync(comment);
    }

    public async Task DeleteAsync(int commentId, string userId)
    {
        var comment = await _uow.Comments.GetByIdAsync(commentId) ?? throw new NotFoundException("Comment not found.");
        var (_, workspaceId, member) = await _access.RequireAsync(comment.TaskItemId, userId, Permission.EditTasks);

        if (comment.AuthorId != userId && member.Role < WorkspaceRole.Admin)
            throw new UnauthorizedOperationException("Only the author, an Admin or the Owner can delete a comment.");

        _uow.Comments.Remove(comment);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "CommentDeleted", nameof(Comment), comment.Id, $"Task #{comment.TaskItemId}", workspaceId);
    }

    public async Task<List<CommentResponseDto>> GetForTaskAsync(int taskId, string userId)
    {
        await _access.RequireAsync(taskId, userId, Permission.ViewProjects); // everybody in the workspace can read
        var comments = await _uow.Comments.GetByTaskAsync(taskId);
        var names = await _users.NamesAsync(comments.Select(c => c.AuthorId));
        return comments.Select(c => CommentMapper.ToDto(c, names)).ToList();
    }

    private async Task<CommentResponseDto> ToResponseAsync(Comment comment) =>
        CommentMapper.ToDto(comment, await _users.NamesAsync(new[] { comment.AuthorId }));
}
