using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Notifications (thông báo trong ứng dụng).
    /// </summary>
    public interface INotificationRepository : IRepository<Notification>
    {
        // Lấy các thông báo mới nhất của người dùng.
        Task<List<Notification>> GetByUserAsync(Guid userId, int take);

        // Lấy các thông báo chưa đọc của người dùng.
        Task<List<Notification>> GetUnreadAsync(Guid userId);

        // Đếm số thông báo chưa đọc (hiển thị trên biểu tượng chuông).
        Task<int> CountUnreadAsync(Guid userId);
    }
}
