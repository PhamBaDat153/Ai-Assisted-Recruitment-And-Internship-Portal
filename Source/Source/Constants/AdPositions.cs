namespace Source.Constants
{
    // Advertisements.Format
    public static class AdFormats
    {
        public const byte Mixed = 1;   // ảnh, tiêu đề, mô tả và nút
        public const byte Image = 2;   // banner đã thiết kế sẵn
    }

    // Trang công khai có quảng cáo.
    public static class AdPages
    {
        public const string Home = "home";
        public const string JobList = "list";
        public const string JobDetail = "detail";
        public const string Info = "info";
    }

    // Cách trình bày một vị trí; dùng làm giá trị data-layout trong wwwroot/css/promotions.css.
    public static class AdLayouts
    {
        public const string Strip = "strip"; // dải mỏng một dòng
        public const string Wide = "wide";   // khối lớn, ảnh bên phải
        public const string Row = "row";     // nằm giữa lưới tin, ảnh bên trái
        public const string Long = "long";   // dưới nội dung tin
        public const string Side = "side";   // thẻ ở cột phải
    }

    public sealed record AdPosition(byte Code, string Name, string Layout)
    {
        // Dải mỏng chỉ đủ chỗ cho một quảng cáo dạng ảnh và chữ.
        public bool IsStrip => Layout == AdLayouts.Strip;
        public int Capacity => IsStrip ? 1 : 3;
    }

    public sealed record AdPageGroup(string Key, string Name, IReadOnlyList<AdPosition> Positions);

    // 10 vị trí quảng cáo (khớp bảng AdSlots). Số quảng cáo hiện cùng lúc do quản trị viên đặt, lưu ở AdSlots.MaxVisible.
    public static class AdPositions
    {
        public static readonly IReadOnlyList<AdPageGroup> Pages = new AdPageGroup[]
        {
            new(AdPages.Home, "Trang chủ", new AdPosition[]
            {
                new(1, "Dưới dải số liệu", AdLayouts.Strip),
                new(2, "Sau Việc làm mới nhất", AdLayouts.Wide),
                new(3, "Sau Công ty đang tuyển", AdLayouts.Wide),
            }),
            new(AdPages.JobList, "Danh sách việc làm", new AdPosition[]
            {
                new(4, "Trên danh sách tin", AdLayouts.Strip),
                new(5, "Sau 6 tin đầu của mỗi trang", AdLayouts.Row),
                new(6, "Dưới phần chuyển trang", AdLayouts.Wide),
            }),
            new(AdPages.JobDetail, "Chi tiết việc làm", new AdPosition[]
            {
                new(7, "Dưới nội dung tin", AdLayouts.Long),
                new(8, "Cột phải, sau Thông tin chung", AdLayouts.Side),
                new(9, "Cuối cột phải", AdLayouts.Side),
            }),
            new(AdPages.Info, "Trang thông tin", new AdPosition[]
            {
                new(10, "Cuối bài Về chúng tôi, Nhà tuyển dụng, Câu hỏi thường gặp", AdLayouts.Wide),
            }),
        };

        public static readonly IReadOnlyList<AdPosition> All = Pages.SelectMany(page => page.Positions).ToList();

        public static AdPosition? Find(byte code) => All.FirstOrDefault(position => position.Code == code);

        public static AdPageGroup PageOf(byte code) =>
            Pages.First(page => page.Positions.Any(position => position.Code == code));
    }
}
