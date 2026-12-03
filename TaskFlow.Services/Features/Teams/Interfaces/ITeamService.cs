using TaskFlow.Services.Features.Teams.DTOs;

namespace TaskFlow.Services.Features.Teams.Interfaces;

public interface ITeamService
{
    Task<TeamResponseDto> CreateAsync(int workspaceId, string userId, CreateTeamDto dto);
    Task<List<TeamResponseDto>> GetByWorkspaceAsync(int workspaceId, string userId);
    /// <summary>Adds a person to the team. The person must already be a member of the workspace.</summary>
    Task<TeamResponseDto> AddMemberAsync(int teamId, string userId, AddTeamMemberDto dto);
    Task RemoveMemberAsync(int teamId, string userId, string memberUserId);
    Task SetLeadAsync(int teamId, string userId, string memberUserId, bool isLead);
    Task DeleteAsync(int teamId, string userId);
}
