using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Boards.DTOs;

namespace TaskFlow.Services.Features.Projects.DTOs;

public class ProjectResponseDto
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = "";
    public string Key { get; set; } = "";
    public string? Description { get; set; }
    public ProjectTemplate Template { get; set; }
    public bool IsArchived { get; set; }
    public string CreatedById { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public List<BoardDto> Boards { get; set; } = new();
}
