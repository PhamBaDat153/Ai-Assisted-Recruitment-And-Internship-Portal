using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IExportLogRepository.
    /// </summary>
    public class ExportLogRepository : Repository<ExportLog>, IExportLogRepository
    {
        public ExportLogRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các lần xuất dữ liệu của một người dùng.
        public async Task<List<ExportLog>> GetByUserAsync(Guid userId)
        {
            IQueryable<ExportLog> query =
                from log in _dbSet
                where log.UserId == userId
                orderby log.ExportedAt descending
                select log;

            List<ExportLog> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy các lần xuất dữ liệu của một công ty.
        public async Task<List<ExportLog>> GetByCompanyAsync(Guid companyId)
        {
            IQueryable<ExportLog> query =
                from log in _dbSet
                where log.CompanyId == companyId
                orderby log.ExportedAt descending
                select log;

            List<ExportLog> result = await query.Include(nameof(ExportLog.User)).AsNoTracking().ToListAsync();
            return result;
        }
    }
}
