using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Common.Exceptions;

/// <summary>The workflow does not allow this status change (for example To Do straight to Done).</summary>
public class InvalidStatusTransitionException : BusinessRuleException
{
    public InvalidStatusTransitionException(WorkStatus from, WorkStatus to)
        : base($"A task cannot go from '{from}' to '{to}'.") { }
}
