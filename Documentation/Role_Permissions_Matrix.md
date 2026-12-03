# TaskFlow – Role & Permission Matrix

TaskFlow uses two independent role layers. Both checks matter; a job title does not automatically grant access to every workspace.

## 1. Workspace access roles

| Capability | Viewer | Member | Admin | Owner |
|---|---:|---:|---:|---:|
| View workspace and projects | Yes | Yes | Yes | Yes |
| Create and edit tasks | No | Yes | Yes | Yes |
| Create projects | No | No | Yes | Yes |
| Edit projects | No | No | Yes | Yes |
| Manage boards and teams | No | No | Yes | Yes |
| Invite members | No | No | Yes | Yes |
| Change/remove lower-level members | No | No | Yes* | Yes |
| Rename workspace | No | No | No | Yes |
| Delete projects/workspace | No | No | No | Yes |

*Admins can manage roles below Admin. No role can modify or remove the Owner. An Admin cannot assign Owner or promote another member to Admin.

## 2. Company job titles

| Job title | Responsibility in TaskFlow | Additional rule |
|---|---|---|
| Employee | Create/update assigned work, comment, track time, submit work for review | Must have Member or higher workspace access to edit tasks |
| Team Leader | Review tasks assigned to their team and approve or request changes | Must be the team's designated lead and an active workspace Member or higher |
| Project Manager | Project oversight | Workspace permissions still apply; no task approval bypass |
| CEO | Executive oversight and performance visibility | Workspace permissions still apply; no task approval bypass |
| HR | Employee directory, employee account status, operational performance overview, and task time reports | Requires the ASP.NET Identity `HR` role. The HR job title alone is not an access grant. HR cannot manage platform roles, system settings, or Super Admin accounts. |
| SuperAdmin | Platform-wide administration (users, system settings, exports, and HR access assignment) | ASP.NET Identity `SuperAdmin` role; separate from workspace and job roles |

## 3. Task approval flow

1. The assigned non-lead team member moves a task from `InProgress` to `Review`.
2. The designated `IsLead` member of the task's team receives a persisted in-app notification and a real-time SignalR event. The lead must have `JobRole.TeamLeader` and Member-or-higher workspace access.
3. The designated Team Leader for the task's team is the only person who can approve or reject a task in `Review`. Approval moves it directly to `Done`.
4. Ordinary status endpoints and undo/redo cannot move a task into or out of `Done` or bypass the pending review.
5. There is one approval stage only. Rejection returns the task to `InProgress` and sends the assignee the review feedback.

## 4. Employee contribution score

The leaderboard score is an indicator, not a formal HR appraisal:

- 45% completion rate (Done / assigned tasks)
- 30% on-time delivery for completed tasks with due dates (neutral midpoint when no completed task has a due date)
- Up to 20 points for completed task volume, capped at 10 tasks
- Up to 15 points deducted for overdue open tasks
- Logged time is displayed but is not rewarded in the score, to avoid incentivizing inflated time entries

Task complexity and independent quality assessment are not yet modeled. Teams should not use this score alone for compensation or employment decisions.

## 5. Database impact

This follow-up adds `TeamId` and a SQL Server `RowVersion` concurrency token to tasks. Existing task rows remain valid with a null TeamId until a responsible team is assigned. Run `Database/TaskFlowApprovalWorkflow.sql` against an existing database.

## 6. HR workspace

- A Super Admin grants or removes HR access from Admin → User management.
- HR access is stored as an ASP.NET Identity role (`HR`), not inferred from the `JobRole` field.
- The HR workspace includes employee directory, team performance snapshot, and task time reports.
- HR reports are operational indicators only. They do not measure task complexity or quality and must not be used alone for compensation or employment decisions.
