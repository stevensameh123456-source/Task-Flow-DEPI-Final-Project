using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Workspaces.DTOs;

/// <summary>Adds a person who already has an account (no e-mail invitation).</summary>
public class AddWorkspaceMemberDto
{
    public string UserId { get; set; } = "";
    public WorkspaceRole Role { get; set; } = WorkspaceRole.Member;
}
