using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IInterviewSlotRepository.
    /// </summary>
    public class InterviewSlotRepository : Repository<InterviewSlot>, IInterviewSlotRepository
    {
        public InterviewSlotRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các khung giờ của một vòng phỏng vấn.
        public async Task<List<InterviewSlot>> GetByInterviewAsync(Guid interviewId)
        {
            IQueryable<InterviewSlot> query =
                from slot in _dbSet
                where slot.InterviewId == interviewId
                orderby slot.StartAt
                select slot;

            List<InterviewSlot> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
