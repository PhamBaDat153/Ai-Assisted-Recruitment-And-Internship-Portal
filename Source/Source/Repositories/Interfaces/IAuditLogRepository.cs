using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng AuditLogs (nhật ký hoạt động, chỉ thêm, không sửa, không xóa).
    /// </summary>
    public interface IAuditLogRepository : IRepository<AuditLog>
    {
        // Lấy các thao tác của một người dùng, mới nhất trước.
        Task<List<AuditLog>> GetByUserAsync(Guid userId, int take);

        // Lấy lịch sử thay đổi của một bản ghi (ví dụ: EntityType = "Company", EntityId = Id công ty).
        Task<List<AuditLog>> GetByEntityAsync(string entityType, string entityId);

        // Tìm nhật ký trong khoảng thời gian, có thể lọc theo nhóm sự kiện (null = mọi nhóm).
        Task<List<AuditLog>> SearchAsync(DateTime fromUtc, DateTime toUtc, byte? category, int take);

        Task<PagedResult<AuditLog>> SearchPageAsync(AuditLogQuery filter, int page, int pageSize);
    }
}
