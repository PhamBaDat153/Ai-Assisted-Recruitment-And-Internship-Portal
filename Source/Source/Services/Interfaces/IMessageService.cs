using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ nhắn tin giữa sinh viên và nhà tuyển dụng trong phạm vi một hồ sơ ứng tuyển.
    /// Chỉ sinh viên của hồ sơ và nhà tuyển dụng thuộc công ty đăng tin mới xem / gửi được.
    /// </summary>
    public interface IMessageService
    {
        // Lấy cuộc trò chuyện của một hồ sơ (kiểm tra quyền của người xem).
        Task<List<Message>> GetConversationAsync(Guid applicationId, Guid viewerUserId);

        // Gửi tin nhắn.
        Task<Message> SendAsync(Guid applicationId, Guid senderUserId, string body, string? attachmentUrl);

        // Đánh dấu đã đọc mọi tin nhắn người khác gửi cho người đọc trong hồ sơ này.
        Task MarkAsReadAsync(Guid applicationId, Guid readerUserId);

        // Đếm số tin nhắn chưa đọc.
        Task<int> CountUnreadAsync(Guid applicationId, Guid readerUserId);

        // Sửa nội dung tin nhắn của chính mình.
        Task EditAsync(Guid messageId, Guid senderUserId, string newBody);

        // Xóa mềm tin nhắn của chính mình.
        Task DeleteAsync(Guid messageId, Guid senderUserId);
    }
}
