using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.DesignPatterns.Command;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;
using TaskFlow.Services.Features.Analytics.Interfaces;
using TaskFlow.Services.Features.Analytics.Services;
using TaskFlow.Services.Features.Attachments.DTOs;
using TaskFlow.Services.Features.Attachments.Interfaces;
using TaskFlow.Services.Features.Attachments.Services;
using TaskFlow.Services.Features.Attachments.Validators;
using TaskFlow.Services.Features.Automation.Interfaces;
using TaskFlow.Services.Features.Automation.Rules;
using TaskFlow.Services.Features.Automation.Services;
using TaskFlow.Services.Features.Boards.DTOs;
using TaskFlow.Services.Features.Boards.Interfaces;
using TaskFlow.Services.Features.Boards.Services;
using TaskFlow.Services.Features.Boards.Validators;
using TaskFlow.Services.Features.Comments.DTOs;
using TaskFlow.Services.Features.Comments.Interfaces;
using TaskFlow.Services.Features.Comments.Services;
using TaskFlow.Services.Features.Comments.Validators;
using TaskFlow.Services.Features.Invitations.DTOs;
using TaskFlow.Services.Features.Invitations.Interfaces;
using TaskFlow.Services.Features.Invitations.Services;
using TaskFlow.Services.Features.Invitations.Validators;
using TaskFlow.Services.Features.Notifications.Interfaces;
using TaskFlow.Services.Features.Notifications.Services;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Services;
using TaskFlow.Services.Features.Projects.DTOs;
using TaskFlow.Services.Features.Projects.Interfaces;
using TaskFlow.Services.Features.Projects.Services;
using TaskFlow.Services.Features.Projects.Validators;
using TaskFlow.Services.Features.TaskWorkflow.DTOs;
using TaskFlow.Services.Features.TaskWorkflow.Interfaces;
using TaskFlow.Services.Features.TaskWorkflow.Services;
using TaskFlow.Services.Features.TaskWorkflow.Validators;
using TaskFlow.Services.Features.Tasks.DTOs;
using TaskFlow.Services.Features.Tasks.Interfaces;
using TaskFlow.Services.Features.Tasks.Services;
using TaskFlow.Services.Features.Tasks.Validators;
using TaskFlow.Services.Features.Teams.DTOs;
using TaskFlow.Services.Features.Teams.Interfaces;
using TaskFlow.Services.Features.Teams.Services;
using TaskFlow.Services.Features.Teams.Validators;
using TaskFlow.Services.Features.TimeTracking.Calculators;
using TaskFlow.Services.Features.TimeTracking.DTOs;
using TaskFlow.Services.Features.TimeTracking.Interfaces;
using TaskFlow.Services.Features.TimeTracking.Services;
using TaskFlow.Services.Features.TimeTracking.Validators;
using TaskFlow.Services.Features.Workspaces.DTOs;
using TaskFlow.Services.Features.Workspaces.Interfaces;
using TaskFlow.Services.Features.Workspaces.Services;
using TaskFlow.Services.Features.Workspaces.Validators;

