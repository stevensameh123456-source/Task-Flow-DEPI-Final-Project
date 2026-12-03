namespace TaskFlow.Data.Entities;

public class Team
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<TeamMember> Members { get; set; } = new();
}

public class TeamMember
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public bool IsLead { get; set; }
}
