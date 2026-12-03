using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Projects.DTOs;

public class CreateProjectDto
{
    public string Name { get; set; } = "";
    public string Key { get; set; } = "";
    public string? Description { get; set; }
    public ProjectTemplate Template { get; set; } = ProjectTemplate.Basic;
}
