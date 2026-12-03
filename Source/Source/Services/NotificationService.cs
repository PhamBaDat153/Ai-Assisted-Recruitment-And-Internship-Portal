using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt INotificationService.
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationService(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        // Lấy các thông báo mới nhất.
        public async Task<List<Notification>> GetLatestAsync(Guid userId, int take)
        {
            List<Notification> notifications = await _notificationRepository.GetByUserAsync(userId, take);
            return notifications;
        }

        // Đếm số thông báo chưa đọc.
        public async Task<int> CountUnreadAsync(Guid userId)
        {
            int count = await _notificationRepository.CountUnreadAsync(userId);
            return count;
        }

        // Tạo thông báo.
        public async Task<Notification> CreateAsync(Guid userId, string type, string title, string body, string? linkUrl, string? relatedEntityType, Guid? relatedEntityId)
        {
            // Bước 1: tạo đối tượng. CreatedAt do DB tự gán; ReadAt để trống = chưa đọc.
            Notification newNotification = new Notification();
            newNotification.UserId = userId;
            newNotification.Type = type;
            newNotification.Title = title.Trim();
            newNotification.Body = body.Trim();
            newNotification.LinkUrl = TextHelper.TrimOrNull(linkUrl);
            newNotification.RelatedEntityType = relatedEntityType;
            newNotification.RelatedEntityId = relatedEntityId;

            // Bước 2: lưu.
            await _notificationRepository.AddAsync(newNotification);
            await _notificationRepository.SaveChangesAsync();
            return newNotification;
        }

        // Đánh dấu một thông báo đã đọc.
        public async Task MarkAsReadAsync(Guid notificationId, Guid userId)
        {
            // Chỉ người nhận mới đánh dấu được thông báo của mình.
            Notification? notification = await _notificationRepository.GetByIdAsync(notificationId);
            if (notification == null || notification.UserId != userId)
            {
                throw new KeyNotFoundException("Không tìm thấy thông báo.");
            }

            if (notification.ReadAt == null)
            {
                notification.ReadAt = DateTime.UtcNow;
                await _notificationRepository.SaveChangesAsync();
            }
        }

        // Đánh dấu mọi thông báo đã đọc.
        public async Task MarkAllAsReadAsync(Guid userId)
        {
            List<Notification> unreadNotifications = await _notificationRepository.GetUnreadAsync(userId);
            if (unreadNotifications.Count == 0)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            foreach (Notification notification in unreadNotifications)
            {
                notification.ReadAt = now;
            }
            await _notificationRepository.SaveChangesAsync();
        }
    }
}
