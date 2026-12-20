USE RecruitmentPortal;
GO

-- Mức phù hợp AI tối thiểu (1-100) nhà tuyển dụng đặt cho tin; NULL = không yêu cầu.
IF COL_LENGTH(N'dbo.JobPostings', N'MinAiMatchScore') IS NULL
    ALTER TABLE dbo.JobPostings ADD MinAiMatchScore TINYINT NULL;
GO

IF OBJECT_ID(N'dbo.CK_JobPostings_MinAiMatchScore', N'C') IS NULL
    ALTER TABLE dbo.JobPostings ADD CONSTRAINT CK_JobPostings_MinAiMatchScore
        CHECK (MinAiMatchScore IS NULL OR MinAiMatchScore BETWEEN 1 AND 100);
GO
