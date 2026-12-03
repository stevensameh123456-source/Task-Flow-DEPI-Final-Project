using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Permissions.Policies;

/// <summary>THE permission table of the system + the "who is above whom" rules.</summary>
public static class RolePermissionMatrix
{
    private const Permission ViewerSet = Permission.ViewWorkspace | Permission.ViewProjects;
    private const Permission MemberSet = ViewerSet | Permission.EditTasks;
    private const Permission AdminSet = MemberSet | Permission.CreateTasks | Permission.CreateProjects | Permission.EditProjects | Permission.ManageBoards
                                        | Permission.ManageTeams | Permission.InviteMembers | Permission.ManageMembers;

    public static Permission For(WorkspaceRole role) => role switch
    {
        WorkspaceRole.Owner => Permission.All,   // the owner can do everything, including deleting the workspace and projects
        WorkspaceRole.Admin => AdminSet,
        WorkspaceRole.Member => MemberSet,
        _ => ViewerSet
    };

    public static bool Has(WorkspaceRole role, Permission permission) => (For(role) & permission) == permission;

    /// <summary>May <paramref name="actor"/> change or remove a person who has the role <paramref name="target"/>? Only people BELOW you. Nobody touches the owner.</summary>
    public static bool CanManage(WorkspaceRole actor, WorkspaceRole target) =>
        target != WorkspaceRole.Owner && (actor == WorkspaceRole.Owner || actor > target);

    /// <summary>May <paramref name="actor"/> give the role <paramref name="role"/> (invite or promote)? Only roles BELOW your own, and never Owner.</summary>
    public static bool CanAssign(WorkspaceRole actor, WorkspaceRole role) =>
        role != WorkspaceRole.Owner && (actor == WorkspaceRole.Owner || role < actor);
}
