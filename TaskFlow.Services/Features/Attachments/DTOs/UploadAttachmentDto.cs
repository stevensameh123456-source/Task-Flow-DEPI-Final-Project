namespace TaskFlow.Services.Features.Attachments.DTOs;

/// <summary>A file to attach. Size is the number of bytes of Content.</summary>
public class UploadAttachmentDto
{
    public string FileName { get; set; } = "";
    public Stream Content { get; set; } = Stream.Null;
    public long Size { get; set; }
}
