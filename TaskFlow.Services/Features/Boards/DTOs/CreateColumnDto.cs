namespace TaskFlow.Services.Features.Boards.DTOs;

public class CreateColumnDto
{
    public string Name { get; set; } = "";
    public int? WipLimit { get; set; }
}
