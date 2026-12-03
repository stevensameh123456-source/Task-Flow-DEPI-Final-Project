# TaskFlow – Member 5 enhancements

## Implemented in this update

- **Persistent Activity Log:** the existing `IAuditLogger` abstraction now writes to `ActivityLogs`. Task create/update/archive, project/workspace/team operations, task status/assignment/deadline changes, and approval decisions are recorded. The Activity page is scoped to workspaces the signed-in user can access, supports workspace/action filters, pagination, and CSV export.
- **Gantt timeline:** project tasks are shown on a date-based timeline. Tasks use `StartDate` and `DueDate`; when a date is absent the chart uses the task creation date and a one-day fallback. Open Gantt from a project card or its Kanban board. This first version is a read-only timeline; date editing and dependency links are not included.
- **Task Templates:** workspace-scoped templates can be created, deleted, and used to create a task in the selected project. Creating/deleting templates requires the task-creation permission.
- **Saved Filters:** users can save their own global task-search filters (text, status, assigned-to-me, overdue) and apply/delete them later.
- **Persistent system setting:** Super Admin can enable/disable new registrations. The Register GET and POST actions both enforce the setting; existing users can still sign in.
- **Exports:** Activity Log CSV and Admin task CSV are available; the JSON backup now includes the new feature tables.
- **Dashboard customization:** dashboard sections can be shown/hidden and the choice is stored in browser local storage on that device.
- **Audit coverage:** workflow status changes, assignment, deadline updates, Team Leader approval/rejection now create audit entries.

## Database setup

The project currently uses `Database.EnsureCreatedAsync()` rather than EF Core migrations. `EnsureCreated` does not add new tables/columns to a database that already exists.

- For a **new/empty database**, the updated model creates the new tables automatically.
- For an **existing database**, run `Database/Member5_Features.sql` and `Database/TaskFlowApprovalWorkflow.sql` once against the TaskFlow database before using the updated application. The scripts are safe to re-run.
- Do not delete an existing database containing user data as a way to apply these changes.

## Still not fully implemented

- Subscription/billing provider integration (the admin billing item remains a demo; no payment gateway credentials/provider were supplied).
- Full automation rule builder and outgoing webhooks.
- Gantt drag-to-reschedule, milestones, and task dependencies.
- Dashboard layout persistence across devices (the current widget choices are browser-local).
- Advanced report formats beyond JSON/CSV (for example PDF/Excel), full WCAG 2.1 audit, CI/CD and cloud deployment/monitoring.

## Validation

The source was reviewed and the archive structure is checked, but this execution environment does not have the .NET SDK/compiler. Run **Build > Build Solution** in Visual Studio 2022 and share the first build error if any appears. The project files in this archive currently target `net8.0`; this update does not silently change the target framework.


## Role and ranking hardening (follow-up)

- Workspace roles (Viewer/Member/Admin/Owner) govern access to workspace resources. Job titles (Employee/TeamLeader/ProjectManager/CEO/HR) govern business responsibilities; a job title never grants access to a workspace by itself.
- Team Leader review requires the designated lead of the task's team, `JobRole.TeamLeader`, and Member-or-higher workspace membership. A lead cannot approve their own assigned work.
- The designated Team Leader is the single approval authority. Approval moves the task directly from Review to Done; rejection returns it to In Progress and notifies the assignee.
- Employee ranking can be viewed by workspace Admin/Owner members and by HR, Project Managers or CEOs who are members of the workspace. It is a 0-100 score: 45% completion rate, 30% on-time delivery (neutral midpoint when no completed task has a due date), up to 20 points for completed volume (capped at 10 tasks), minus up to 15 points for overdue work. Logged time is displayed but does not increase the score.
- This is a contribution indicator, not a complete employee appraisal; task complexity and quality review are not currently modeled.
