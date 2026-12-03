/* Apply once to an existing TaskFlow SQL Server database before deploying this version. */
IF COL_LENGTH('dbo.Tasks', 'TeamId') IS NULL
    ALTER TABLE dbo.Tasks ADD TeamId int NULL;
GO
IF COL_LENGTH('dbo.Tasks', 'ReviewApproved') IS NULL
    ALTER TABLE dbo.Tasks ADD ReviewApproved bit NOT NULL CONSTRAINT DF_Tasks_ReviewApproved DEFAULT (0);
IF COL_LENGTH('dbo.Tasks', 'ReviewApprovedById') IS NULL
    ALTER TABLE dbo.Tasks ADD ReviewApprovedById nvarchar(450) NULL;
IF COL_LENGTH('dbo.Tasks', 'ReviewApprovedAt') IS NULL
    ALTER TABLE dbo.Tasks ADD ReviewApprovedAt datetime2 NULL;
IF COL_LENGTH('dbo.Tasks', 'ApprovalFeedback') IS NULL
    ALTER TABLE dbo.Tasks ADD ApprovalFeedback nvarchar(1000) NULL;
GO
IF COL_LENGTH('dbo.Tasks', 'RowVersion') IS NULL
    ALTER TABLE dbo.Tasks ADD RowVersion rowversion NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Tasks_Teams_TeamId')
    ALTER TABLE dbo.Tasks ADD CONSTRAINT FK_Tasks_Teams_TeamId
        FOREIGN KEY (TeamId) REFERENCES dbo.Teams(Id) ON DELETE NO ACTION;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tasks_TeamId' AND object_id = OBJECT_ID('dbo.Tasks'))
    CREATE INDEX IX_Tasks_TeamId ON dbo.Tasks(TeamId);
GO
/* Existing rows keep TeamId NULL until an Admin assigns a responsible team in Task Details. */
/* Old OwnerApproved columns, if present, are intentionally left untouched for safe rollback. */
