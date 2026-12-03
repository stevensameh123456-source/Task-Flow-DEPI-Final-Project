namespace TaskFlow.Services.Features.Boards.DTOs;

public class BoardDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public List<ColumnDto> Columns { get; set; } = new();
}
