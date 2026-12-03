using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Permissions.DTOs;

/// <summary>A job role of the company with a readable name (for the dropdown of the HR page).</summary>
public class JobRoleDto
{
    public JobRole Role { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
}
