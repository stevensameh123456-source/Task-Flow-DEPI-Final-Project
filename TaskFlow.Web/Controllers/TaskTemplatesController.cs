using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;

namespace TaskFlow.Web.Controllers;

public class TaskTemplatesController : AppController
{
    private readonly AppDbContext _db;
    private readonly IProjectService _projects;
    private readonly ITaskService _tasks;
    private readonly ITeamService _teams;
    private readonly IPermissionService _permissions;
    public TaskTemplatesController(AppDbContext db, IProjectService projects, ITaskService tasks, ITeamService teams, IPermissionService permissions)
    { _db = db; _projects = projects; _tasks = tasks; _teams = teams; _permissions = permissions; }

    [HttpGet]
    public async Task<IActionResult> Index(int projectId)
    {
        var project = await _projects.GetAsync(projectId, UserId);
        ViewBag.Project = project;
        return View(await _db.TaskTemplates.AsNoTracking().Where(t => t.WorkspaceId == project.WorkspaceId)
            .OrderBy(t => t.Name).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int projectId, string name, string title, string? description, int? estimatedMinutes)
    {
        var project = await _projects.GetAsync(projectId, UserId);
        if (!await CanCreateTasksAsync(project.WorkspaceId)) return Forbid();
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80 || string.IsNullOrWhiteSpace(title) || title.Trim().Length > 150 ||
            (description?.Length ?? 0) > 2000 || estimatedMinutes is <= 0 or > 100000)
        { Info("Enter a template name and task title within the allowed lengths. Estimate must be between 1 and 100000 minutes."); return RedirectToAction(nameof(Index), new { projectId }); }
        _db.TaskTemplates.Add(new TaskTemplate { WorkspaceId = project.WorkspaceId, Name = name.Trim(), Title = title.Trim(),
            Description = description, EstimatedMinutes = estimatedMinutes, CreatedById = UserId });
        await _db.SaveChangesAsync();
        Success("Task template created.");
        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Use(int projectId, int templateId)
    {
        var project = await _projects.GetAsync(projectId, UserId);
        var template = await _db.TaskTemplates.FirstOrDefaultAsync(t => t.Id == templateId && t.WorkspaceId == project.WorkspaceId);
        if (template == null) return NotFound();
        var column = project.Boards.OrderBy(b => b.Position).FirstOrDefault()?.Columns.OrderBy(c => c.Position).FirstOrDefault();
        if (column == null) { Info("This project does not have a board column yet."); return RedirectToAction(nameof(Index), new { projectId }); }
        var teams = await _teams.GetByWorkspaceAsync(project.WorkspaceId, UserId);
        var responsibleTeam = teams.FirstOrDefault(t => t.Members.Any(m => m.IsLead));
        if (responsibleTeam == null) { Info("Create a team and assign a Team Leader before using task templates."); return RedirectToAction(nameof(Index), new { projectId }); }
        await _tasks.CreateAsync(projectId, UserId, new CreateTaskDto { Title = template.Title, Description = template.Description,
            EstimatedMinutes = template.EstimatedMinutes, ColumnId = column.Id, TeamId = responsibleTeam.Id });
        Success("Task created from template.");
        return RedirectToAction("Kanban", "Board", new { id = projectId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int projectId, int templateId)
    {
        var project = await _projects.GetAsync(projectId, UserId);
        if (!await CanCreateTasksAsync(project.WorkspaceId)) return Forbid();
        var template = await _db.TaskTemplates.FirstOrDefaultAsync(t => t.Id == templateId && t.WorkspaceId == project.WorkspaceId);
        if (template == null) return NotFound();
        _db.TaskTemplates.Remove(template); await _db.SaveChangesAsync();
        Success("Template deleted.");
        return RedirectToAction(nameof(Index), new { projectId });
    }

    private async Task<bool> CanCreateTasksAsync(int workspaceId)
    {
        var member = await _permissions.RequireMemberAsync(workspaceId, UserId);
        if (member.Role is WorkspaceRole.Owner or WorkspaceRole.Admin) return true;
        return await _permissions.GetJobRoleAsync(UserId) == JobRole.TeamLeader;
    }

}
