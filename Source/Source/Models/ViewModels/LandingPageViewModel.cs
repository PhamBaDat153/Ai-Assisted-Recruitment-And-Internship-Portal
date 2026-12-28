namespace Source.Models.ViewModels
{
    /// <summary>
    /// Dữ liệu trang chủ công khai (/). Mọi số liệu lấy từ CSDL.
    /// </summary>
    public class LandingPageViewModel
    {
        // Dải số liệu
        public int OpenJobCount { get; init; }
        public int VerifiedCompanyCount { get; init; }
        public int StudentCount { get; init; }
        public int ApplicationCount { get; init; }

        // Ngành và tỉnh đang có tin: dùng cho ô tìm kiếm, lối tắt và khối "Tìm việc theo ngành và địa điểm".
        public LandingTopics Topics { get; init; } = new(new(), new());
        public bool HasRemoteJobs { get; init; }

        // Tin mới đăng nhất và công ty đang tuyển nhiều nhất.
        public List<PublicJobCardViewModel> LatestJobs { get; init; } = new();
        public List<LandingCompanyItem> HiringCompanies { get; init; } = new();

        // Khối cạnh ô tìm kiếm: tin khớp CV mặc định, nếu không có thì là tin sắp hết hạn nộp.
        public List<PublicJobCardViewModel> HighlightJobs { get; init; } = new();
        public bool HighlightsMatchCv { get; init; }

        // Trạng thái CV của người xem, để hiện đúng lời nhắc.
        public LandingCvState CvState { get; init; }
    }

    public enum LandingCvState
    {
        Guest,          // chưa đăng nhập
        NotStudent,     // nhà tuyển dụng, quản trị viên
        NoCv,           // sinh viên chưa có CV mặc định
        NoCvData,       // CV chưa có kỹ năng hay tag nào
        NoMatch,        // CV có dữ liệu nhưng chưa có tin nào khớp
        Matched
    }

    // Ngành và tỉnh đang có tin nhận hồ sơ, nhiều tin nhất đứng trước.
    public sealed record LandingTopics(List<LandingIndustryItem> Industries, List<LandingProvinceItem> Provinces);

    public sealed record LandingIndustryItem(Guid Id, string Name, int OpenJobCount);

    public sealed record LandingProvinceItem(int Code, string Name, int OpenJobCount);

    // Trang danh sách công ty (/Companies).
    public sealed record CompanyDirectoryViewModel(List<CompanyDirectoryItem> Companies, int TotalCount, int CurrentPage, int TotalPages);

    public sealed record CompanyDirectoryItem(string Name, string Initials, string? LogoUrl, string IndustryName, string ProvinceName, int OpenJobCount);

    // Một tin đang mở, dùng cho sitemap.xml.
    public sealed record OpenJobLink(Guid Id, DateTime ModifiedAt);

    public sealed record LandingCompanyItem(string Name, string Initials, string? LogoUrl, string IndustryName, int OpenJobCount);
}
