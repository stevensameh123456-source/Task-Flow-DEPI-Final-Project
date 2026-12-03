namespace TaskFlow.Services.Features.Attachments.DTOs;

public class AttachmentResponseDto
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public string UploadedById { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}
