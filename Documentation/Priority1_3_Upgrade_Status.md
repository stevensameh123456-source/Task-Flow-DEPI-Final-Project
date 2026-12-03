# TaskFlow Priority 1-3 Upgrade – Implementation Status

This is an additive upgrade. Existing task states, approval rules, command history, identity roles, and existing task data are retained.

## Implemented in application code

- Task priority (`Low`, `Medium`, `High`, `Critical`) is stored on `Tasks`, exposed in task DTOs, editable on create/edit forms, shown on Kanban cards, and filterable in global search.
- Swimlane key is stored on tasks, editable on create/edit, and shown on cards. It is a classification key; the current board has not yet been redesigned into separate horizontal swimlane bands.
- Board columns have optional WIP limits. Limits are configurable from project settings and checked when a task is moved to another board column through task editing.
- Gantt page now uses Frappe Gantt and supports changing task start/end dates by dragging. Rescheduling uses the existing task access checks, audit logging, and SignalR task-change notifier.
- Comment replies are supported one level deep and displayed indented in the task discussion.
- Timesheet CSV export is available for an accessible project and a date range up to one year.

## Additive database foundations included

The EF model and SQL upgrade script add storage for:

- Workspace labels and task-label links.
- Multiple task assignees while retaining the legacy primary `Tasks.AssigneeId` field.
- Checklist items.
- Workspace custom-field definitions and per-task values.
- Task dependencies with four dependency types.
- Project presence records for currently-viewing indicators.
- Project milestones.
- Parent comment relationship field.

These tables are schema foundations only in this upgrade. Full management screens, business services, notifications, and Gantt dependency rendering for labels, multiple assignees, checklists, custom fields, dependencies, presence, and milestones still require implementation before those items should be considered complete.

## Still outstanding from priorities 1-3

- Rich-text task descriptions and rich-text comments.
- Full @mention parsing and notifications.
- Full multi-assignee management and assignment notifications.
- Label CRUD and label filtering on Kanban/search.
- Checklist CRUD, completion automation, and progress display based on checklist rows.
- Custom-field builder and value editor.
- Task copy and cross-project move workflows.
- True visual swimlane rows.
- WIP enforcement on every possible task movement path (including status/drag workflows) and WIP warning display.
- Currently-viewing presence heartbeat and SignalR indicators.
- Conflict-resolution UI beyond the existing optimistic concurrency protection.
- Frappe Gantt dependency links, dependency validation, critical-path calculation, and milestone management.
- Velocity chart and dedicated sprint reporting.
- Timesheet export formats beyond CSV.
- Complete activity filters by user/task/action and structured before/after values for every audited change.

## Database upgrade safety

1. Back up the existing SQL Server database.
2. Stop the application.
3. Execute `Database/Priority1_3_AdditiveMigration.sql` against the existing TaskFlow database.
4. Start the application and verify login, project board, task details, comments, time tracking, and Gantt.

Do not delete the existing database and do not rely on `EnsureCreated()` to apply these additions to an existing database. `EnsureCreated()` does not migrate an existing schema. The supplied SQL script is additive and guarded by object/column existence checks.

## Build verification limitation

The editing environment used to prepare this archive does not have the .NET SDK installed. The project therefore still needs `Rebuild Solution` in Visual Studio 2022 before being used against real data. Resolve any compile errors before running the SQL upgrade on a production database.
