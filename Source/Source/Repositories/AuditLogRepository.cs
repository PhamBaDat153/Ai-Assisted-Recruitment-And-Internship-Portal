using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IAuditLogRepository.
    /// </summary>
    public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
    {
        public AuditLogRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các thao tác của một người dùng.
        public async Task<List<AuditLog>> GetByUserAsync(Guid userId, int take)
        {
            IQueryable<AuditLog> query =
                from log in _dbSet
                where log.UserId == userId
                orderby log.OccurredAt descending
                select log;

            List<AuditLog> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy lịch sử thay đổi của một bản ghi.
        public async Task<List<AuditLog>> GetByEntityAsync(string entityType, string entityId)
        {
            IQueryable<AuditLog> query =
                from log in _dbSet
                where log.EntityType == entityType && log.EntityId == entityId
                orderby log.OccurredAt descending
                select log;

            List<AuditLog> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Tìm nhật ký trong khoảng thời gian.
        public async Task<List<AuditLog>> SearchAsync(DateTime fromUtc, DateTime toUtc, byte? category, int take)
        {
            // Bước 1: lọc theo khoảng thời gian.
            IQueryable<AuditLog> query =
                from log in _dbSet
                where log.OccurredAt >= fromUtc && log.OccurredAt < toUtc
                select log;

            // Bước 2: lọc thêm theo nhóm sự kiện nếu có chọn.
            if (category != null)
            {
                query = from log in query where log.Category == category.Value select log;
            }

            // Bước 3: mới nhất trước, giới hạn số dòng.
            query = from log in query orderby log.OccurredAt descending select log;

            List<AuditLog> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }
    }
}
