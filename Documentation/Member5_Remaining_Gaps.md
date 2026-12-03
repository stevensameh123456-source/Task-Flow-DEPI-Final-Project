# Member 5 – Remaining gaps after this follow-up

The following items are intentionally marked as incomplete rather than described as production-ready:

| Area | Current state | Remaining work |
|---|---|---|
| Admin Panel | User activation, job-title assignment, system settings, usage counts and JSON/CSV export exist | Add full team administration and stronger settings validation/audit history |
| Billing & subscriptions | UI/placeholder only | No payment provider, invoices, subscription lifecycle or enforcement of paid limits |
| Global search | Searches accessible projects, tasks and comments | Search ranking, pagination and performance optimization for large workspaces |
| Advanced filters | Status, text, assigned-to-me and overdue filters; saved filters persist | Add assignee selection, date ranges, priority and labels after those fields are modeled |
| Archive/restore | Project and task archive/restore paths exist | Add retention policy and archived-project discovery UX |
| Activity log | Explicit audit events cover core workspace/project/task/member/team actions; this follow-up adds comments, attachments, time tracking and approval decisions | Not every read/system event is audited; add structured before/after diffs and Excel/PDF export if required |
| Gantt | Timeline view exists | Drag-to-reschedule, dependency modeling and critical-path calculation are not implemented |
| Automation | Existing event rules run automatically | No visual rule builder, webhook management or retry/dead-letter dashboard |
| Dashboard widgets | Existing preferences are browser-local | Persist widget layout per user across devices |
| Accessibility | Skip link, labels and responsive styles exist | A full WCAG 2.1 AA keyboard/screen-reader/contrast audit and remediation are still required |
| Backup | JSON export exists | It is an export, not a restorable transactional backup; implement verified restore and scheduled backup separately |

A successful local Visual Studio build and end-to-end test against the user's database are still required before deployment. No claim of a completed WCAG audit, real billing, or production backup is made.