namespace TaskFlow.Services.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// ONE line in Program.cs registers everything member 2 wrote:  builder.Services.AddTaskFlowServices();
    /// Member 1 registers IUnitOfWork, IUserDirectory and IFileStorage. Member 1 / 3 can replace the "null" defaults
    /// (IAuditLogger, ITaskChangeNotifier) by registering their own implementation BEFORE this line.
    /// </summary>
    public static IServiceCollection AddTaskFlowServices(this IServiceCollection services, Action<DeadlineOptions>? configureDeadlines = null)
    {
        services.AddCommon()
                .AddPermissionsFeature()
                .AddWorkspacesFeature()
                .AddInvitationsFeature()
                .AddProjectsFeature()
                .AddBoardsFeature()
                .AddTeamsFeature()
                .AddNotificationsFeature()
                .AddTasksFeature()
                .AddTaskWorkflowFeature()
                .AddCommentsFeature()
                .AddAttachmentsFeature()
                .AddTimeTrackingFeature(configureDeadlines)
                .AddAnalyticsFeature()
                .AddAutomationFeature();
        return services;
    }

    private static IServiceCollection AddCommon(this IServiceCollection s)
    {
        s.TryAddSingleton<IClock, SystemClock>();
        s.TryAddSingleton<IAuditLogger, NullAuditLogger>();
        s.TryAddSingleton<ITaskChangeNotifier, NullTaskChangeNotifier>();
        s.TryAddSingleton<INotificationNotifier, NullNotificationNotifier>();
        return s;
    }

    private static IServiceCollection AddPermissionsFeature(this IServiceCollection s)
    {
        s.AddScoped<IPermissionService, PermissionService>();
        return s;
    }

    private static IServiceCollection AddWorkspacesFeature(this IServiceCollection s)
    {
        s.AddScoped<IWorkspaceService, WorkspaceService>();
        s.AddScoped<IValidator<CreateWorkspaceDto>, CreateWorkspaceDtoValidator>();
        s.AddScoped<IValidator<UpdateWorkspaceDto>, UpdateWorkspaceDtoValidator>();
        s.AddScoped<IValidator<AddWorkspaceMemberDto>, AddWorkspaceMemberDtoValidator>();
        s.AddScoped<IValidator<ChangeMemberRoleDto>, ChangeMemberRoleDtoValidator>();
        return s;
    }

    private static IServiceCollection AddInvitationsFeature(this IServiceCollection s)
    {
        s.AddScoped<IInvitationService, InvitationService>();
        s.AddSingleton<IInvitationTokenGenerator, InvitationTokenGenerator>();
        s.AddScoped<IValidator<SendInvitationDto>, SendInvitationDtoValidator>();
        s.AddScoped<IValidator<AcceptInvitationDto>, AcceptInvitationDtoValidator>();
        return s;
    }

    private static IServiceCollection AddProjectsFeature(this IServiceCollection s)
    {
        s.AddScoped<ProjectAccess>();
        s.AddScoped<IProjectService, ProjectService>();
        s.AddScoped<IValidator<CreateProjectDto>, CreateProjectDtoValidator>();
        s.AddScoped<IValidator<UpdateProjectDto>, UpdateProjectDtoValidator>();
        return s;
    }

    private static IServiceCollection AddBoardsFeature(this IServiceCollection s)
    {
        s.AddScoped<IBoardService, BoardService>();
        s.AddScoped<IValidator<CreateColumnDto>, CreateColumnDtoValidator>();
        s.AddScoped<IValidator<UpdateColumnDto>, UpdateColumnDtoValidator>();
        return s;
    }

    private static IServiceCollection AddTeamsFeature(this IServiceCollection s)
    {
        s.AddScoped<ITeamService, TeamService>();
        s.AddScoped<IValidator<CreateTeamDto>, CreateTeamDtoValidator>();
        s.AddScoped<IValidator<AddTeamMemberDto>, AddTeamMemberDtoValidator>();
        return s;
    }

    private static IServiceCollection AddNotificationsFeature(this IServiceCollection s)
    {
        s.AddScoped<INotificationService, NotificationService>();
        return s;
    }

    private static IServiceCollection AddTasksFeature(this IServiceCollection s)
    {
        s.AddScoped<TaskAccess>();
        s.AddScoped<ITaskService, TaskService>();
        s.AddScoped<IValidator<CreateTaskDto>, CreateTaskDtoValidator>();
        s.AddScoped<IValidator<UpdateTaskDto>, UpdateTaskDtoValidator>();
        return s;
    }

    private static IServiceCollection AddTaskWorkflowFeature(this IServiceCollection s)
    {
        s.AddScoped<ITaskWorkflowService, TaskWorkflowService>();
        s.AddScoped<ITaskApprovalService, TaskApprovalService>();
        s.AddScoped<IValidator<ChangeStatusDto>, ChangeStatusDtoValidator>();
        s.AddScoped<IValidator<AssignTaskDto>, AssignTaskDtoValidator>();
        s.AddSingleton<ICommandHistoryStore, CommandHistoryStore>(); // the undo/redo stacks of all users live here
        s.AddScoped<IUndoRedoManager, UndoRedoManager>();
        return s;
    }

    private static IServiceCollection AddCommentsFeature(this IServiceCollection s)
    {
        s.AddScoped<ICommentService, CommentService>();
        s.AddScoped<IValidator<CreateCommentDto>, CreateCommentDtoValidator>();
        s.AddScoped<IValidator<UpdateCommentDto>, UpdateCommentDtoValidator>();
        return s;
    }

    private static IServiceCollection AddAttachmentsFeature(this IServiceCollection s)
    {
        s.AddScoped<IAttachmentService, AttachmentService>();
        s.AddScoped<IValidator<UploadAttachmentDto>, UploadAttachmentDtoValidator>();
        return s;
    }

    private static IServiceCollection AddTimeTrackingFeature(this IServiceCollection s, Action<DeadlineOptions>? configure)
    {
        var options = new DeadlineOptions();
        configure?.Invoke(options);
        s.AddSingleton(options);
        s.AddSingleton<DeadlineCalculator>();
        s.AddScoped<ITimeTrackingService, TimeTrackingService>();
        s.AddScoped<IValidator<StartTimeEntryDto>, StartTimeEntryDtoValidator>();
        s.AddScoped<IValidator<AddManualTimeEntryDto>, AddManualTimeEntryDtoValidator>();
        return s;
    }

    private static IServiceCollection AddAnalyticsFeature(this IServiceCollection s)
    {
        s.AddScoped<IAnalyticsService, AnalyticsService>();
        return s;
    }

    private static IServiceCollection AddAutomationFeature(this IServiceCollection s)
    {
        // the rules: add a new rule = write the class + add one line here
        s.AddScoped<IAutomationRule, CompleteParentTaskRule>();
        s.AddScoped<IAutomationRule, SubtaskReopenedRule>();
        s.AddScoped<IAutomationRule, TaskEnteredReviewRule>();
        s.AddScoped<IAutomationRule, ProjectCompletedRule>();
        s.AddScoped<IAutomationService, AutomationService>();
        return s;
    }
}
