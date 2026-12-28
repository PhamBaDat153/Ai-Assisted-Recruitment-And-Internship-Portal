using Source.Models.ViewModels;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Tổng hợp dữ liệu cho trang chủ công khai.
    /// </summary>
    public interface ILandingPageService
    {
        // studentUserId: tài khoản sinh viên đang đăng nhập (để gợi ý theo CV); null với khách và vai trò khác.
        Task<LandingPageViewModel> GetAsync(Guid? studentUserId, bool isAuthenticated);

        // Ngành và tỉnh đang có tin nhận hồ sơ, kèm số tin.
        Task<LandingTopics> GetTopicsAsync();

        // Công ty đã xác minh, công ty có nhiều tin đang tuyển đứng trước.
        Task<CompanyDirectoryViewModel> GetCompanyDirectoryAsync(int page);

        // Mọi tin đang nhận hồ sơ (cho sitemap.xml).
        Task<List<OpenJobLink>> GetOpenJobLinksAsync();
    }
}
