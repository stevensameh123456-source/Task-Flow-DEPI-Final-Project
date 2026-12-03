using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Permissions.DTOs;

/// <summary>The answer to "may this person do that?" (the UI uses it to show or hide a button).</summary>
public class PermissionResultDto
{
    public bool Allowed { get; set; }
    public string? Reason { get; set; }
    public WorkspaceRole? Role { get; set; }
}
