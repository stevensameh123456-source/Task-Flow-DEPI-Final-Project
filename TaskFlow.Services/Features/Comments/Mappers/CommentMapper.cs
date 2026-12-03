using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Comments.DTOs;

namespace TaskFlow.Services.Features.Comments.Mappers;

public static class CommentMapper
{
    public static CommentResponseDto ToDto(Comment c, IReadOnlyDictionary<string, string> names) => new()
    {
        Id = c.Id, TaskItemId = c.TaskItemId, ParentCommentId = c.ParentCommentId, AuthorId = c.AuthorId,
        AuthorName = names.TryGetValue(c.AuthorId, out var name) ? name : c.AuthorId,
        Text = c.Text, CreatedAt = c.CreatedAt, EditedAt = c.EditedAt
    };
}
