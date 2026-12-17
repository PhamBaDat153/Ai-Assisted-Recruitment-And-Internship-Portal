using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ công ty: đăng ký, cập nhật thông tin, và quy trình xác minh của quản trị viên
    /// (gửi duyệt -> duyệt / từ chối -> đình chỉ -> khôi phục).
    /// </summary>
    public interface ICompanyService
    {
        // Lấy công ty kèm ngành, tỉnh, phường. Trả về null nếu không có hoặc đã xóa.
        Task<Company?> GetDetailAsync(Guid id);

        // Lấy các công ty do một tài khoản đăng ký.
        Task<List<Company>> GetByCreatorAsync(Guid userId);

        // Nhà tuyển dụng đăng ký công ty mới: tạo công ty, gửi yêu cầu xác minh và trở thành chủ sở hữu.
        // "companyData" chứa thông tin nhập từ form; các cột hệ thống (Id, trạng thái, ...) do service tự gán.
        Task<Company> RegisterAsync(Company companyData, Guid employerUserId);

        // Thành viên đang hoạt động của công ty cập nhật thông tin công ty (không đổi được mã số thuế).
        Task UpdateAsync(Guid companyId, Company companyData, Guid actingEmployerProfileId);

        // Xóa mềm công ty.
        Task DeleteAsync(Guid companyId);

        // Gửi lại yêu cầu xác minh sau khi bị từ chối.
        Task ResubmitAsync(Guid companyId, string? documentUrl);

        // Lấy hàng đợi công ty chờ xác minh (cho quản trị viên).
        Task<List<Company>> GetPendingVerificationAsync();

        // Tìm công ty cho trang quản trị: lọc theo trạng thái (null = tất cả) và tên / mã số thuế.
        Task<List<Company>> SearchForAdminAsync(byte? verificationStatus, string? keyword, int take = 200);

        // Đếm số công ty theo từng trạng thái xác minh (dùng cho các tab lọc).
        Task<Dictionary<byte, int>> CountByVerificationStatusAsync();

        // Lấy lịch sử xác minh của một công ty.
        Task<List<CompanyVerification>> GetVerificationHistoryAsync(Guid companyId);

        // Quản trị viên duyệt công ty.
        Task ApproveAsync(Guid companyId, Guid adminUserId);

        // Quản trị viên từ chối công ty (bắt buộc có lý do).
        Task RejectAsync(Guid companyId, Guid adminUserId, string reason);

        // Quản trị viên đình chỉ công ty (bắt buộc có lý do). Mọi tin đang đăng của công ty bị đóng.
        Task SuspendAsync(Guid companyId, Guid adminUserId, string reason);

        // Quản trị viên khôi phục công ty đã bị đình chỉ.
        Task ReinstateAsync(Guid companyId, Guid adminUserId);
    }
}
