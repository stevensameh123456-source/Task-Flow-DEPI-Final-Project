using TaskFlow.Data;

namespace TaskFlow.Web.Controllers;

public class WorkspacesController : AppController
{
    private readonly IWorkspaceService _workspaces;
    private readonly IProjectService _projects;
    private readonly ITeamService _teams;
    private readonly IInvitationService _invitations;
    private readonly IPermissionService _permissions;
    private readonly IUserDirectory _users;
    private readonly INotificationService _notifications;

    public WorkspacesController(IWorkspaceService workspaces, IProjectService projects, ITeamService teams,
                                IInvitationService invitations, IPermissionService permissions, IUserDirectory users, INotificationService notifications)
    {
        _workspaces = workspaces;
        _projects = projects;
        _teams = teams;
        _invitations = invitations;
        _permissions = permissions;
        _users = users;
        _notifications = notifications;
    }

    // ------------------------------------------------------------------ list
    public async Task<IActionResult> Index()
    {
        var cards = new List<WorkspaceCardVM>();
        foreach (var w in await _workspaces.GetForUserAsync(UserId))
        {
            cards.Add(new WorkspaceCardVM
            {
                Workspace = w,
                Projects = (await _projects.GetByWorkspaceAsync(w.Id, UserId)).Count,
                Teams = (await _teams.GetByWorkspaceAsync(w.Id, UserId)).Count,
                MyRole = w.Members.First(m => m.UserId == UserId).Role
            });
        }
        return View(cards);
    }

    // ------------------------------------------------------------------ create / edit / delete
    [HttpGet]
    public IActionResult Create() => View(new CreateWorkspaceDto());

    [HttpPost]
    public async Task<IActionResult> Create(CreateWorkspaceDto dto)
    {
        try
        {
            var workspace = await _workspaces.CreateAsync(UserId, dto);
            Success($"Workspace \"{workspace.Name}\" was created. Now invite your team and create the first project.");
            return RedirectToAction(nameof(Details), new { id = workspace.Id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(dto);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var workspace = await _workspaces.GetAsync(id, UserId);
        ViewBag.WorkspaceId = id;
        return View(new UpdateWorkspaceDto { Name = workspace.Name, Description = workspace.Description });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UpdateWorkspaceDto dto)
    {
        try
        {
            await _workspaces.UpdateAsync(id, UserId, dto);
            Success("Workspace updated.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.WorkspaceId = id;
            return View(dto);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await _workspaces.DeleteAsync(id, UserId);
        Success("Workspace deleted.");
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ details (projects / members / teams / invitations)
    [HttpGet]
    public async Task<IActionResult> Details(int id, string? tab = null)
    {
        var workspace = await _workspaces.GetAsync(id, UserId);
        var canInvite = await _permissions.HasAsync(id, UserId, Permission.InviteMembers);

        var vm = new WorkspaceDetailsVM
        {
            Workspace = workspace,
            MyId = UserId,
            MyRole = workspace.Members.First(m => m.UserId == UserId).Role,
            CanInvite = canInvite,
            CanManageMembers = await _permissions.HasAsync(id, UserId, Permission.ManageMembers),
            CanManageWorkspace = await _permissions.HasAsync(id, UserId, Permission.ManageWorkspace),
            CanCreateProjects = await _permissions.HasAsync(id, UserId, Permission.CreateProjects),
            CanDelete = await _permissions.HasAsync(id, UserId, Permission.DeleteWorkspace),
            Projects = await _projects.GetByWorkspaceAsync(id, UserId),
            Teams = await _teams.GetByWorkspaceAsync(id, UserId),
            Pending = canInvite ? await _invitations.GetPendingAsync(id, UserId) : new List<InvitationResponseDto>()
        };
        ViewBag.Tab = string.IsNullOrEmpty(tab) ? "projects" : tab;
        return View(vm);
    }

    // ------------------------------------------------------------------ members
    /// <summary>Every person receives an invitation and must accept before joining.</summary>
    [HttpPost]
    public async Task<IActionResult> AddMember(int id, string? email, WorkspaceRole role)
    {
        email = (email ?? string.Empty).Trim();
        var existing = string.IsNullOrEmpty(email) ? null : await _users.FindByEmailAsync(email);
        var invitation = await _invitations.SendAsync(id, UserId, new SendInvitationDto { Email = email, Role = role });
        var inviteUrl = Url.Action("Accept", "Invitations", new { token = invitation.Token }, Request.Scheme);
        if (existing != null)
        {
            var workspace = await _workspaces.GetAsync(id, UserId);
            await _notifications.NotifyAsync(existing.Id,
                $"You have been invited to join '{workspace.Name}' as {role}. Open this notification to review and accept the invitation.",
                $"/Invitations/Accept?token={Uri.EscapeDataString(invitation.Token)}");
            Success($"An invitation was sent to {existing.FullName}. They must accept it before joining.");
        }
        else
        {
            TempData["InviteLink"] = inviteUrl;
            TempData["InviteEmail"] = invitation.Email;
            Success("Invitation created. Copy and send the invitation link to this person.");
        }
        return RedirectToAction(nameof(Details), new { id, tab = "members" });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeRole(int id, string userId, WorkspaceRole role)
    {
        await _workspaces.ChangeMemberRoleAsync(id, UserId, new ChangeMemberRoleDto { UserId = userId, Role = role });
        Success("The role was changed.");
        return RedirectToAction(nameof(Details), new { id, tab = "members" });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveMember(int id, string userId)
    {
        await _workspaces.RemoveMemberAsync(id, UserId, userId);
        if (userId == UserId)
        {
            Success("You left the workspace.");
            return RedirectToAction(nameof(Index));
        }
        Success("The member was removed.");
        return RedirectToAction(nameof(Details), new { id, tab = "members" });
    }
}
