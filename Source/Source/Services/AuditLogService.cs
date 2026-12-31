using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IAuditLogService.
    /// </summary>
    public class AuditLogService : IAuditLogService
    {
        private readonly IAuditLogRepository _auditLogRepository;

        public AuditLogService(IAuditLogRepository auditLogRepository)
        {
            _auditLogRepository = auditLogRepository;
        }

        // Ghi một dòng nhật ký.
        public async Task LogAsync(AuditLog entry)
        {
            // Bước 1: kiểm tra theo ràng buộc của DB.
            if (entry.ActorType < 1 || entry.ActorType > 4)
            {
                throw new ArgumentException("Loại tác nhân không hợp lệ.");
            }
            if (entry.Category < 1 || entry.Category > 4)
            {
                throw new ArgumentException("Nhóm sự kiện không hợp lệ.");
            }
            // Tác nhân là người dùng thì phải biết người dùng nào.
            if (entry.ActorType == AuditActorTypes.User && entry.UserId == null)
            {
                throw new ArgumentException("Thiếu người dùng thực hiện thao tác.");
            }
            if (string.IsNullOrWhiteSpace(entry.Action))
            {
                throw new ArgumentException("Thiếu tên hành động.");
            }

            // Bước 2: thêm và lưu. OccurredAt do DB tự gán.
            // Success được gửi đúng giá trị trong code (xem Data/AppDbContext.Defaults.cs).
            await _auditLogRepository.AddAsync(entry);
            await _auditLogRepository.SaveChangesAsync();
        }

        // Lấy các thao tác của người dùng.
        public async Task<List<AuditLog>> GetByUserAsync(Guid userId, int take)
        {
            List<AuditLog> logs = await _auditLogRepository.GetByUserAsync(userId, take);
            return logs;
        }

        // Lấy lịch sử thay đổi của một bản ghi.
        public async Task<List<AuditLog>> GetByEntityAsync(string entityType, string entityId)
        {
            List<AuditLog> logs = await _auditLogRepository.GetByEntityAsync(entityType, entityId);
            return logs;
        }

        // Tìm nhật ký trong khoảng thời gian.
        public async Task<List<AuditLog>> SearchAsync(DateTime fromUtc, DateTime toUtc, byte? category, int take)
        {
            if (toUtc <= fromUtc)
            {
                throw new ArgumentException("Thời điểm kết thúc phải sau thời điểm bắt đầu.");
            }

            List<AuditLog> logs = await _auditLogRepository.SearchAsync(fromUtc, toUtc, category, take);
            return logs;
        }

        // Tìm nhật ký theo bộ lọc, mỗi trang 30 dòng.
        public Task<PagedResult<AuditLog>> SearchPageAsync(AuditLogQuery filter, int page) =>
            _auditLogRepository.SearchPageAsync(filter, page, 30);
    }
}
