using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt INotificationRepository.
    /// </summary>
    public class NotificationRepository : Repository<Notification>, INotificationRepository
    {
        public NotificationRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các thông báo mới nhất của người dùng.
        public async Task<List<Notification>> GetByUserAsync(Guid userId, int take)
        {
            IQueryable<Notification> query =
                from notification in _dbSet
                where notification.UserId == userId
                orderby notification.CreatedAt descending
                select notification;

            List<Notification> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy các thông báo chưa đọc.
        public async Task<List<Notification>> GetUnreadAsync(Guid userId)
        {
            IQueryable<Notification> query =
                from notification in _dbSet
                where notification.UserId == userId && notification.ReadAt == null
                select notification;

            // Có theo dõi để service đánh dấu đã đọc.
            List<Notification> result = await query.ToListAsync();
            return result;
        }

        // Đếm số thông báo chưa đọc.
        public async Task<int> CountUnreadAsync(Guid userId)
        {
            IQueryable<Notification> query =
                from notification in _dbSet
                where notification.UserId == userId && notification.ReadAt == null
                select notification;

            int count = await query.CountAsync();
            return count;
        }
    }
}
