namespace TaskFlow.Services.Features.Workspaces.DTOs;

public class WorkspaceResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string OwnerId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public List<WorkspaceMemberDto> Members { get; set; } = new();
}
