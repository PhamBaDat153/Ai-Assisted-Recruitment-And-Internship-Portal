using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ thông báo trong ứng dụng (biểu tượng chuông).
    /// </summary>
    public interface INotificationService
    {
        // Lấy các thông báo mới nhất của người dùng.
        Task<List<Notification>> GetLatestAsync(Guid userId, int take);

        // Đếm số thông báo chưa đọc.
        Task<int> CountUnreadAsync(Guid userId);

        // Tạo thông báo cho một người dùng. relatedEntityType / relatedEntityId để biết thông báo nói về đối tượng nào.
        Task<Notification> CreateAsync(Guid userId, string type, string title, string body, string? linkUrl, string? relatedEntityType, Guid? relatedEntityId);

        // Đánh dấu một thông báo đã đọc.
        Task MarkAsReadAsync(Guid notificationId, Guid userId);

        // Đánh dấu mọi thông báo của người dùng đã đọc.
        Task MarkAllAsReadAsync(Guid userId);
    }
}
