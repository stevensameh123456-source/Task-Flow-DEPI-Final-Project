using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Workspaces.DTOs;

public class ChangeMemberRoleDto
{
    public string UserId { get; set; } = "";
    public WorkspaceRole Role { get; set; } = WorkspaceRole.Member;
}
