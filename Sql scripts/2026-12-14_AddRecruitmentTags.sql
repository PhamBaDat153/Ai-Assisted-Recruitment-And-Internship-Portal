/* =====================================================================
   2026-12-14_AddRecruitmentTags.sql
   Thêm tag tuyển dụng cho CSDL đã tạo từ InitDatabase.sql bản cũ:
   - Bảng RecruitmentTags (danh mục) và 2 bảng nhiều-nhiều JobPostingTags, CVTags.
   - Danh mục 14 tag (giống SeedData.sql, phần 2).
   - Dữ liệu mẫu: gắn tag cho tin tuyển dụng và CV demo đang có, rồi bổ sung tag cho
     các CV đã nộp hồ sơ để mọi hồ sơ cũ đều thỏa luật mới.

   Luật: CV chỉ nộp được vào tin có ít nhất một tag trùng với CV
         (tin chưa gắn tag thì nhận mọi CV). Ứng dụng kiểm tra luật này khi nộp hồ sơ.

   Chạy lại được: chỉ tạo bảng / thêm dòng khi chưa có.
       sqlcmd -S <server> -E -I -f 65001 -i "2026-12-14_AddRecruitmentTags.sql"
   ===================================================================== */

USE RecruitmentPortal;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------------
   1. Bảng
   --------------------------------------------------------------------- */

IF OBJECT_ID(N'dbo.RecruitmentTags', N'U') IS NULL
BEGIN
    -- RecruitmentTags: Danh mục tag tuyển dụng (nhóm ngành nghề), gắn cho tin tuyển dụng và CV.
    CREATE TABLE dbo.RecruitmentTags (
        Id              UNIQUEIDENTIFIER NOT NULL,  -- Khóa chính (UUIDv7 do ứng dụng sinh)
        Code            VARCHAR(30)    NOT NULL,  -- Mã định danh (viết hoa, không dấu), dùng trong URL bộ lọc
        NameVi          NVARCHAR(100)  NOT NULL,  -- Tên tiếng Việt
        NameEn          NVARCHAR(100)  NOT NULL,  -- Tên tiếng Anh
        SortOrder       SMALLINT       NOT NULL CONSTRAINT DF_RecruitmentTags_SortOrder DEFAULT (0),  -- Thứ tự hiển thị trong bộ lọc
        IsActive        BIT            NOT NULL CONSTRAINT DF_RecruitmentTags_IsActive DEFAULT (1),  -- Còn dùng để gắn mới hay không
        CreatedAt       DATETIME2(0)   NOT NULL CONSTRAINT DF_RecruitmentTags_CreatedAt DEFAULT (SYSUTCDATETIME()),  -- Thời điểm tạo (UTC)
        CONSTRAINT PK_RecruitmentTags PRIMARY KEY (Id),
        CONSTRAINT UQ_RecruitmentTags_Code UNIQUE (Code),
        CONSTRAINT CK_RecruitmentTags_Code CHECK (Code NOT LIKE '%[^A-Z0-9_]%' COLLATE Latin1_General_BIN)
    );
    PRINT N'Đã tạo bảng RecruitmentTags.';
END;

IF OBJECT_ID(N'dbo.JobPostingTags', N'U') IS NULL
BEGIN
    -- JobPostingTags: Tag tuyển dụng của tin (nhiều-nhiều JobPostings - RecruitmentTags).
    CREATE TABLE dbo.JobPostingTags (
        JobPostingId  UNIQUEIDENTIFIER NOT NULL,  -- Tin tuyển dụng
        TagId         UNIQUEIDENTIFIER NOT NULL,  -- Tag tuyển dụng
        CONSTRAINT PK_JobPostingTags PRIMARY KEY (JobPostingId, TagId),
        CONSTRAINT FK_JobPostingTags_JobPostings FOREIGN KEY (JobPostingId) REFERENCES dbo.JobPostings (Id) ON DELETE CASCADE,
        CONSTRAINT FK_JobPostingTags_RecruitmentTags FOREIGN KEY (TagId) REFERENCES dbo.RecruitmentTags (Id)
    );
    CREATE INDEX IX_JobPostingTags_TagId ON dbo.JobPostingTags (TagId);
    PRINT N'Đã tạo bảng JobPostingTags.';
END;

IF OBJECT_ID(N'dbo.CVTags', N'U') IS NULL
BEGIN
    -- CVTags: Tag tuyển dụng của từng phiên bản CV (nhiều-nhiều CVs - RecruitmentTags).
    CREATE TABLE dbo.CVTags (
        CVId    UNIQUEIDENTIFIER NOT NULL,  -- Phiên bản CV
        TagId   UNIQUEIDENTIFIER NOT NULL,  -- Tag tuyển dụng
        CONSTRAINT PK_CVTags PRIMARY KEY (CVId, TagId),
        CONSTRAINT FK_CVTags_CVs FOREIGN KEY (CVId) REFERENCES dbo.CVs (Id) ON DELETE CASCADE,
        CONSTRAINT FK_CVTags_RecruitmentTags FOREIGN KEY (TagId) REFERENCES dbo.RecruitmentTags (Id)
    );
    CREATE INDEX IX_CVTags_TagId ON dbo.CVTags (TagId);
    PRINT N'Đã tạo bảng CVTags.';
