using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng StudentProfiles (hồ sơ sinh viên). Có xóa mềm (DeletedAt).
    /// </summary>
    public interface IStudentProfileRepository : IRepository<StudentProfile>
    {
        // Lấy hồ sơ sinh viên theo tài khoản đăng nhập (quan hệ 1-1).
        Task<StudentProfile?> GetByUserIdAsync(Guid userId);

        // Lấy hồ sơ kèm học vấn, kinh nghiệm, kỹ năng, địa chỉ (dùng cho trang hồ sơ đầy đủ).
        Task<StudentProfile?> GetDetailAsync(Guid id);

        // Lấy riêng email tài khoản theo danh sách Id, không tải các trường xác thực của Identity.
        Task<Dictionary<Guid, string?>> GetEmailsByUserIdsAsync(IEnumerable<Guid> userIds);
    }
}
