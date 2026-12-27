using Source.Models.ViewModels;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Tổng hợp số liệu cho trang Tổng quan tuyển dụng.
    /// </summary>
    public interface IEmployerDashboardService
    {
        // Lấy dashboard của tài khoản nhà tuyển dụng. periodKey: "4w" | "3m" | "6m".
        // Chưa có công ty / công ty chưa được duyệt: chỉ trả về bước cần hoàn tất, không có số liệu.
        Task<EmployerDashboardViewModel> GetAsync(Guid userId, string? periodKey);

        // Mọi ứng viên nộp đơn vào công ty trong kỳ (mới nộp trước), để xuất Excel.
        // Email và số điện thoại chỉ có khi sinh viên cho phép chia sẻ.
        Task<List<ExportApplicant>> GetApplicantsAsync(Guid companyId, DashboardPeriod period);
    }
}
