using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;

namespace TaskFlow.Services.Features.Tasks.Policies;

public static class TaskDeadlinePolicy
{
    /// <summary>A deadline cannot be before the start date (null = no deadline is always fine).</summary>
    public static void Ensure(TaskItem task, DateTime? newDueDate)
    {
        if (newDueDate != null && task.StartDate != null && newDueDate.Value.Date < task.StartDate.Value.Date)
            throw new BusinessRuleException("The deadline cannot be before the start date.");
    }
}
