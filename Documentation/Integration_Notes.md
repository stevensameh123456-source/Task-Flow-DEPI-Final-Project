# Integration notes (Member 2 services + Web project)

## What was joined
* **Services / Entities / Data interfaces** come from `TaskFlow-Member2-Features` unchanged, except:
  * `ITaskService` + `TaskService` + DTOs + validators were **added** (member 2 had no way to create or list tasks).
  * `ITimeTrackingService.GetEntriesAsync` was **added** (needed to show / delete the entries of a task).
  * `BoardService.DeleteColumnAsync` now refuses to delete a column that still has tasks (the "week 2" TODO of member 2).
* **Data layer (the part "member 1" had to write for these contracts)**: `EfUnitOfWork` + 9 EF repositories,
  `EfUserDirectory` (reads Identity users), `LocalFileStorage`, `AppDbContext : IdentityDbContext<ApplicationUser>`.
  One line registers everything: `services.AddTaskFlowData(connectionString, uploadsFolder)`.
* **Web**: every service has its pages (see the table), a real login (Identity), real-time board (SignalR) and
  a global filter that turns service exceptions (`BusinessRuleException`, `NotFoundException`, ...) into friendly messages.

| Service | Pages |
|---|---|
| Workspaces / Permissions | `/Workspaces`, details with Projects, Members (roles), Teams, Invitations tabs |
| Invitations | add by e-mail (existing user: added; unknown e-mail: invitation link), `/Invitations/Accept?token=` |
| Projects / Boards | `/Projects`, create with template, `/Projects/Settings/{id}` (details, columns, archive, delete) |
| Tasks / TaskWorkflow / Automation | `/Board/Kanban/{id}` (drag & drop through the State machine, undo/redo, live updates), `/tasks/{id}` |
| Comments / Attachments | on the task page |
| TimeTracking | timer in the top bar, `/Time` (timesheet), time card on the task page |
| Analytics | `/Analytics`, `/Analytics/Project/{id}` (charts), `/Analytics/Performance` |
| Notifications | bell in the top bar, `/Notifications` |
| Teams | `/Teams` |

## Database: decision and conflict with the branch of member 1
The git history contains **another** database model (branches `main` / `feature/member-1-backend-database-main`):
`ApplicationUser` with an **int** key, `Team` belonging to a **Project**, `TaskItem` with a required TeamId, tags, reports...
Member 2's services use a different model: **string** user ids, `Team` belonging to a **Workspace**, `Task` belonging to a
Project + Column. The two cannot be mapped 1:1, so this solution uses **member 2's model as the single source of truth**
(all services depend on it) and implements it with EF Core. Consequences:
* Identity keys are strings (`IdentityUser`), because every entity stores `string UserId`.
* Member 1's extra tables (tags, activity log, reports...) are **not** included. If the team wants them, they must be re-modelled on this schema.
* There is **no foreign key to AspNetUsers** (the business model stays independent from Identity) and none from `Task.ColumnId`
  to `BoardColumns` (it would create two cascade paths in SQL Server); the services enforce both rules.
* The database is created with `EnsureCreated()` at startup. To switch to migrations later: delete the database,
  run `Add-Migration Initial` (startup project TaskFlow.Web, default project TaskFlow.Data) and replace `EnsureCreatedAsync()` by `MigrateAsync()` in `Program.cs`.

## Not done / known limits
* The solution could not be compiled where it was written (no .NET SDK). It was checked statically (namespaces, signatures, brace balance);
  build it once and fix anything the compiler reports.
* Invitations show a link to copy (no e-mail sender is configured). Audit log is the "null" logger of member 2.
* Phone / location / website / bio on the profile page are not stored (the fields are disabled).
