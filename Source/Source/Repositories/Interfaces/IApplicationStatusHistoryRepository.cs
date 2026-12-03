using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng ApplicationStatusHistory (lịch sử đổi trạng thái hồ sơ, chỉ thêm, không sửa).
    /// </summary>
    public interface IApplicationStatusHistoryRepository : IRepository<ApplicationStatusHistory>
    {
        // Lấy lịch sử đổi trạng thái của một hồ sơ, theo thứ tự thời gian.
        Task<List<ApplicationStatusHistory>> GetByApplicationAsync(Guid applicationId);
    }
}