END;
GO

/* ---------------------------------------------------------------------
   2. Danh mục tag + dữ liệu mẫu
   --------------------------------------------------------------------- */

BEGIN TRANSACTION;

-- ---------------------------------------------------------------- RecruitmentTags (tag tuyển dụng theo nhóm ngành)
MERGE dbo.RecruitmentTags AS t
USING (VALUES
    ('0193a000-0000-7000-8000-000000000601', 'LAP_TRINH',   N'Lập trình phần mềm',        N'Software development',     1),
    ('0193a000-0000-7000-8000-000000000602', 'KIEM_THU',    N'Kiểm thử phần mềm',         N'Software testing',         2),
    ('0193a000-0000-7000-8000-000000000603', 'DU_LIEU_AI',  N'Dữ liệu và AI',             N'Data and AI',              3),
    ('0193a000-0000-7000-8000-000000000604', 'THIET_KE',    N'Thiết kế UI/UX',            N'UI/UX design',             4),
    ('0193a000-0000-7000-8000-000000000605', 'MARKETING',   N'Marketing',                 N'Marketing',                5),
    ('0193a000-0000-7000-8000-000000000606', 'TMDT',        N'Thương mại điện tử',        N'E-commerce',               6),
    ('0193a000-0000-7000-8000-000000000607', 'KINH_DOANH',  N'Kinh doanh - Bán hàng',     N'Sales',                    7),
    ('0193a000-0000-7000-8000-000000000608', 'KE_TOAN',     N'Kế toán - Kiểm toán',       N'Accounting and audit',     8),
    ('0193a000-0000-7000-8000-000000000609', 'TAI_CHINH',   N'Tài chính - Ngân hàng',     N'Finance and banking',      9),
    ('0193a000-0000-7000-8000-000000000610', 'LOGISTICS',   N'Xuất nhập khẩu - Logistics', N'Import-export and logistics', 10),
    ('0193a000-0000-7000-8000-000000000611', 'CO_KHI',      N'Cơ khí - Sản xuất',         N'Mechanical engineering',   11),
    ('0193a000-0000-7000-8000-000000000612', 'KHACH_SAN',   N'Du lịch - Khách sạn',       N'Hospitality and tourism',  12),
    ('0193a000-0000-7000-8000-000000000613', 'GIAO_DUC',    N'Giáo dục - Đào tạo',        N'Education',                13),
    ('0193a000-0000-7000-8000-000000000614', 'Y_DUOC',      N'Y tế - Dược',               N'Healthcare and pharmacy',  14)
) AS s (Id, Code, NameVi, NameEn, SortOrder)
ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET NameVi = s.NameVi, NameEn = s.NameEn, SortOrder = s.SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Code, NameVi, NameEn, SortOrder, IsActive) VALUES (s.Id, s.Code, s.NameVi, s.NameEn, s.SortOrder, 1);

