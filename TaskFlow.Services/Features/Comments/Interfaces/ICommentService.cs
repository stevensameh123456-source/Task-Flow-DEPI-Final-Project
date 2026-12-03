using TaskFlow.Services.Features.Comments.DTOs;

namespace TaskFlow.Services.Features.Comments.Interfaces;

public interface ICommentService
{
    Task<CommentResponseDto> AddAsync(int taskId, string userId, CreateCommentDto dto);
    /// <summary>Only the author can edit his comment.</summary>
    Task<CommentResponseDto> EditAsync(int commentId, string userId, UpdateCommentDto dto);
    /// <summary>The author, or an Admin / Owner, can delete.</summary>
    Task DeleteAsync(int commentId, string userId);
    Task<List<CommentResponseDto>> GetForTaskAsync(int taskId, string userId);
}
