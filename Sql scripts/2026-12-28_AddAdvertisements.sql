/* =====================================================================
   2026-12-28_AddAdvertisements.sql
   Thêm quảng cáo trên các trang công khai cho CSDL đã tạo từ InitDatabase.sql bản cũ:
   - AdSlots (10 vị trí), Advertisements, AdvertisementPlacements.
   - 10 vị trí với số quảng cáo hiện cùng lúc mặc định (quản trị viên đổi được trong trang Quản lý quảng cáo).

   Chạy lại được: chỉ tạo bảng / thêm dòng khi chưa có.
       sqlcmd -S <server> -E -I -f 65001 -b -i "2026-12-28_AddAdvertisements.sql"
   ===================================================================== */

USE RecruitmentPortal;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.AdSlots', N'U') IS NULL
BEGIN
    -- AdSlots: Vị trí quảng cáo trên các trang công khai. Mã 1-10 cố định, khớp Constants/AdPositions.cs.
    CREATE TABLE dbo.AdSlots (
        Code        TINYINT  NOT NULL,  -- 1-3 Trang chủ, 4-6 Danh sách việc làm, 7-9 Chi tiết việc làm, 10 Trang thông tin
        MaxVisible  TINYINT  NOT NULL CONSTRAINT DF_AdSlots_MaxVisible DEFAULT (1),  -- Số quảng cáo hiện cùng lúc; 0 = tắt vị trí
        CONSTRAINT PK_AdSlots PRIMARY KEY (Code),
        CONSTRAINT CK_AdSlots_Code CHECK (Code BETWEEN 1 AND 10),
        -- Vị trí 1 và 4 là dải mỏng, chỉ đủ chỗ cho 1 quảng cáo
        CONSTRAINT CK_AdSlots_MaxVisible CHECK (MaxVisible <= CASE WHEN Code IN (1, 4) THEN 1 ELSE 3 END)
    );

    -- Advertisements: Quảng cáo do quản trị viên tạo.
    CREATE TABLE dbo.Advertisements (
        Id              UNIQUEIDENTIFIER NOT NULL,  -- Khóa chính (UUIDv7 do ứng dụng sinh)
        Format          TINYINT        NOT NULL,  -- Dạng quảng cáo. 1 Ảnh và chữ, 2 Chỉ ảnh
        Title           NVARCHAR(60)   NOT NULL,  -- Tiêu đề (dạng 1) hoặc tên gọi nội bộ (dạng 2)
        SponsorName     NVARCHAR(80)   NOT NULL,  -- Đơn vị quảng cáo
        Description     NVARCHAR(120)  NULL,  -- Mô tả ngắn (dạng 1)
        ButtonText      NVARCHAR(24)   NULL,  -- Chữ trên nút (dạng 1)
        ImageUrl        NVARCHAR(500)  NULL,  -- Ảnh 16:9 (dạng 1)
        WideImageUrl    NVARCHAR(500)  NULL,  -- Banner ngang 4:1 (dạng 2)
        SquareImageUrl  NVARCHAR(500)  NULL,  -- Banner vuông 1:1 (dạng 2)
        ImageAlt        NVARCHAR(120)  NULL,  -- Nội dung chữ trong banner, cho trình đọc màn hình (dạng 2)
        TargetUrl       NVARCHAR(500)  NOT NULL,  -- Trang mở ra khi bấm (http / https)
        StartDate       DATE           NOT NULL,  -- Ngày bắt đầu (giờ Việt Nam)
        EndDate         DATE           NOT NULL,  -- Ngày cuối cùng còn hiện (giờ Việt Nam)
        IsEnabled       BIT            NOT NULL CONSTRAINT DF_Advertisements_IsEnabled DEFAULT (1),  -- 0 = tạm dừng
        ViewCount       INT            NOT NULL CONSTRAINT DF_Advertisements_ViewCount DEFAULT (0),  -- Tổng lượt xem
        ClickCount      INT            NOT NULL CONSTRAINT DF_Advertisements_ClickCount DEFAULT (0),  -- Tổng lượt bấm
        CreatedAt       DATETIME2(0)   NOT NULL CONSTRAINT DF_Advertisements_CreatedAt DEFAULT (SYSUTCDATETIME()),  -- Thời điểm tạo (UTC)
        UpdatedAt       DATETIME2(0)   NULL,  -- Thời điểm cập nhật gần nhất (UTC)
        CONSTRAINT PK_Advertisements PRIMARY KEY (Id),
        CONSTRAINT CK_Advertisements_Format CHECK (Format BETWEEN 1 AND 2),
        CONSTRAINT CK_Advertisements_Dates CHECK (EndDate >= StartDate),
        CONSTRAINT CK_Advertisements_Counts CHECK (ViewCount >= 0 AND ClickCount >= 0),
        CONSTRAINT CK_Advertisements_TargetUrl CHECK (TargetUrl LIKE N'http://%' OR TargetUrl LIKE N'https://%'),
        -- Mỗi dạng phải có đủ ảnh và chữ để hiện được
        CONSTRAINT CK_Advertisements_Content CHECK (
            (Format = 1 AND ImageUrl IS NOT NULL AND Description IS NOT NULL AND ButtonText IS NOT NULL)
            OR (Format = 2 AND WideImageUrl IS NOT NULL AND SquareImageUrl IS NOT NULL AND ImageAlt IS NOT NULL))
    );
    CREATE INDEX IX_Advertisements_EndDate ON dbo.Advertisements (EndDate, StartDate) INCLUDE (IsEnabled);

    -- AdvertisementPlacements: Quảng cáo được chọn cho những vị trí nào (nhiều-nhiều Advertisements - AdSlots).
    CREATE TABLE dbo.AdvertisementPlacements (
        AdvertisementId  UNIQUEIDENTIFIER NOT NULL,  -- Quảng cáo
        SlotCode         TINYINT          NOT NULL,  -- Vị trí
        CONSTRAINT PK_AdvertisementPlacements PRIMARY KEY (AdvertisementId, SlotCode),
        CONSTRAINT FK_AdvertisementPlacements_Advertisements FOREIGN KEY (AdvertisementId) REFERENCES dbo.Advertisements (Id) ON DELETE CASCADE,
        CONSTRAINT FK_AdvertisementPlacements_AdSlots FOREIGN KEY (SlotCode) REFERENCES dbo.AdSlots (Code)
    );
    CREATE INDEX IX_AdvertisementPlacements_SlotCode ON dbo.AdvertisementPlacements (SlotCode);

    PRINT N'Đã tạo các bảng quảng cáo.';
END;
GO

-- Vị trí đã có thì giữ nguyên số lượng quản trị viên đã đặt
MERGE dbo.AdSlots AS t
USING (VALUES (1, 1), (2, 1), (3, 2), (4, 1), (5, 1), (6, 1), (7, 1), (8, 1), (9, 1), (10, 1)) AS s (Code, MaxVisible)
ON t.Code = s.Code
WHEN NOT MATCHED BY TARGET THEN INSERT (Code, MaxVisible) VALUES (s.Code, s.MaxVisible);
GO