-- Tin tuyển dụng demo: tiêu đề chứa tên vị trí của mẫu tin (xem #Tpl trong SeedData.sql)
SELECT v.RoleVi, tg.Id AS TagId
INTO #RoleTag
FROM (VALUES (N'Lập trình viên .NET', 'LAP_TRINH'), (N'Lập trình viên Java', 'LAP_TRINH'),
             (N'Lập trình viên Front-end (ReactJS)', 'LAP_TRINH'), (N'Lập trình viên Mobile (Flutter)', 'LAP_TRINH'),
             (N'Kiểm thử phần mềm (Tester)', 'KIEM_THU'), (N'Kiểm thử phần mềm (Tester)', 'LAP_TRINH'),
             (N'Chuyên viên Phân tích dữ liệu', 'DU_LIEU_AI'),
             (N'Kỹ sư AI / Machine Learning', 'DU_LIEU_AI'), (N'Kỹ sư AI / Machine Learning', 'LAP_TRINH'),
             (N'Thiết kế UI/UX', 'THIET_KE'),
             (N'Chuyên viên Digital Marketing', 'MARKETING'), (N'Chuyên viên Content Marketing', 'MARKETING'),
             (N'Chuyên viên Vận hành sàn TMĐT', 'TMDT'),
             (N'Kế toán tổng hợp', 'KE_TOAN'), (N'Trợ lý Kiểm toán', 'KE_TOAN'), (N'Chuyên viên Thẩm định tín dụng', 'TAI_CHINH'),
             (N'Nhân viên Xuất nhập khẩu', 'LOGISTICS'), (N'Nhân viên Quản lý kho', 'LOGISTICS'),
             (N'Kỹ sư Thiết kế cơ khí', 'CO_KHI'), (N'Nhân viên Lễ tân', 'KHACH_SAN'), (N'Trợ giảng Tiếng Anh', 'GIAO_DUC'),
             (N'Dược sĩ tư vấn', 'Y_DUOC'), (N'Nhân viên Kinh doanh', 'KINH_DOANH')) v (RoleVi, TagCode)
JOIN dbo.RecruitmentTags tg ON tg.Code = v.TagCode;

INSERT INTO dbo.JobPostingTags (JobPostingId, TagId)
SELECT DISTINCT tr.JobPostingId, rt.TagId
FROM dbo.JobPostingTranslations tr
JOIN #RoleTag rt ON tr.Title LIKE N'%' + rt.RoleVi + N'%'
WHERE tr.LanguageCode = 'vi'
  AND NOT EXISTS (SELECT 1 FROM dbo.JobPostingTags x WHERE x.JobPostingId = tr.JobPostingId AND x.TagId = rt.TagId);
PRINT CONCAT(N'JobPostingTags thêm: ', @@ROWCOUNT);

-- CV demo: tiêu đề "CV <định hướng> (tiếng ...)" (xem #Tr trong SeedData.sql)
SELECT v.Label, tg.Id AS TagId
INTO #LabelTag
FROM (VALUES (N'Lập trình viên', 'LAP_TRINH'), (N'Lập trình viên', 'KIEM_THU'),
             (N'Phân tích dữ liệu', 'DU_LIEU_AI'), (N'Phân tích dữ liệu', 'LAP_TRINH'),
             (N'Thiết kế', 'THIET_KE'),
             (N'Marketing', 'MARKETING'), (N'Marketing', 'TMDT'), (N'Marketing', 'KINH_DOANH'),
             (N'Kế toán - Tài chính', 'KE_TOAN'), (N'Kế toán - Tài chính', 'TAI_CHINH'),
             (N'Xuất nhập khẩu', 'LOGISTICS'), (N'Kỹ sư cơ khí', 'CO_KHI'),
             (N'Dịch vụ khách hàng', 'KHACH_SAN'), (N'Dịch vụ khách hàng', 'GIAO_DUC'),
             (N'Dịch vụ khách hàng', 'Y_DUOC'), (N'Dịch vụ khách hàng', 'KINH_DOANH')) v (Label, TagCode)
JOIN dbo.RecruitmentTags tg ON tg.Code = v.TagCode;

INSERT INTO dbo.CVTags (CVId, TagId)
SELECT DISTINCT cv.Id, lt.TagId
FROM dbo.CVs cv
JOIN #LabelTag lt ON cv.Title LIKE N'CV ' + lt.Label + N' (%'
WHERE cv.DeletedAt IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.CVTags x WHERE x.CVId = cv.Id AND x.TagId = lt.TagId);
PRINT CONCAT(N'CVTags thêm (theo định hướng): ', @@ROWCOUNT);

-- Hồ sơ đã nộp trước khi có luật tag: CV chưa có tag nào trùng với tin thì nhận thêm các tag của tin,
-- để dữ liệu cũ vẫn thỏa luật.
INSERT INTO dbo.CVTags (CVId, TagId)
SELECT DISTINCT a.CVId, jt.TagId
FROM dbo.Applications a
JOIN dbo.JobPostingTags jt ON jt.JobPostingId = a.JobPostingId
WHERE NOT EXISTS (SELECT 1 FROM dbo.JobPostingTags j2 JOIN dbo.CVTags c2 ON c2.TagId = j2.TagId
                  WHERE j2.JobPostingId = a.JobPostingId AND c2.CVId = a.CVId)
  AND NOT EXISTS (SELECT 1 FROM dbo.CVTags x WHERE x.CVId = a.CVId AND x.TagId = jt.TagId);
PRINT CONCAT(N'CVTags thêm (cho hồ sơ đã nộp): ', @@ROWCOUNT);

COMMIT TRANSACTION;

-- Kiểm tra: số hồ sơ vi phạm luật tag (phải bằng 0)
SELECT
    RecruitmentTags = (SELECT COUNT(*) FROM dbo.RecruitmentTags),
    JobPostingTags  = (SELECT COUNT(*) FROM dbo.JobPostingTags),
    CVTags          = (SELECT COUNT(*) FROM dbo.CVTags),
    ViolatingApplications = (SELECT COUNT(*) FROM dbo.Applications a
        WHERE EXISTS (SELECT 1 FROM dbo.JobPostingTags j WHERE j.JobPostingId = a.JobPostingId)
          AND NOT EXISTS (SELECT 1 FROM dbo.JobPostingTags j JOIN dbo.CVTags c ON c.TagId = j.TagId
                          WHERE j.JobPostingId = a.JobPostingId AND c.CVId = a.CVId));
GO

PRINT N'2026-12-14_AddRecruitmentTags.sql: hoàn tất.';
GO
