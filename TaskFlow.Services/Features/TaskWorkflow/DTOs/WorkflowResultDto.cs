using TaskFlow.Services.Features.Tasks.DTOs;

namespace TaskFlow.Services.Features.TaskWorkflow.DTOs;

/// <summary>The task after a change + the names of the automation rules that fired because of it.</summary>
public class WorkflowResultDto
{
    public TaskResponseDto Task { get; set; } = new();
    public IReadOnlyList<string> AppliedAutomations { get; set; } = Array.Empty<string>();
}
