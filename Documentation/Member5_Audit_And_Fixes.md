# TaskFlow – Member 5 audit and focused fixes

## Changes applied in this package

1. Refined the shared color tokens to a restrained indigo/teal palette with softer surfaces, borders and shadows; preserved the existing light/dark theme mechanism and added small-screen spacing adjustments.
2. Notifications can now be opened individually. Opening one marks it read, and redirects only to a local in-app URL. The existing mark-all-read action remains available.
3. Fixed an approval bypass in the automatic parent-task completion rule. When all subtasks become Done, the parent is moved to Review and waits for the Team Leader approval gate; automation no longer pushes the parent directly to Done.
4. Review notifications are routed to the single designated lead of the task's responsible team, provided the lead has JobRole `TeamLeader` and Member-or-higher workspace access.
5. Removed self-service JobRole changes from the Profile page. JobRole assignment is now available from the Super Admin user-management screen, and a Super Admin cannot change their own job title there. The JSON export includes the application domain tables (including teams, invitations, comments, attachments, time entries and notifications); it is an export snapshot, not an automated restore process.

## Workflow and notifications – source review

- Assigning a task creates a persistent notification for the assignee.
- Submitting a task to Review sends a persisted notification to the designated Team Leader of the task's team.
- A Team Leader review decision is checked server-side: the account must be the team's designated lead, have JobRole `TeamLeader`, and be a workspace Member or higher.
- All direct task status requests to Done are rejected. Only the approval service can move Review to Done; rejection returns the task to In Progress and clears the approval state.
- Only the designated Team Leader of the task's responsible team can approve a task from Review into Done. Ordinary task status endpoints cannot move a task into or out of Review/Done.
- Approval decisions notify the assignee and are written to the activity log.
- Notifications are persisted in the database, delivered to connected users through SignalR, and shown in the top-bar bell and Notifications page. E-mail and mobile push are not included in this change.

## Member 5 feature audit

| Feature | Current state in this source tree |
|---|---|
| Super Admin panel | Implemented: protected by Identity `SuperAdmin` role; global usage counts; recent users; activate/deactivate; JobRole assignment; registration setting; JSON backup and task CSV. |
| Subscription / billing | Demo placeholder only; no payment provider, subscription lifecycle, or invoice handling. |
| Global search | Implemented for tasks, projects and comments within accessible projects. |
| Advanced filters | Partial: text, status, only-mine and overdue. No priority/assignee/label combinations in the current model/search UI. |
| Saved filters | Implemented per user for the supported filter fields. |
| Project archive / restore | Implemented from project settings; archived projects are read-only. |
| Activity log | Persistent audit table and page; workspace/action filtering, pagination and CSV export. Not a complete database-level audit of every field/change. |
| Activity export | CSV only. Excel/PDF are not implemented. |
| Gantt | Read-only date timeline. Drag-to-reschedule, milestones and dependency links are not implemented. |
| Dark mode | Implemented and saved in browser local storage. |
| Keyboard shortcuts | `/` focuses search, `?` opens help, `N` opens the task modal only on pages where that modal exists. |
| Dashboard widgets | Show/hide preference is saved in browser local storage on that device, not synced across devices. |
| Responsive / accessibility | Responsive styles and skip-link/reduced-motion support exist; a full WCAG 2.1 audit has not been completed. |
| Backup | JSON snapshot covering the application domain tables and CSV task export exist; no scheduled/off-site backup or guided restore workflow. |

## Employee ranking

The existing performance page ranks members mainly by completed task count, with logged minutes as a tie-breaker and on-time percentage / overdue / open tasks displayed. This is a useful basic leaderboard, not a complete productivity score: it does not normalize for task complexity, estimate, quality, or peer review. Avoid treating logged hours alone as productivity.

## Permission model – important distinction

TaskFlow has two separate concepts:

### Workspace roles (these control most application permissions)

| Workspace role | Effective permissions |
|---|---|
| Viewer | View workspace and projects. |
| Member | Viewer permissions + create/edit tasks. |
| Admin | Member permissions + create/edit projects, manage boards/teams, invite members and manage members. |
| Owner | All workspace permissions, including workspace/project deletion and workspace settings. |

### Job roles (these are not a complete permission matrix yet)

| Job role | Current enforced behavior |
|---|---|
| Employee | No additional global permission; workspace role controls task access. |
| Team Leader | Can approve tasks assigned to their team when designated as its lead and an active workspace Member or higher. |
| Project Manager | Descriptive job title in this build; does not currently grant a separate approval permission. |
| CEO | Descriptive job title; no company-wide data-access policy is implemented. |
| HR | Descriptive job title; no HR management module is implemented. |
| SuperAdmin | Separate ASP.NET Identity role; grants access to the global Admin panel. |

The task's designated Team Leader is the only approver. A Team Leader must be an active workspace member, must not be the task assignee, and cannot approve their own work. JobRole is assigned by a Super Admin, not by the user from their own Profile.

## Validation limits

The archive has been inspected at source level. This environment does not have the .NET SDK, so a real `dotnet build` / runtime test could not be performed here. Build the solution in Visual Studio before replacing the running project. The web project in this archive targets `net8.0` and uses EF Core Design 8.0.14; confirm the target framework/package set you intend to run before upgrading it to .NET 9.
