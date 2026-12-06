namespace TaskFlow.Services.Features.Boards.DTOs;

/// <summary>Rename the column and/or move it. At least one of the two must be given. Position 0 = the first column.</summary>
public class UpdateColumnDto
{
    public string? Name { get; set; }
    public int? Position { get; set; }
    public int? WipLimit { get; set; }
    public bool ClearWipLimit { get; set; }
}
