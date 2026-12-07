using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ hồ sơ nhà tuyển dụng (EmployerProfile).
    /// </summary>
    public interface IEmployerProfileService
    {
        // Lấy hồ sơ của tài khoản đang đăng nhập. Trả về null nếu chưa tạo.
        Task<EmployerProfile?> GetByUserIdAsync(Guid userId);

        // Lấy hồ sơ theo Id. Trả về null nếu không có hoặc đã xóa.
        Task<EmployerProfile?> GetByIdAsync(Guid id);

        // Tạo hồ sơ cho tài khoản (mỗi tài khoản chỉ có một hồ sơ).
        Task<EmployerProfile> CreateAsync(Guid userId, string fullName, string? jobTitle, string? phoneNumber);

        // Cập nhật hồ sơ.
        Task UpdateAsync(Guid id, string fullName, string? jobTitle, string? phoneNumber, string? avatarUrl);

        // Xóa mềm hồ sơ (giữ lại dữ liệu cho lịch sử tin tuyển dụng, phỏng vấn).
        Task DeleteAsync(Guid id);

        // Tài khoản có được dùng chức năng tuyển dụng không (policy "ApprovedEmployer"):
        // có hồ sơ nhà tuyển dụng, đang là thành viên được duyệt của một công ty, và công ty đã được Admin xác minh.
        Task<bool> IsApprovedEmployerAsync(Guid userId);
    }
}
