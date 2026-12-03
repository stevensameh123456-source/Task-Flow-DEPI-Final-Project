/*
  TaskFlow additive schema upgrade for Priority 1-3 enhancements.
  Run against a BACKUP of TaskFlowDb first. This script is intentionally additive:
  it does not drop, rename, or rewrite existing tables/data.
  Compatible with SQL Server. Existing application features remain intact.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.Tasks', 'Priority') IS NULL
    ALTER TABLE dbo.Tasks ADD Priority int NOT NULL CONSTRAINT DF_Tasks_Priority DEFAULT (1);
IF COL_LENGTH('dbo.Tasks', 'Swimlane') IS NULL
    ALTER TABLE dbo.Tasks ADD Swimlane nvarchar(80) NULL;
IF COL_LENGTH('dbo.Tasks', 'IsMilestone') IS NULL
    ALTER TABLE dbo.Tasks ADD IsMilestone bit NOT NULL CONSTRAINT DF_Tasks_IsMilestone DEFAULT (0);
IF COL_LENGTH('dbo.BoardColumns', 'WipLimit') IS NULL
    ALTER TABLE dbo.BoardColumns ADD WipLimit int NULL;
IF COL_LENGTH('dbo.Comments', 'ParentCommentId') IS NULL
    ALTER TABLE dbo.Comments ADD ParentCommentId int NULL;

IF OBJECT_ID('dbo.TaskLabels','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskLabels(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaskLabels PRIMARY KEY,
  WorkspaceId int NOT NULL, Name nvarchar(60) NOT NULL, Color nvarchar(7) NOT NULL CONSTRAINT DF_TaskLabels_Color DEFAULT('#6366f1'),
  CreatedById nvarchar(450) NOT NULL, CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TaskLabels_CreatedAt DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_TaskLabels_Workspaces FOREIGN KEY(WorkspaceId) REFERENCES dbo.Workspaces(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX UX_TaskLabels_Workspace_Name ON dbo.TaskLabels(WorkspaceId,Name);
END;
IF OBJECT_ID('dbo.TaskLabelLinks','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskLabelLinks(
  TaskItemId int NOT NULL, TaskLabelId int NOT NULL,
  CONSTRAINT PK_TaskLabelLinks PRIMARY KEY(TaskItemId,TaskLabelId),
  CONSTRAINT FK_TaskLabelLinks_Tasks FOREIGN KEY(TaskItemId) REFERENCES dbo.Tasks(Id) ON DELETE CASCADE,
  CONSTRAINT FK_TaskLabelLinks_Labels FOREIGN KEY(TaskLabelId) REFERENCES dbo.TaskLabels(Id) ON DELETE CASCADE
 );
END;
IF OBJECT_ID('dbo.TaskAssignees','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskAssignees(
  TaskItemId int NOT NULL, UserId nvarchar(450) NOT NULL, IsPrimary bit NOT NULL CONSTRAINT DF_TaskAssignees_Primary DEFAULT(0),
  AssignedAtUtc datetime2 NOT NULL CONSTRAINT DF_TaskAssignees_AssignedAt DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT PK_TaskAssignees PRIMARY KEY(TaskItemId,UserId),
  CONSTRAINT FK_TaskAssignees_Tasks FOREIGN KEY(TaskItemId) REFERENCES dbo.Tasks(Id) ON DELETE CASCADE
 );
END;
IF OBJECT_ID('dbo.TaskChecklistItems','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskChecklistItems(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaskChecklistItems PRIMARY KEY,
  TaskItemId int NOT NULL, Text nvarchar(300) NOT NULL, IsCompleted bit NOT NULL CONSTRAINT DF_Checklist_Completed DEFAULT(0),
  Position int NOT NULL CONSTRAINT DF_Checklist_Position DEFAULT(0), CreatedById nvarchar(450) NOT NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Checklist_Created DEFAULT(SYSUTCDATETIME()), CompletedAtUtc datetime2 NULL,
  CONSTRAINT FK_Checklist_Tasks FOREIGN KEY(TaskItemId) REFERENCES dbo.Tasks(Id) ON DELETE CASCADE
 );
 CREATE INDEX IX_Checklist_Task_Position ON dbo.TaskChecklistItems(TaskItemId,Position);
END;
IF OBJECT_ID('dbo.TaskCustomFields','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskCustomFields(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaskCustomFields PRIMARY KEY, WorkspaceId int NOT NULL,
  Name nvarchar(80) NOT NULL, FieldType nvarchar(20) NOT NULL CONSTRAINT DF_CustomField_Type DEFAULT('Text'),
  IsRequired bit NOT NULL CONSTRAINT DF_CustomField_Required DEFAULT(0), Position int NOT NULL CONSTRAINT DF_CustomField_Position DEFAULT(0),
  CONSTRAINT FK_CustomFields_Workspaces FOREIGN KEY(WorkspaceId) REFERENCES dbo.Workspaces(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX UX_CustomFields_Workspace_Name ON dbo.TaskCustomFields(WorkspaceId,Name);
END;
IF OBJECT_ID('dbo.TaskCustomFieldValues','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskCustomFieldValues(
  TaskItemId int NOT NULL, TaskCustomFieldId int NOT NULL, Value nvarchar(2000) NULL,
  CONSTRAINT PK_TaskCustomFieldValues PRIMARY KEY(TaskItemId,TaskCustomFieldId),
  CONSTRAINT FK_CustomValues_Tasks FOREIGN KEY(TaskItemId) REFERENCES dbo.Tasks(Id) ON DELETE CASCADE,
  CONSTRAINT FK_CustomValues_Fields FOREIGN KEY(TaskCustomFieldId) REFERENCES dbo.TaskCustomFields(Id) ON DELETE CASCADE
 );
END;
IF OBJECT_ID('dbo.TaskDependencies','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskDependencies(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaskDependencies PRIMARY KEY,
  PredecessorTaskId int NOT NULL, SuccessorTaskId int NOT NULL, Type int NOT NULL CONSTRAINT DF_TaskDependency_Type DEFAULT(0),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TaskDependency_Created DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_TaskDependencies_Predecessor FOREIGN KEY(PredecessorTaskId) REFERENCES dbo.Tasks(Id),
  CONSTRAINT FK_TaskDependencies_Successor FOREIGN KEY(SuccessorTaskId) REFERENCES dbo.Tasks(Id),
  CONSTRAINT CK_TaskDependencies_NoSelf CHECK(PredecessorTaskId <> SuccessorTaskId)
 );
 CREATE UNIQUE INDEX UX_TaskDependencies_Pair ON dbo.TaskDependencies(PredecessorTaskId,SuccessorTaskId);
END;
IF OBJECT_ID('dbo.TaskPresences','U') IS NULL
BEGIN
 CREATE TABLE dbo.TaskPresences(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaskPresences PRIMARY KEY, ProjectId int NOT NULL, UserId nvarchar(450) NOT NULL,
  LastSeenAtUtc datetime2 NOT NULL CONSTRAINT DF_TaskPresence_LastSeen DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_TaskPresences_Projects FOREIGN KEY(ProjectId) REFERENCES dbo.Projects(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX UX_TaskPresences_Project_User ON dbo.TaskPresences(ProjectId,UserId);
END;
IF OBJECT_ID('dbo.ProjectMilestones','U') IS NULL
BEGIN
 CREATE TABLE dbo.ProjectMilestones(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectMilestones PRIMARY KEY, ProjectId int NOT NULL,
  Name nvarchar(150) NOT NULL, DueDate datetime2 NOT NULL, Description nvarchar(1000) NULL,
  CONSTRAINT FK_ProjectMilestones_Projects FOREIGN KEY(ProjectId) REFERENCES dbo.Projects(Id) ON DELETE CASCADE
 );
 CREATE INDEX IX_ProjectMilestones_Project_DueDate ON dbo.ProjectMilestones(ProjectId,DueDate);
END;

COMMIT TRANSACTION;
