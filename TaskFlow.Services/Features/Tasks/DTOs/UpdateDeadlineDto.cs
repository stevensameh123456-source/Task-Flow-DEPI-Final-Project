namespace TaskFlow.Services.Features.Tasks.DTOs;

/// <summary>A new deadline. Null removes the deadline.</summary>
public class UpdateDeadlineDto
{
    public DateTime? DueDate { get; set; }
}
