namespace TaskFlow.Services.Features.TimeTracking.DTOs;

/// <summary>Time typed by hand for a day.</summary>
public class AddManualTimeEntryDto
{
    public int TaskId { get; set; }
    public int Minutes { get; set; }
    public DateTime Date { get; set; }
    public string? Note { get; set; }
}
