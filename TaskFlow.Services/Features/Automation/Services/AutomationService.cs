using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Automation.Interfaces;
using TaskFlow.Services.Features.Notifications.Interfaces;

namespace TaskFlow.Services.Features.Automation.Services;

public class AutomationService : IAutomationService
{
    public const int MaxSteps = 20; // safety net against rules that keep triggering each other

    private readonly IEnumerable<IAutomationRule> _rules;
    private readonly IUnitOfWork _uow;
    private readonly INotificationService _notifications;
    private readonly IUserDirectory _users;

    public AutomationService(IEnumerable<IAutomationRule> rules, IUnitOfWork uow, INotificationService notifications, IUserDirectory users)
    {
        _rules = rules;
        _uow = uow;
        _notifications = notifications;
        _users = users;
    }

    public async Task<IReadOnlyList<string>> RunAsync(TaskItem changedTask, string actorUserId)
    {
        var fired = new List<string>();
        var queue = new Queue<TaskItem>();
        queue.Enqueue(changedTask);

        var steps = 0;
        while (queue.Count > 0 && steps++ < MaxSteps)
        {
            var task = queue.Dequeue();
            var workspaceId = await _uow.Tasks.GetWorkspaceIdAsync(task.Id);
            if (workspaceId == null) continue;

            var context = new AutomationContext(task, actorUserId, workspaceId.Value, _uow, _notifications, _users);
            foreach (var rule in _rules)
            {
                if (!await rule.AppliesAsync(context)) continue;

                var changed = await rule.ApplyAsync(context);
                fired.Add(rule.Name);
                if (changed != null) queue.Enqueue(changed); // a parent that became Done may finish ITS parent
            }
        }
        return fired;
    }
}
