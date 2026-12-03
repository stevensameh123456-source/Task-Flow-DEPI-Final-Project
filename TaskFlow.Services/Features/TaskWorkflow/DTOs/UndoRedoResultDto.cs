namespace TaskFlow.Services.Features.TaskWorkflow.DTOs;

/// <summary>What an undo / redo did (for the toast message) and which automation rules reacted.</summary>
public class UndoRedoResultDto
{
    public string Description { get; set; } = "";
    public int TaskId { get; set; }
    public bool StatusChanged { get; set; }
    public IReadOnlyList<string> AppliedAutomations { get; set; } = Array.Empty<string>();
}
