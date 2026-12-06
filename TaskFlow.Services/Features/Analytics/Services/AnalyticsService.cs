using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Features.Analytics.Calculators;
using TaskFlow.Services.Features.Analytics.DTOs;
using TaskFlow.Services.Features.Analytics.Interfaces;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;

namespace TaskFlow.Services.Features.Analytics.Services;

public class AnalyticsService : IAnalyticsService
{
    public const int DefaultDays = 14;
    public const int MaxRangeDays = 366;

    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;
    private readonly IUserDirectory _users;
    private readonly IClock _clock;

    public AnalyticsService(IUnitOfWork uow, IPermissionService permissions, IUserDirectory users, IClock clock)
    {
        _uow = uow;
        _permissions = permissions;
        _users = users;
        _clock = clock;
    }

    public async Task<AnalyticsResponseDto> GetProjectAnalyticsAsync(int projectId, string userId, DateTime? from = null, DateTime? to = null)
    {
        var project = await _uow.Projects.GetWithBoardsAsync(projectId) ?? throw new NotFoundException("Project not found.");
        await _permissions.RequireAsync(project.WorkspaceId, userId, Permission.ViewProjects);

        var today = _clock.UtcNow.Date;
        var end = (to ?? today).Date;
        var start = (from ?? end.AddDays(-(DefaultDays - 1))).Date;
        if (start > end) throw new BusinessRuleException("The start date must be before the end date.");
        if ((end - start).TotalDays > MaxRangeDays) throw new BusinessRuleException($"The range can be at most {MaxRangeDays} days.");

        var tasks = (await _uow.Tasks.GetByProjectAsync(projectId)).Where(t => !t.IsArchived).ToList();
        var entries = await _uow.TimeEntries.GetByProjectAsync(projectId);
        var names = await _users.NamesAsync(tasks.Where(t => t.AssigneeId != null).Select(t => t.AssigneeId!).Concat(entries.Select(e => e.UserId)));

        return new AnalyticsResponseDto
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            From = start,
            To = end,
            EstimatedMinutes = tasks.Sum(t => t.EstimatedMinutes ?? 0),
            LoggedMinutes = entries.Where(e => e.EndedAt != null).Sum(e => e.Minutes),
            Status = TaskCompletionCalculator.Calculate(tasks, today),
            Workload = WorkloadCalculator.Calculate(tasks, entries, names, today),
            Burndown = BurndownCalculator.Calculate(tasks, start, end),
            Burnup = BurnupCalculator.Calculate(tasks, start, end)
        };
    }

    public async Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(int workspaceId, string userId)
    {
        var member = await _permissions.RequireMemberAsync(workspaceId, userId);
        var jobRole = await _permissions.GetJobRoleAsync(userId);
        if (!RolePermissionMatrix.Has(member.Role, Permission.ManageMembers) && !JobRolePolicy.CanViewEmployeePerformance(jobRole))
            throw new UnauthorizedOperationException("Only workspace administrators, HR, Project Managers or CEOs can view employee performance.");
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;

        var tasks = new List<TaskItem>();
        var entries = new List<TimeEntry>();
        foreach (var project in await _uow.Projects.GetByWorkspaceAsync(workspaceId))
        {
            tasks.AddRange((await _uow.Tasks.GetByProjectAsync(project.Id)).Where(t => !t.IsArchived));
            entries.AddRange(await _uow.TimeEntries.GetByProjectAsync(project.Id));
        }

        var names = await _users.NamesAsync(workspace.Members.Select(m => m.UserId));
        var today = _clock.UtcNow.Date;
        return workspace.Members.Select(m => PerformanceCalculator.Calculate(m.UserId, names[m.UserId], tasks, entries, today))
            .OrderByDescending(p => p.PerformanceScore).ThenByDescending(p => p.Done).ThenBy(p => p.Name).ToList();
    }
}
