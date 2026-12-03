using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskFlow.Services.Features.Projects.Interfaces;

namespace TaskFlow.Web.Hubs;

[Authorize]
public class KanbanHub : Hub
{
    private readonly IProjectService _projects;

    public KanbanHub(IProjectService projects) => _projects = projects;

    public static string GroupName(int projectId) => $"project-{projectId}";

    /// <summary>The browser asks to receive the changes of a project. Only members of its workspace may.</summary>
    public async Task JoinProject(int projectId)
    {
        var userId = Context.UserIdentifier ?? throw new HubException("You are not signed in.");
        try
        {
            await _projects.GetAsync(projectId, userId); // throws when the project does not exist or the user is not a member
        }
        catch (Exception)
        {
            throw new HubException("You cannot access this project.");
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(projectId));
    }

    public Task LeaveProject(int projectId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(projectId));
}
