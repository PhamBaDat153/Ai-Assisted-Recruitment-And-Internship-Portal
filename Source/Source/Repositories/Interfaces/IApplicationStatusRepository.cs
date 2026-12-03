using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng ApplicationStatuses (các bước trong phễu tuyển dụng). Khóa chính là Id (byte).
    /// </summary>
    public interface IApplicationStatusRepository : IRepository<ApplicationStatus>
    {
        // Lấy tất cả trạng thái theo đúng thứ tự trong phễu tuyển dụng (SortOrder).
        Task<List<ApplicationStatus>> GetAllOrderedAsync();
    }
}
