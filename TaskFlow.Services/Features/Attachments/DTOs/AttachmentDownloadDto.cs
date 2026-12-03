namespace TaskFlow.Services.Features.Attachments.DTOs;

/// <summary>A file ready to be sent to the browser.</summary>
public class AttachmentDownloadDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
}
