using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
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
        public Task<List<AuditLog>> SearchAsync(DateTime fromUtc, DateTime toUtc, byte? category, int take) =>
            BuildSearch(new AuditLogQuery(fromUtc, toUtc, category)).Take(take).ToListAsync();

        // Dựng truy vấn theo bộ lọc rồi lấy một trang.
        public Task<PagedResult<AuditLog>> SearchPageAsync(AuditLogQuery filter, int page, int pageSize) =>
            PagedResult<AuditLog>.LoadAsync(BuildSearch(filter), page, pageSize);

        // Ghép điều kiện lọc: khoảng thời gian, loại, kết quả, từ khóa.
        // Từ khóa là một Id thì tìm theo người dùng hoặc đối tượng, còn lại tìm theo chữ.
        private IOrderedQueryable<AuditLog> BuildSearch(AuditLogQuery filter)
        {
            IQueryable<AuditLog> query = _dbSet.AsNoTracking()
                .Where(log => log.OccurredAt >= filter.FromUtc && log.OccurredAt < filter.ToUtc);
            if (filter.Category.HasValue) query = query.Where(log => log.Category == filter.Category);
            if (filter.Success.HasValue) query = query.Where(log => log.Success == filter.Success);
            if (filter.Keyword is string keyword)
            {
                if (Guid.TryParse(keyword, out Guid id))
                    query = query.Where(log => log.UserId == id || log.EntityId == id.ToString());
                else
                    query = query.Where(log => log.Action.Contains(keyword) || log.EntityType!.Contains(keyword) ||
                        log.EntityId == keyword || log.ActorRole!.Contains(keyword));
            }
            return query.OrderByDescending(log => log.OccurredAt).ThenByDescending(log => log.Id);
        }
    }
}
