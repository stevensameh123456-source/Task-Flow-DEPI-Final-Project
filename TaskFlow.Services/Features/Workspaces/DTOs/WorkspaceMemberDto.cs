using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Workspaces.DTOs;

public class WorkspaceMemberDto
{
    public string UserId { get; set; } = "";
    public string FullName { get; set; } = "";
    public WorkspaceRole Role { get; set; }
    public DateTime JoinedAt { get; set; }
}
