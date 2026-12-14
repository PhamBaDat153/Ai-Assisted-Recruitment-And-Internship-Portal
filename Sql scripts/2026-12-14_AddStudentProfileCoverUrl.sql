-- Thêm cột ảnh bìa cho hồ sơ sinh viên (chạy một lần trên CSDL đã tạo từ InitDatabase.sql cũ).
-- An toàn khi chạy lại: chỉ thêm cột nếu chưa có.
IF COL_LENGTH('dbo.StudentProfiles', 'CoverUrl') IS NULL
BEGIN
    ALTER TABLE dbo.StudentProfiles
        ADD CoverUrl VARCHAR(500) NULL;  -- Đường dẫn ảnh bìa hồ sơ
END
GO
