using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.TaskWorkflow.DTOs;

public class ChangeStatusDto
{
    public WorkStatus NewStatus { get; set; }
}
