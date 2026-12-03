namespace TaskFlow.Data.Entities;

public class Project
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Short unique code inside the workspace, e.g. "WEB".</summary>
    public string Key { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProjectTemplate Template { get; set; }
    public bool IsArchived { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Board> Boards { get; set; } = new();
}

public class Board
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public List<Column> Columns { get; set; } = new();
}

public class Column
{
    public int Id { get; set; }
    public int BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    /// <summary>Optional work-in-progress cap; null means unlimited.</summary>
    public int? WipLimit { get; set; }
}
