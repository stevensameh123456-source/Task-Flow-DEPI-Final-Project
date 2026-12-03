using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Teams.DTOs;
using TaskFlow.Services.Features.Teams.Interfaces;
using TaskFlow.Services.Features.Teams.Mappers;
using TaskFlow.Services.Features.Teams.Policies;

namespace TaskFlow.Services.Features.Teams.Services;

public class TeamService : ITeamService
{
    public const int MaxTeamMembers = TeamLimits.MaxTeamMembers;

    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;
    private readonly IUserDirectory _users;
    private readonly IAuditLogger _audit;
    private readonly IValidator<CreateTeamDto> _createValidator;
    private readonly IValidator<AddTeamMemberDto> _addMemberValidator;

    public TeamService(IUnitOfWork uow, IPermissionService permissions, IUserDirectory users, IAuditLogger audit,
                       IValidator<CreateTeamDto> createValidator, IValidator<AddTeamMemberDto> addMemberValidator)
    {
        _uow = uow;
        _permissions = permissions;
        _users = users;
        _audit = audit;
        _createValidator = createValidator;
        _addMemberValidator = addMemberValidator;
    }

    public async Task<TeamResponseDto> CreateAsync(int workspaceId, string userId, CreateTeamDto dto)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.ManageTeams);
        await _createValidator.EnsureValidAsync(dto);

        var name = dto.Name.Trim();
        if (await _uow.Teams.NameExistsAsync(workspaceId, name))
            throw new BusinessRuleException($"There is already a team called \"{name}\" in this workspace.");

        var team = new Team { WorkspaceId = workspaceId, Name = name, Description = TextHelper.CleanOrNull(dto.Description) };
        await _uow.Teams.AddAsync(team);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "TeamCreated", nameof(Team), team.Id, name, workspaceId);
        return await ToResponseAsync(team);
    }

    public async Task<List<TeamResponseDto>> GetByWorkspaceAsync(int workspaceId, string userId)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.ViewWorkspace);
        var result = new List<TeamResponseDto>();
        foreach (var team in (await _uow.Teams.GetByWorkspaceAsync(workspaceId)).OrderBy(t => t.Name)) result.Add(await ToResponseAsync(team));
        return result;
    }

    public async Task<TeamResponseDto> AddMemberAsync(int teamId, string userId, AddTeamMemberDto dto)
    {
        var team = await LoadAsync(teamId, userId);
        await _addMemberValidator.EnsureValidAsync(dto);

        // only people who are already inside the workspace can join one of its teams
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(team.WorkspaceId))!;
        var workspaceMember = workspace.Members.FirstOrDefault(m => m.UserId == dto.UserId);
        if (workspaceMember == null)
            throw new BusinessRuleException("Only members of the workspace can join a team. Invite the person to the workspace first.");
        if (workspaceMember.Role < WorkspaceRole.Member)
            throw new BusinessRuleException("A Viewer cannot be added to a working team. Promote them to Member first.");
        if (team.Members.Any(m => m.UserId == dto.UserId))
            throw new BusinessRuleException("This person is already in the team.");
        if (team.Members.Count >= TeamLimits.MaxTeamMembers)
            throw new BusinessRuleException($"A team can have at most {TeamLimits.MaxTeamMembers} members.");

        if (dto.IsLead)
        {
            var leadUser = await _users.FindByIdAsync(dto.UserId);
            if (leadUser?.JobRole != JobRole.TeamLeader)
                throw new BusinessRuleException("Only a user with the Team Leader job role can be the team's lead.");
            if (team.Members.Any(m => m.IsLead))
                throw new BusinessRuleException("This team already has a Team Leader. Change or remove the current lead first.");
        }
        team.Members.Add(new TeamMember { TeamId = team.Id, UserId = dto.UserId, IsLead = dto.IsLead });
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "TeamMemberAdded", nameof(Team), teamId, dto.UserId, team.WorkspaceId);
        return await ToResponseAsync(team);
    }

    public async Task RemoveMemberAsync(int teamId, string userId, string memberUserId)
    {
        var team = await LoadAsync(teamId, userId);
        var member = team.Members.FirstOrDefault(m => m.UserId == memberUserId)
                     ?? throw new BusinessRuleException("This person is not in the team.");
        team.Members.Remove(member);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "TeamMemberRemoved", nameof(Team), teamId, memberUserId, team.WorkspaceId);
    }

    public async Task SetLeadAsync(int teamId, string userId, string memberUserId, bool isLead)
    {
        var team = await LoadAsync(teamId, userId);
        var member = team.Members.FirstOrDefault(m => m.UserId == memberUserId)
                     ?? throw new BusinessRuleException("This person is not in the team.");
        if (isLead)
        {
            var leadUser = await _users.FindByIdAsync(memberUserId);
            var workspace = await _uow.Workspaces.GetWithMembersAsync(team.WorkspaceId);
            var workspaceMember = workspace?.Members.FirstOrDefault(m => m.UserId == memberUserId);
            if (leadUser?.JobRole != JobRole.TeamLeader || workspaceMember == null || workspaceMember.Role < WorkspaceRole.Member)
                throw new BusinessRuleException("The team's lead must have the Team Leader job role and be an active workspace Member or higher.");
            foreach (var currentLead in team.Members.Where(m => m.IsLead && m.Id != member.Id))
                currentLead.IsLead = false;
        }
        member.IsLead = isLead;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int teamId, string userId)
    {
        var team = await LoadAsync(teamId, userId);
        _uow.Teams.Remove(team);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "TeamDeleted", nameof(Team), teamId, team.Name, team.WorkspaceId);
    }

    /// <summary>Loads the team and checks that the acting user may manage teams in its workspace.</summary>
    private async Task<Team> LoadAsync(int teamId, string userId)
    {
        var team = await _uow.Teams.GetWithMembersAsync(teamId) ?? throw new NotFoundException("Team not found.");
        await _permissions.RequireAsync(team.WorkspaceId, userId, Permission.ManageTeams);
        return team;
    }

    private async Task<TeamResponseDto> ToResponseAsync(Team team) =>
        TeamMapper.ToDto(team, await _users.NamesAsync(team.Members.Select(m => m.UserId)));
}
