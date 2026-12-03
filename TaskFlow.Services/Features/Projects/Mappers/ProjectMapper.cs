using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Boards.Mappers;
using TaskFlow.Services.Features.Projects.DTOs;

namespace TaskFlow.Services.Features.Projects.Mappers;

public static class ProjectMapper
{
    public static ProjectResponseDto ToDto(Project project) => new()
    {
        Id = project.Id,
        WorkspaceId = project.WorkspaceId,
        Name = project.Name,
        Key = project.Key,
        Description = project.Description,
        Template = project.Template,
        IsArchived = project.IsArchived,
        CreatedById = project.CreatedById,
        CreatedAt = project.CreatedAt,
        Boards = project.Boards.OrderBy(b => b.Position).Select(BoardMapper.ToDto).ToList()
    };
}
