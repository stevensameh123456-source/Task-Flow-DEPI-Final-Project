namespace TaskFlow.Web.Controllers;

public class TeamsController : AppController
{
    private readonly ITeamService _teams;
    private readonly IPermissionService _permissions;
    private readonly UserOverviewService _overview;

    public TeamsController(ITeamService teams, IPermissionService permissions, UserOverviewService overview)
    {
        _teams = teams;
        _permissions = permissions;
        _overview = overview;
    }

    /// <summary>All the teams of all the workspaces of the user, grouped by workspace.</summary>
    public async Task<IActionResult> Index()
    {
        var groups = new List<WorkspaceTeamsVM>();
        foreach (var w in await _overview.WorkspacesAsync(UserId))
        {
            groups.Add(new WorkspaceTeamsVM
            {
                Workspace = w,
                Teams = await _teams.GetByWorkspaceAsync(w.Id, UserId),
                CanManage = await _permissions.HasAsync(w.Id, UserId, Permission.ManageTeams)
            });
        }
        return View(groups);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int workspaceId, CreateTeamDto dto)
    {
        var team = await _teams.CreateAsync(workspaceId, UserId, dto);
        Success($"Team \"{team.Name}\" was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AddMember(int teamId, string memberId, bool isLead)
    {
        await _teams.AddMemberAsync(teamId, UserId, new AddTeamMemberDto { UserId = memberId, IsLead = isLead });
        Success("Member added to the team.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveMember(int teamId, string memberId)
    {
        await _teams.RemoveMemberAsync(teamId, UserId, memberId);
        Success("Member removed from the team.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetLead(int teamId, string memberId, bool isLead)
    {
        await _teams.SetLeadAsync(teamId, UserId, memberId, isLead);
        Success(isLead ? "The member is now a team lead." : "The member is no longer a team lead.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int teamId)
    {
        await _teams.DeleteAsync(teamId, UserId);
        Success("Team deleted.");
        return RedirectToAction(nameof(Index));
    }
}
