namespace TaskFlow.Services.Features.Permissions.Policies;

/// <summary>Everything a person may be allowed to do. A workspace role is a set of these flags.</summary>
[Flags]
public enum Permission
{
    None = 0,
    ViewWorkspace = 1,
    ViewProjects = 2,
    CreateProjects = 4,
    EditProjects = 8,
    DeleteProjects = 16,
    ManageBoards = 32,       // add / rename / move / delete columns
    ManageTeams = 64,
    InviteMembers = 128,
    ManageMembers = 256,     // change roles, remove people
    ManageWorkspace = 512,   // rename the workspace
    DeleteWorkspace = 1024,
    CreateTasks = 2048,
    EditTasks = 4096,
    All = 8191
}
