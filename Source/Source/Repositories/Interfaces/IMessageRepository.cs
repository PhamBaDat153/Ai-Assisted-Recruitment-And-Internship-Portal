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
    }
}
