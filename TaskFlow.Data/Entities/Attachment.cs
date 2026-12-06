namespace TaskFlow.Data.Entities;

public class Attachment
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public string UploadedById { get; set; } = string.Empty;
    /// <summary>The name the user sees (cleaned).</summary>
    public string FileName { get; set; } = string.Empty;
    /// <summary>The random name of the file inside the storage (never the user's name).</summary>
    public string StoredName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
