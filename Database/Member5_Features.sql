/* Run this script once against an EXISTING TaskFlow database before starting the updated application.
   Fresh databases created from the updated model already contain these tables. */
IF OBJECT_ID(N'dbo.ActivityLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ActivityLogs (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        Action NVARCHAR(120) NOT NULL,
        EntityType NVARCHAR(120) NOT NULL,
        EntityId INT NULL,
        Details NVARCHAR(MAX) NULL,
        WorkspaceId INT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_ActivityLogs_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_ActivityLogs_WorkspaceId_CreatedAtUtc ON dbo.ActivityLogs(WorkspaceId, CreatedAtUtc DESC);
END;

IF OBJECT_ID(N'dbo.TaskTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TaskTemplates (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        WorkspaceId INT NOT NULL,
        Name NVARCHAR(80) NOT NULL,
        Title NVARCHAR(150) NOT NULL,
        Description NVARCHAR(2000) NULL,
        EstimatedMinutes INT NULL,
        CreatedById NVARCHAR(450) NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_TaskTemplates_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_TaskTemplates_WorkspaceId_Name ON dbo.TaskTemplates(WorkspaceId, Name);
END;

IF OBJECT_ID(N'dbo.SavedTaskFilters', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SavedTaskFilters (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        Name NVARCHAR(80) NOT NULL,
        Query NVARCHAR(300) NULL,
        Status INT NULL,
        OnlyMine BIT NOT NULL CONSTRAINT DF_SavedTaskFilters_OnlyMine DEFAULT 0,
        OverdueOnly BIT NOT NULL CONSTRAINT DF_SavedTaskFilters_OverdueOnly DEFAULT 0,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_SavedTaskFilters_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_SavedTaskFilters_UserId ON dbo.SavedTaskFilters(UserId);
END;

IF OBJECT_ID(N'dbo.SystemSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SystemSettings (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Key] NVARCHAR(100) NOT NULL,
        [Value] NVARCHAR(MAX) NOT NULL,
        UpdatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_SystemSettings_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedById NVARCHAR(450) NULL
    );
    CREATE UNIQUE INDEX IX_SystemSettings_Key ON dbo.SystemSettings([Key]);
END;
