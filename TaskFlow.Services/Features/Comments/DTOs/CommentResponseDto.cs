namespace TaskFlow.Services.Features.Comments.DTOs;

public class CommentResponseDto
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public int? ParentCommentId { get; set; }
    public string AuthorId { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }
}
