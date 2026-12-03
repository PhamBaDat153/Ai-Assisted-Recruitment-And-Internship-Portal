using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IMessageRepository.
    /// </summary>
    public class MessageRepository : Repository<Message>, IMessageRepository
    {
        public MessageRepository(AppDbContext context) : base(context)
        {
        }

        // Ghi đè hàm chung: tin nhắn đã xóa mềm được coi như không tồn tại.
        public override async Task<Message?> GetByIdAsync(object id)
        {
            Message? message = await _dbSet.FindAsync(id);
            if (message != null && message.DeletedAt != null)
            {
                return null;
            }
            return message;
        }

        // Lấy các tin nhắn của một hồ sơ.
        public async Task<List<Message>> GetByApplicationAsync(Guid applicationId)
        {
            IQueryable<Message> query =
                from message in _dbSet
                where message.ApplicationId == applicationId && message.DeletedAt == null
                orderby message.SentAt
                select message;

            List<Message> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy các tin nhắn chưa đọc.
        public async Task<List<Message>> GetUnreadAsync(Guid applicationId, Guid readerUserId)
        {
            IQueryable<Message> query =
                from message in _dbSet
                where message.ApplicationId == applicationId
                   && message.SenderUserId != readerUserId
                   && message.ReadAt == null
                   && message.DeletedAt == null
                select message;

            // Có theo dõi để service đánh dấu đã đọc.
            List<Message> result = await query.ToListAsync();
            return result;
        }

        // Đếm số tin nhắn chưa đọc.
        public async Task<int> CountUnreadAsync(Guid applicationId, Guid readerUserId)
        {
            IQueryable<Message> query =
                from message in _dbSet
                where message.ApplicationId == applicationId
                   && message.SenderUserId != readerUserId
                   && message.ReadAt == null
                   && message.DeletedAt == null
                select message;

            int count = await query.CountAsync();
            return count;
        }
    }
}
