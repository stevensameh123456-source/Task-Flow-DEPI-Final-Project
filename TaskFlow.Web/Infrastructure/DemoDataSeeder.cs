using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Identity;

namespace TaskFlow.Web.Infrastructure;

/// <summary>
/// Fills an EMPTY database with a ready demo: 5 people, 2 workspaces, 3 projects, teams, tasks, comments and time entries.
/// It uses the real services (so every business rule is applied). Every account has the password Demo@123.
/// </summary>
public static class DemoDataSeeder
{
    public const string DemoPassword = "Demo@123";

    public static async Task SeedAsync(IServiceProvider sp, ILogger logger)
    {
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.Users.AnyAsync()) return;

        logger.LogInformation("Empty database: creating the demo data...");

        async Task<ApplicationUser> CreateUser(string name, string email, JobRole role)
        {
            var user = new ApplicationUser { UserName = email, Email = email, FullName = name, JobRole = role, EmailConfirmed = true };
            var result = await users.CreateAsync(user, DemoPassword);
            if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
            return user;
        }

        // ------------------------------------------------------------------ people
        var steven = await CreateUser("Steven Sameh", "steven@taskflow.com", JobRole.ProjectManager);
        var micheal = await CreateUser("Youssef Micheal", "youssef.micheal@taskflow.com", JobRole.TeamLeader);
        var yMohamed = await CreateUser("Youssef Mohamed", "youssef.mohamed@taskflow.com", JobRole.Employee);
        var shahd = await CreateUser("Shahd Mohamed", "shahd.mohamed@taskflow.com", JobRole.Employee);
        var demiana = await CreateUser("Demiana Malak", "demiana.malak@taskflow.com", JobRole.Employee);

        var workspaces = sp.GetRequiredService<IWorkspaceService>();
        var teams = sp.GetRequiredService<ITeamService>();
        var projects = sp.GetRequiredService<IProjectService>();
        var tasks = sp.GetRequiredService<ITaskService>();
        var workflow = sp.GetRequiredService<ITaskWorkflowService>();
        var approvals = sp.GetRequiredService<ITaskApprovalService>();
        var comments = sp.GetRequiredService<ICommentService>();
        var time = sp.GetRequiredService<ITimeTrackingService>();
        var notifications = sp.GetRequiredService<INotificationService>();

        var today = DateTime.UtcNow.Date;

        // ------------------------------------------------------------------ small helpers
        async Task AddMember(int workspaceId, ApplicationUser user, WorkspaceRole role) =>
            await workspaces.AddMemberAsync(workspaceId, steven.Id, new AddWorkspaceMemberDto { UserId = user.Id, Role = role });

        async Task<TeamResponseDto> NewTeam(int workspaceId, string name, string description, ApplicationUser lead, params ApplicationUser[] others)
        {
            var team = await teams.CreateAsync(workspaceId, steven.Id, new CreateTeamDto { Name = name, Description = description });
            await teams.AddMemberAsync(team.Id, steven.Id, new AddTeamMemberDto { UserId = lead.Id, IsLead = true });
            foreach (var u in others) await teams.AddMemberAsync(team.Id, steven.Id, new AddTeamMemberDto { UserId = u.Id });
            return team;
        }

        async Task<TaskResponseDto> NewTask(ProjectResponseDto project, string title, string description, string column,
                                            ApplicationUser? assignee, int dueInDays, int estimateMinutes, int? parentId = null)
        {
            var columns = project.Boards[0].Columns.OrderBy(c => c.Position).ToList();
            var target = columns.FirstOrDefault(c => c.Name == column) ?? columns[0];
            var projectTeams = await teams.GetByWorkspaceAsync(project.WorkspaceId, steven.Id);
            var responsibleTeam = projectTeams.FirstOrDefault(t => assignee != null && t.Members.Any(m => m.UserId == assignee.Id)) ?? projectTeams.FirstOrDefault();
            if (responsibleTeam == null) throw new InvalidOperationException("Demo workspace has no team for task approval.");
            return await tasks.CreateAsync(project.Id, steven.Id, new CreateTaskDto
            {
                Title = title,
                Description = description,
                ColumnId = target.Id,
                TeamId = responsibleTeam.Id,
                AssigneeId = assignee?.Id,
                DueDate = today.AddDays(dueInDays),
                EstimatedMinutes = estimateMinutes,
                ParentTaskId = parentId
            });
        }

