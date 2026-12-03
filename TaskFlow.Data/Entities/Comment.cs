namespace TaskFlow.Data.Entities;

public class Comment
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public int? ParentCommentId { get; set; }
    public string AuthorId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EditedAt { get; set; }
}
