using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ nhật ký hoạt động (chỉ thêm, không sửa, không xóa).
    /// Dùng để ghi các sự kiện đăng nhập / bảo mật / xem dữ liệu nhạy cảm, và để quản trị viên tra cứu.
    /// </summary>
    public interface IAuditLogService
    {
        // Ghi một dòng nhật ký.
        Task LogAsync(AuditLog entry);

        // Lấy các thao tác gần đây của một người dùng.
        Task<List<AuditLog>> GetByUserAsync(Guid userId, int take);

        // Lấy lịch sử thay đổi của một bản ghi.
        Task<List<AuditLog>> GetByEntityAsync(string entityType, string entityId);

        // Tìm nhật ký trong khoảng thời gian (giờ UTC), có thể lọc theo nhóm sự kiện.
        Task<List<AuditLog>> SearchAsync(DateTime fromUtc, DateTime toUtc, byte? category, int take);

        Task<PagedResult<AuditLog>> SearchPageAsync(AuditLogQuery filter, int page);
    }
}
