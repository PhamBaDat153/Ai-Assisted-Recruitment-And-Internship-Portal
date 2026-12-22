using Source.Models.Entities;
using Source.Models.ViewModels;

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

        // Lấy danh sách cuộc trò chuyện của người dùng hiện tại (hỗ trợ tìm kiếm & lọc chưa đọc).
        Task<List<MessageThreadViewModel>> GetThreadsAsync(
            Guid viewerUserId,
            string? keyword = null,
            bool unreadOnly = false);

        // Lấy một trang tin nhắn (tối đa pageSize tin cũ hơn mốc) kèm metadata hồ sơ & trạng thái khóa.
        Task<MessageConversationPageViewModel> GetConversationPageAsync(
            Guid applicationId,
            Guid viewerUserId,
            DateTime? beforeSentAt = null,
            IReadOnlyCollection<Guid>? excludeIds = null,
            int pageSize = 30);

        // Gửi tin nhắn.
        Task<Message> SendAsync(Guid applicationId, Guid senderUserId, string body, string? attachmentUrl);

        // Đánh dấu đã đọc mọi tin nhắn người khác gửi cho người đọc trong hồ sơ này.
        Task MarkAsReadAsync(Guid applicationId, Guid readerUserId);

        // Đếm số tin nhắn chưa đọc trong một hồ sơ.
        Task<int> CountUnreadAsync(Guid applicationId, Guid readerUserId);

        // Đếm tổng số tin nhắn chưa đọc trên mọi hồ sơ người dùng có quyền xem.
        Task<int> CountTotalUnreadAsync(Guid viewerUserId);

        // Sửa nội dung tin nhắn của chính mình.
        Task EditAsync(Guid messageId, Guid senderUserId, string newBody);

        // Xóa mềm tin nhắn của chính mình.
        Task DeleteAsync(Guid messageId, Guid senderUserId);
    }
}