namespace TaskFlow.Services.Features.TimeTracking.DTOs;

public class TimesheetEntryDto
{
    public DateTime Date { get; set; }
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
    public int TaskId { get; set; }
    public string TaskTitle { get; set; } = "";
    public int Minutes { get; set; }
    public string? Note { get; set; }
}