        // the person who works on the task moves it, one step at a time (To Do -> In Progress -> Review -> Done)
        async Task Advance(TaskResponseDto task, ApplicationUser by, params WorkStatus[] steps)
        {
            foreach (var step in steps)
            {
                if (step == WorkStatus.Done)
                {
                    var team = await teams.GetByWorkspaceAsync((await projects.GetAsync(task.ProjectId, steven.Id)).WorkspaceId, steven.Id);
                    var responsible = team.First(t => t.Id == task.TeamId);
                    var lead = responsible.Members.First(m => m.IsLead);
                    await approvals.DecideAsync(task.Id, lead.UserId, accept: true, feedback: "Approved in demo seed data.");
                }
                else
                {
                    await workflow.ChangeStatusAsync(task.Id, by.Id, new ChangeStatusDto { NewStatus = step });
                }
            }
        }

        async Task Log(TaskResponseDto task, ApplicationUser user, int minutes, int daysAgo, string note) =>
            await time.AddManualEntryAsync(user.Id, new AddManualTimeEntryDto { TaskId = task.Id, Minutes = minutes, Date = today.AddDays(-daysAgo), Note = note });

        async Task Say(TaskResponseDto task, ApplicationUser user, string text) =>
            await comments.AddAsync(task.Id, user.Id, new CreateCommentDto { Text = text });

        // ================================================================== WORKSPACE 1
        var depi = await workspaces.CreateAsync(steven.Id, new CreateWorkspaceDto
        {
            Name = "DEPI Graduation Team",
            Description = "The team that builds the TaskFlow graduation project and its website."
        });
        await AddMember(depi.Id, micheal, WorkspaceRole.Admin);
        await AddMember(depi.Id, yMohamed, WorkspaceRole.Member);
        await AddMember(depi.Id, shahd, WorkspaceRole.Member);
        await AddMember(depi.Id, demiana, WorkspaceRole.Member);

        await NewTeam(depi.Id, "Backend Team", "APIs, services and the database.", micheal, yMohamed);
        await NewTeam(depi.Id, "Frontend Team", "Pages, styling and the user experience.", shahd, demiana);

        // ---------------------------------------------------------------- project 1: TaskFlow Platform (Agile)
        var platform = await projects.CreateAsync(depi.Id, steven.Id, new CreateProjectDto
        {
            Name = "TaskFlow Platform",
            Key = "TFP",
            Description = "The task management platform: workspaces, boards, time tracking and analytics.",
            Template = ProjectTemplate.Agile
        });

        var schema = await NewTask(platform, "Design the database schema", "Entities, relations and the EF Core configuration.", "Done", yMohamed, -3, 360);
        var auth = await NewTask(platform, "Build the authentication system", "Registration, login and job roles with ASP.NET Identity.", "Review", yMohamed, 2, 480);
        var kanban = await NewTask(platform, "Design the Kanban board UI", "Drag and drop between the workflow columns, with real-time updates.", "In Progress", demiana, 4, 360);
        var api = await NewTask(platform, "Create the REST endpoints for tasks", "CRUD of tasks with permission checks.", "To Do", yMohamed, -2, 300);
        var styling = await NewTask(platform, "Style the login and register pages", "Match the identity of the site, light and dark theme.", "In Progress", demiana, 3, 240);
        var docs = await NewTask(platform, "Write the project documentation", "Architecture, database diagram and the user guide.", "Done", demiana, -1, 240);
        await NewTask(platform, "Prepare the final presentation", "Slides and a short walk-through of the main features.", "Backlog", null, 10, 180);
        var mail = await NewTask(platform, "Add e-mail notifications", "Send an e-mail when a task is assigned.", "Backlog", yMohamed, 14, 240);
        await NewTask(platform, "Password reset page", "The 'forgot password' flow.", "Review", yMohamed, 1, 90, parentId: auth.Id);

