/* Legacy compatibility script. New installations get these columns from the EF model. */
IF COL_LENGTH('dbo.Tasks', 'ReviewApproved') IS NULL
    ALTER TABLE dbo.Tasks ADD ReviewApproved bit NOT NULL CONSTRAINT DF_Tasks_ReviewApproved DEFAULT (0);
IF COL_LENGTH('dbo.Tasks', 'ReviewApprovedById') IS NULL
    ALTER TABLE dbo.Tasks ADD ReviewApprovedById nvarchar(450) NULL;
IF COL_LENGTH('dbo.Tasks', 'ReviewApprovedAt') IS NULL
    ALTER TABLE dbo.Tasks ADD ReviewApprovedAt datetime2 NULL;
IF COL_LENGTH('dbo.Tasks', 'ApprovalFeedback') IS NULL
    ALTER TABLE dbo.Tasks ADD ApprovalFeedback nvarchar(1000) NULL;
GO
