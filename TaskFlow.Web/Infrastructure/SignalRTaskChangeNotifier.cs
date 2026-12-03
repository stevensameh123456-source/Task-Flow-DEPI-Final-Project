using Microsoft.AspNetCore.SignalR;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Web.Hubs;

namespace TaskFlow.Web.Infrastructure;

/// <summary>Plugs the real-time board into the services: every task change is pushed to the browsers that watch the project.</summary>
public class SignalRTaskChangeNotifier : ITaskChangeNotifier
{
    private readonly IHubContext<KanbanHub> _hub;

    public SignalRTaskChangeNotifier(IHubContext<KanbanHub> hub) => _hub = hub;

    public Task NotifyAsync(TaskChangedEvent change) =>
        _hub.Clients.Group(KanbanHub.GroupName(change.ProjectId))
            .SendAsync("TaskChanged", new { taskId = change.TaskId, kind = change.Kind, userId = change.UserId, detail = change.Detail });
}