        await Advance(schema, yMohamed, WorkStatus.InProgress, WorkStatus.Review, WorkStatus.Done);
        await Advance(auth, yMohamed, WorkStatus.InProgress, WorkStatus.Review);
        await Advance(kanban, demiana, WorkStatus.InProgress);
        await Advance(styling, demiana, WorkStatus.InProgress);
        await Advance(docs, demiana, WorkStatus.InProgress, WorkStatus.Review, WorkStatus.Done);

        await Say(auth, steven, "Looks good. Please add the lock-out after 5 failed attempts.");
        await Say(auth, yMohamed, "Done, it is in the review column now.");
        await Say(kanban, micheal, "Remember that a task can only move to the next status, not skip one.");
        await Say(kanban, shahd, "Thanks, the drop zones are highlighted only where the move is allowed.");
        await Say(api, steven, "This one is overdue, can you give me an update?");

        await Log(schema, micheal, 300, 5, "ERD and entities");
        await Log(schema, micheal, 120, 4, "EF configurations");
        await Log(auth, yMohamed, 270, 2, "Identity setup");
        await Log(auth, yMohamed, 150, 1, "Login and register");
        await Log(kanban, shahd, 200, 1, "Drag and drop");
        await Log(styling, demiana, 120, 1, "Login page");
        await Log(docs, demiana, 260, 3, "Documentation");

        // ---------------------------------------------------------------- project 2: Website Redesign (Basic)
        var site = await projects.CreateAsync(depi.Id, steven.Id, new CreateProjectDto
        {
            Name = "Website Redesign",
            Key = "WEB",
            Description = "A fresh look for the public website of the team.",
            Template = ProjectTemplate.Basic
        });
        var colours = await NewTask(site, "Collect the new brand colours", "A palette for light and dark mode.", "To Do", demiana, 5, 120);
        await NewTask(site, "Create the landing page mock-up", "Hero, features and contact sections.", "To Do", demiana, 9, 420);
        await NewTask(site, "Write the website content", "Texts of the pages in English.", "To Do", yMohamed, 12, 240);
        await Advance(colours, demiana, WorkStatus.InProgress);
        await Log(colours, demiana, 90, 2, "Research");

        // ================================================================== WORKSPACE 2
        var studio = await workspaces.CreateAsync(steven.Id, new CreateWorkspaceDto
        {
            Name = "Freelance Studio",
            Description = "Side projects for external clients."
        });
        await AddMember(studio.Id, yMohamed, WorkspaceRole.Admin);
        await AddMember(studio.Id, shahd, WorkspaceRole.Member);
        await AddMember(studio.Id, demiana, WorkspaceRole.Member);

        await NewTeam(studio.Id, "Design Team", "UI and UX of the client projects.", demiana, shahd, yMohamed);

        // ---------------------------------------------------------------- project 3: Client Portal (Scrum)
        var portal = await projects.CreateAsync(studio.Id, steven.Id, new CreateProjectDto
        {
            Name = "Client Portal",
            Key = "CLP",
            Description = "A portal where the clients follow their invoices and requests.",
            Template = ProjectTemplate.Scrum
        });
        var reqs = await NewTask(portal, "Define the portal requirements", "Meeting notes and the list of features.", "Sprint Backlog", yMohamed, 3, 180);
        var dashboard = await NewTask(portal, "Build the client dashboard", "Invoices, requests and their status.", "In Progress", shahd, 8, 480);
        await NewTask(portal, "Design the invoice page", "Layout and print version.", "Sprint Backlog", shahd, 6, 300);
        await NewTask(portal, "Set up the hosting", "Server, domain and SSL certificate.", "Product Backlog", yMohamed, -1, 120);

        await Advance(reqs, yMohamed, WorkStatus.InProgress, WorkStatus.Review, WorkStatus.Done);
        await Advance(dashboard, shahd, WorkStatus.InProgress);
        await Say(reqs, steven, "Great, the client approved the list.");
        await Log(reqs, yMohamed, 180, 4, "Requirements meeting");
        await Log(dashboard, shahd, 240, 1, "Dashboard layout");

        // ------------------------------------------------------------------ first notification
        await notifications.NotifyAsync(steven.Id, "Welcome to TaskFlow! Your demo workspaces are ready.", "/Workspaces");
        logger.LogInformation("Demo data created. Login: steven@taskflow.com / {Password}", DemoPassword);
    }
}
