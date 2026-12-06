using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Workspaces.DTOs;

namespace TaskFlow.Services.Features.Workspaces.Mappers;

public static class WorkspaceMapper
{
    public static WorkspaceResponseDto ToDto(Workspace workspace, IReadOnlyDictionary<string, string> names) => new()
    {
        Id = workspace.Id,
        Name = workspace.Name,
        Description = workspace.Description,
        OwnerId = workspace.OwnerId,
        CreatedAt = workspace.CreatedAt,
        Members = workspace.Members.Select(m => new WorkspaceMemberDto
        {
            UserId = m.UserId,
            FullName = names.TryGetValue(m.UserId, out var name) ? name : m.UserId,
            Role = m.Role,
            JoinedAt = m.JoinedAt
        }).ToList()
    };
}
