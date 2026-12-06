namespace TaskFlow.Services.Features.Boards.DTOs;

public class ColumnDto
{
    public int Id { get; set; }
    public int BoardId { get; set; }
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public int? WipLimit { get; set; }
}
