using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Teams.DTOs;

namespace TaskFlow.Services.Features.Teams.Mappers;

public static class TeamMapper
{
    public static TeamResponseDto ToDto(Team team, IReadOnlyDictionary<string, string> names) => new()
    {
        Id = team.Id,
        WorkspaceId = team.WorkspaceId,
        Name = team.Name,
        Description = team.Description,
        Members = team.Members.Select(m => new TeamMemberDto
        {
            UserId = m.UserId,
            FullName = names.TryGetValue(m.UserId, out var name) ? name : m.UserId,
            IsLead = m.IsLead
        }).ToList()
    };
}
