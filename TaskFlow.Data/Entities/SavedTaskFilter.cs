namespace TaskFlow.Data.Entities;

public class SavedTaskFilter
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Query { get; set; }
    public WorkStatus? Status { get; set; }
    public bool OnlyMine { get; set; }
    public bool OverdueOnly { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
