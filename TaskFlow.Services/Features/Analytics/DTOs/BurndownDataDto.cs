namespace TaskFlow.Services.Features.Analytics.DTOs;

/// <summary>One day of the burndown line: what is left, and the straight "ideal" line.</summary>
public class BurndownDataDto
{
    public DateTime Date { get; set; }
    public int Remaining { get; set; }
    public double Ideal { get; set; }
}
