using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IEmailOutboxRepository.
    /// </summary>
    public class EmailOutboxRepository : Repository<EmailOutbox>, IEmailOutboxRepository
    {
        public EmailOutboxRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các email chờ gửi.
        public async Task<List<EmailOutbox>> GetQueuedAsync(byte maxAttempts, int take)
        {
            IQueryable<EmailOutbox> query =
                from email in _dbSet
                where email.Status == EmailStatuses.Queued && email.Attempts < maxAttempts
                orderby email.CreatedAt
                select email;

            // Có theo dõi để service cập nhật trạng thái sau khi gửi.
            List<EmailOutbox> result = await query.Take(take).ToListAsync();
            return result;
        }
    }
}
