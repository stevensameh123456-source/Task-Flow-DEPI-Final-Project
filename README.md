# TaskFlow

Task management platform (ASP.NET Core MVC · .NET 8 · EF Core + SQL Server · Identity · SignalR · Bootstrap 5).

## Run
1. Open `TaskFlow.Web.slnx` in Visual Studio 2022 (17.10+) and set **TaskFlow.Web** as the startup project.
2. The connection string is `ConnectionStrings:DefaultConnection` in `TaskFlow.Web/appsettings.json`
   (default: SQL Server **LocalDB**, which is installed with Visual Studio). Change it if you use another SQL Server.
3. Press F5. On the first run the database `TaskFlowDb` is created and filled with demo data.
4. Login: `steven@taskflow.com` / `Demo@123` (Owner). The other accounts have the same password: `youssef.micheal@`, `youssef.mohamed@`, `shahd.mohamed@`, `demiana.malak@` + `taskflow.com`.
   Demo data can be switched off with `"Seed:DemoData": false` (it only runs on an empty database).

## Existing database upgrade

This version keeps the solution to **three projects**. Business entities are now compiled inside `TaskFlow.Data` under the `TaskFlow.Data.Entities` namespace; there is no separate entities project. For an existing SQL Server database, run `Database/TaskFlowApprovalWorkflow.sql` once before starting the updated application. `EnsureCreatedAsync()` does not add columns to an existing database. Existing tasks retain a null `TeamId` until an Admin assigns a responsible team in Task Details.

## Solution layout
| Project | Role |
|---|---|
| `TaskFlow.Data` | Business entities + enums (`Entities/`), repository interfaces, **EF Core implementation** (`Ef/`), `AppDbContext` (Identity), entity configurations, file storage, in-memory UoW (tests) |
| `TaskFlow.Services` | All business logic (member 2): workspaces, projects, boards, tasks, workflow (State/Command/Observer patterns), permissions, comments, attachments, time tracking, analytics, notifications, invitations, teams, automation |
| `TaskFlow.Web` | MVC controllers, views, SignalR hub, Identity login |

See `Documentation/Integration_Notes.md` for how the parts were joined and what is still open.

## HR access

- Sign in as a Super Admin and open **Admin Panel → User management**.
- Use **Grant HR** beside a non-Super-Admin account. This assigns the Identity `HR` role and sets the user's job title to `HR`.
- The user must sign out and sign in again so the new role is included in the authentication cookie.
- HR users see **HR Workspace** in the sidebar. It contains the employee directory, team performance overview, and time reports.
- Remove access from the same User management screen using **Remove HR**. HR authorization is enforced on the controller, not only hidden in the navigation.
- HR access does not grant workspace Owner/Admin rights and does not allow platform settings, data exports, or Super Admin management.
