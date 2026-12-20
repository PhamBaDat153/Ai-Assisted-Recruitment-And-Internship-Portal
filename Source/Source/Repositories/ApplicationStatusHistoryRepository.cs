using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IApplicationStatusHistoryRepository.
    /// </summary>
    public class ApplicationStatusHistoryRepository : Repository<ApplicationStatusHistory>, IApplicationStatusHistoryRepository
    {
        public ApplicationStatusHistoryRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy lịch sử đổi trạng thái của một hồ sơ.
        public async Task<List<ApplicationStatusHistory>> GetByApplicationAsync(Guid applicationId)
        {
            IQueryable<ApplicationStatusHistory> query =
                from history in _dbSet
                where history.ApplicationId == applicationId
                orderby history.ChangedAt, history.Id
                select history;

            // Nạp tên trạng thái trước / sau và người đổi để hiển thị dòng thời gian.
            List<ApplicationStatusHistory> result = await query
                .Include(nameof(ApplicationStatusHistory.FromStatus))
                .Include(nameof(ApplicationStatusHistory.ToStatus))
                .Include(nameof(ApplicationStatusHistory.ChangedByUser))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
