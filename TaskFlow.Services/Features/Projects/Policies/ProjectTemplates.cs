using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Projects.Policies;

/// <summary>The columns each project template starts with.</summary>
public static class ProjectTemplates
{
    public static IReadOnlyList<string> ColumnNames(ProjectTemplate template) => template switch
    {
        ProjectTemplate.Agile => new[] { "Backlog", "To Do", "In Progress", "Review", "Done" },
        ProjectTemplate.Scrum => new[] { "Product Backlog", "Sprint Backlog", "In Progress", "Testing", "Done" },
        _ => new[] { "To Do", "In Progress", "Done" }
    };
}
