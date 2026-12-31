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

        // Lấy một trang tin nhắn cũ hơn mốc (trả về theo thứ tự cũ -> mới).
        // Cách chạy: lấy các tin mới nhất trước mốc thời gian, rồi đảo lại thành thứ tự cũ tới mới để hiển thị.
        public async Task<List<Message>> GetPageAsync(
            Guid applicationId,
            DateTime? beforeSentAt,
            IReadOnlyCollection<Guid>? excludeIds,
            int take)
        {
            if (take <= 0)
            {
                return new List<Message>();
            }

            IQueryable<Message> query =
                from message in _dbSet
                where message.ApplicationId == applicationId && message.DeletedAt == null
                select message;

            if (beforeSentAt.HasValue)
            {
                // Chuẩn hóa về UTC để tránh lệch múi giờ +07 khi model binder parse ISO string.
                DateTime cursorUtc = beforeSentAt.Value.Kind == DateTimeKind.Local
                    ? beforeSentAt.Value.ToUniversalTime()
                    : DateTime.SpecifyKind(beforeSentAt.Value, DateTimeKind.Utc);

                if (excludeIds != null && excludeIds.Count > 0)
                {
                    query = query.Where(message =>
                        message.SentAt <= cursorUtc && !excludeIds.Contains(message.Id));
                }
                else
                {
                    query = query.Where(message => message.SentAt < cursorUtc);
                }
            }

            List<Message> result = await query
                .OrderByDescending(message => message.SentAt)
                .ThenByDescending(message => message.Id)
                .Take(take)
                .AsNoTracking()
                .ToListAsync();

            result.Reverse();
            return result;
        }

        // Lấy tin nhắn mới nhất chưa xóa mềm của từng hồ sơ.
        public async Task<Dictionary<Guid, Message>> GetLatestByApplicationsAsync(IReadOnlyCollection<Guid> applicationIds)
        {
            if (applicationIds.Count == 0)
            {
                return new Dictionary<Guid, Message>();
            }

            List<Message> latestMessages = await _dbSet
                .AsNoTracking()
                .Where(message => applicationIds.Contains(message.ApplicationId) && message.DeletedAt == null)
                .GroupBy(message => message.ApplicationId)
                .Select(group => group
                    .OrderByDescending(message => message.SentAt)
                    .ThenByDescending(message => message.Id)
                    .First())
                .ToListAsync();

            return latestMessages.ToDictionary(message => message.ApplicationId);
        }

        // Đếm số tin nhắn chưa đọc của từng hồ sơ cho một người đọc.
        public async Task<Dictionary<Guid, int>> CountUnreadByApplicationsAsync(
            IReadOnlyCollection<Guid> applicationIds,
            Guid readerUserId)
        {
            if (applicationIds.Count == 0)
            {
                return new Dictionary<Guid, int>();
            }

            Dictionary<Guid, int> unreadMap = await _dbSet
                .AsNoTracking()
                .Where(message =>
                    applicationIds.Contains(message.ApplicationId)
                    && message.SenderUserId != readerUserId
                    && message.ReadAt == null
                    && message.DeletedAt == null)
                .GroupBy(message => message.ApplicationId)
                .Select(group => new { ApplicationId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.ApplicationId, item => item.Count);

            return unreadMap;
        }
    }
}