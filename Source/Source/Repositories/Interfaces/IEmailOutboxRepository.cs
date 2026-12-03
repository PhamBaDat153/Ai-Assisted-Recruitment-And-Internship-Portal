using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng EmailOutbox (hàng đợi email cần gửi).
    /// </summary>
    public interface IEmailOutboxRepository : IRepository<EmailOutbox>
    {
        // Lấy các email đang chờ gửi và chưa vượt quá số lần thử, cũ nhất trước.
        Task<List<EmailOutbox>> GetQueuedAsync(byte maxAttempts, int take);
    }
}
