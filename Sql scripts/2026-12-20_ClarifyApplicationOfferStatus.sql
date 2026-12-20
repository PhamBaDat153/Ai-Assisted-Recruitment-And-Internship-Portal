USE RecruitmentPortal;
GO

UPDATE dbo.ApplicationStatuses
SET NameVi = N'Đã gửi đề nghị nhận việc',
    NameEn = N'Job offer sent'
WHERE Code = 'OFFERED' AND NameVi = N'Đã đề nghị';
GO
