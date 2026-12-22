using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Messages (tin nhắn trong phạm vi một hồ sơ ứng tuyển). Có xóa mềm (DeletedAt).
    /// </summary>
    public interface IMessageRepository : IRepository<Message>
    {
        // Lấy các tin nhắn chưa xóa của một hồ sơ, theo thứ tự thời gian gửi.
        Task<List<Message>> GetByApplicationAsync(Guid applicationId);

        // Lấy các tin nhắn người đọc chưa xem (do người khác gửi, ReadAt còn trống).
        Task<List<Message>> GetUnreadAsync(Guid applicationId, Guid readerUserId);

        // Đếm số tin nhắn người đọc chưa xem trong một hồ sơ.
        Task<int> CountUnreadAsync(Guid applicationId, Guid readerUserId);

        // Lấy một trang tin nhắn cũ hơn mốc thời gian (trả về thứ tự cũ -> mới).
        // excludeIds chứa Id các tin đã tải có cùng SentAt với mốc để không bị trùng/sót khi có tin cùng giây.
        Task<List<Message>> GetPageAsync(
            Guid applicationId,
            DateTime? beforeSentAt,
            IReadOnlyCollection<Guid>? excludeIds,
            int take);

        // Lấy tin nhắn mới nhất chưa xóa mềm của từng hồ sơ (1 truy vấn SQL, tránh N+1).
        Task<Dictionary<Guid, Message>> GetLatestByApplicationsAsync(IReadOnlyCollection<Guid> applicationIds);

        // Đếm số tin nhắn chưa đọc của từng hồ sơ cho một người đọc (1 truy vấn GROUP BY).
        Task<Dictionary<Guid, int>> CountUnreadByApplicationsAsync(
            IReadOnlyCollection<Guid> applicationIds,
            Guid readerUserId);
    }
}
