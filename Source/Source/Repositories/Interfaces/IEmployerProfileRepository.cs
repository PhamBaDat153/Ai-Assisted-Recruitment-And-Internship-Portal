using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng EmployerProfiles (hồ sơ nhà tuyển dụng). Có xóa mềm (DeletedAt).
    /// </summary>
    public interface IEmployerProfileRepository : IRepository<EmployerProfile>
    {
        // Lấy hồ sơ nhà tuyển dụng theo tài khoản đăng nhập (quan hệ 1-1).
        Task<EmployerProfile?> GetByUserIdAsync(Guid userId);
    }
}
