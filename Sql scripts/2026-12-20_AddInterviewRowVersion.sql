USE RecruitmentPortal;
GO

IF COL_LENGTH(N'dbo.Interviews', N'RowVersion') IS NULL
    ALTER TABLE dbo.Interviews ADD RowVersion ROWVERSION NOT NULL;
GO
