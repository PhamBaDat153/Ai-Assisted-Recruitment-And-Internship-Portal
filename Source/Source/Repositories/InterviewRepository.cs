using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IInterviewRepository.
    /// </summary>
    public class InterviewRepository : Repository<Interview>, IInterviewRepository
    {
        public InterviewRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các vòng phỏng vấn của một hồ sơ.
        public async Task<List<Interview>> GetByApplicationAsync(Guid applicationId)
        {
            IQueryable<Interview> query =
                from interview in _dbSet
                where interview.ApplicationId == applicationId
                orderby interview.RoundNumber
                select interview;

            List<Interview> result = await query
                .Include(nameof(Interview.InterviewSlots))
                .Include(nameof(Interview.SelectedSlot))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Lấy một vòng phỏng vấn đầy đủ.
        public async Task<Interview?> GetDetailAsync(Guid id)
        {
            IQueryable<Interview> query =
                from interview in _dbSet
                where interview.Id == id
                select interview;

            // Có theo dõi để service có thể sửa trạng thái phỏng vấn và khung giờ.
            Interview? result = await query
                .Include(nameof(Interview.InterviewSlots))
                .Include(nameof(Interview.SelectedSlot))
                .Include(nameof(Interview.Application))
                .FirstOrDefaultAsync();
            return result;
        }

        // Lấy số vòng lớn nhất của hồ sơ.
        public async Task<byte> GetMaxRoundNumberAsync(Guid applicationId)
        {
            // Chọn cột RoundNumber dưới dạng byte? để MAX trả về null (thay vì báo lỗi) khi chưa có vòng nào.
            IQueryable<byte?> query =
                from interview in _dbSet
                where interview.ApplicationId == applicationId
                select (byte?)interview.RoundNumber;

            byte? maxRound = await query.MaxAsync();
            if (maxRound == null)
            {
                return 0;
            }
            return maxRound.Value;
        }
    }
}
