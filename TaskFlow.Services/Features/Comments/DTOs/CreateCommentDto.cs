namespace TaskFlow.Services.Features.Comments.DTOs;

public class CreateCommentDto
{
    public string Text { get; set; } = "";
    public int? ParentCommentId { get; set; }
}
