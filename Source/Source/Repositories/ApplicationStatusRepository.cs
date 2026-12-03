using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IApplicationStatusRepository.
    /// </summary>
    public class ApplicationStatusRepository : Repository<ApplicationStatus>, IApplicationStatusRepository
    {
        public ApplicationStatusRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy tất cả trạng thái theo thứ tự.
        public async Task<List<ApplicationStatus>> GetAllOrderedAsync()
        {
            // SQL tương đương: SELECT * FROM ApplicationStatuses ORDER BY SortOrder
            IQueryable<ApplicationStatus> query =
                from status in _dbSet
                orderby status.SortOrder
                select status;

            List<ApplicationStatus> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
