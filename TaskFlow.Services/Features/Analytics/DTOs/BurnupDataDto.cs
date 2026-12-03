namespace TaskFlow.Services.Features.Analytics.DTOs;

/// <summary>One day of the burnup line: the total scope and what is completed.</summary>
public class BurnupDataDto
{
    public DateTime Date { get; set; }
    public int Scope { get; set; }
    public int Completed { get; set; }
}
