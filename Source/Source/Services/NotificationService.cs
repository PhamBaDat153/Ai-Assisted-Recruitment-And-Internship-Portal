using System.Net.Mail;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Source.Constants;
using Source.Hubs;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt INotificationService (kèm đẩy thông báo thời gian thực qua SignalR
    /// và tự động xếp email HTML vào EmailOutbox).
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly IHubContext<RealtimeHub> _hubContext;
        private readonly IEmailOutboxService _emailOutboxService;
        private readonly UserManager<User> _userManager;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor? _httpContextAccessor;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            INotificationRepository notificationRepository,
            IHubContext<RealtimeHub> hubContext,
            IEmailOutboxService emailOutboxService,
            UserManager<User> userManager,
            IConfiguration configuration,
            ILogger<NotificationService> logger,
            IHttpContextAccessor? httpContextAccessor = null)
        {
            _notificationRepository = notificationRepository;
            _hubContext = hubContext;
            _emailOutboxService = emailOutboxService;
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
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

        // Tạo thông báo, đẩy real-time và xếp email HTML vào hàng đợi EmailOutbox.
        public async Task<Notification> CreateAsync(
            Guid userId,
            string type,
            string title,
            string body,
            string? linkUrl,
            string? relatedEntityType,
            Guid? relatedEntityId)
        {
            // Bước 1: tạo đối tượng. CreatedAt do DB tự gán; ReadAt để trống = chưa đọc.
            Notification newNotification = new Notification();
            newNotification.UserId = userId;
            newNotification.Type = type.Trim();
            newNotification.Title = title.Trim();
            newNotification.Body = body.Trim();
            newNotification.LinkUrl = TextHelper.TrimOrNull(linkUrl);
            newNotification.RelatedEntityType = TextHelper.TrimOrNull(relatedEntityType);
            newNotification.RelatedEntityId = relatedEntityId;

            // Bước 2: lưu vào DB.
            await _notificationRepository.AddAsync(newNotification);
            await _notificationRepository.SaveChangesAsync();

            // Bước 3: đẩy thông báo real-time tới mọi tab/thiết bị đang mở của người nhận.
            await PushNewNotificationSafeAsync(newNotification);

            // Bước 4: xếp email HTML vào EmailOutbox (lỗi chỉ ghi log, không làm hỏng nghiệp vụ gốc).
            await EnqueueEmailSafeAsync(newNotification);

            return newNotification;
        }

        // Đánh dấu một thông báo đã đọc và đồng bộ lại số badge trên mọi tab.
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

                await PushUnreadCountSafeAsync(userId);
            }
        }

        // Đánh dấu mọi thông báo đã đọc và đưa badge về 0 trên mọi tab.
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

            await PushUnreadCountSafeAsync(userId, knownCount: 0);
        }

        // Gửi sự kiện thông báo mới + số chưa đọc mới; lỗi SignalR chỉ ghi log, không làm fail nghiệp vụ gốc.
        // Cách chạy: gửi nội dung thông báo và số chưa đọc mới qua SignalR; lỗi chỉ ghi log.
        private async Task PushNewNotificationSafeAsync(Notification notification)
        {
            try
            {
                int unreadCount = await _notificationRepository.CountUnreadAsync(notification.UserId);
                DateTime createdAtUtc = DateTime.SpecifyKind(
                    notification.CreatedAt == default ? DateTime.UtcNow : notification.CreatedAt,
                    DateTimeKind.Utc);

                var payload = new
                {
                    id = notification.Id,
                    type = notification.Type,
                    title = notification.Title,
                    body = notification.Body,
                    linkUrl = notification.LinkUrl,
                    relatedEntityType = notification.RelatedEntityType,
                    relatedEntityId = notification.RelatedEntityId,
                    createdAt = createdAtUtc,
                    isRead = false,
                    unreadCount
                };

                string userIdKey = notification.UserId.ToString();
                await _hubContext.Clients.User(userIdKey)
                    .SendAsync(RealtimeEvents.ReceiveNotification, payload);
                await _hubContext.Clients.User(userIdKey)
                    .SendAsync(RealtimeEvents.NotificationCountUpdated, unreadCount);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không đẩy được thông báo real-time {NotificationId} cho user {UserId}.",
                    notification.Id,
                    notification.UserId);
            }
        }

        // Cập nhật số chưa đọc trên chuông qua SignalR; lỗi chỉ ghi log.
        private async Task PushUnreadCountSafeAsync(Guid userId, int? knownCount = null)
        {
            try
            {
                int unreadCount = knownCount ?? await _notificationRepository.CountUnreadAsync(userId);
                await _hubContext.Clients.User(userId.ToString())
                    .SendAsync(RealtimeEvents.NotificationCountUpdated, unreadCount);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không cập nhật được số thông báo chưa đọc real-time cho user {UserId}.",
                    userId);
            }
        }

        // Xếp email HTML vào EmailOutbox cho các sự kiện nghiệp vụ; lỗi chỉ ghi log.
        // Cách chạy: kiểm tra loại thông báo cần gửi email -> tạo nội dung email -> xếp vào hàng đợi EmailOutbox.
        private async Task EnqueueEmailSafeAsync(Notification notification)
        {
            if (!ShouldEnqueueEmail(notification.Type))
            {
                return;
            }

            try
            {
                User? recipient = await _userManager.FindByIdAsync(notification.UserId.ToString());
                string? toEmail = recipient?.Email?.Trim();
                if (string.IsNullOrWhiteSpace(toEmail) || !MailAddress.TryCreate(toEmail, out _))
                {
                    return;
                }

                string? baseUrl = ResolveBaseUrl();
                RenderedEmail rendered = EmailTemplateRenderer.RenderNotificationEmail(notification, baseUrl);

                await _emailOutboxService.EnqueueAsync(
                    toEmail,
                    rendered.Subject,
                    rendered.BodyHtml,
                    rendered.TemplateCode,
                    notification.UserId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không xếp được email thông báo {NotificationId} ({Type}) cho user {UserId}.",
                    notification.Id,
                    notification.Type,
                    notification.UserId);
            }
        }

        // Loại thông báo nào được gửi kèm email; tin nhắn mới bật / tắt bằng cấu hình.
        private bool ShouldEnqueueEmail(string? type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                return false;
            }

            if (string.Equals(type, NotificationTypes.NewMessage, StringComparison.Ordinal))
            {
                string? rawFlag = _configuration["EmailNotifications:IncludeNewMessage"];
                return !bool.TryParse(rawFlag, out bool includeNewMessage) || includeNewMessage;
            }

            return type switch
            {
                NotificationTypes.ApplicationSubmitted => true,
                NotificationTypes.ApplicationStatusChanged => true,
                NotificationTypes.InterviewSlotsOffered => true,
                NotificationTypes.InterviewScheduled => true,
                NotificationTypes.InterviewRescheduled => true,
                NotificationTypes.InterviewCancelled => true,
                NotificationTypes.InterviewCompleted => true,
                NotificationTypes.InterviewNoShow => true,
                _ => false
            };
        }

        // Địa chỉ gốc của web để tạo link trong email: ưu tiên cấu hình App:BaseUrl, không có thì lấy từ request hiện tại.
        private string? ResolveBaseUrl()
        {
            string? configured = _configuration["App:BaseUrl"]?.Trim();
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured.TrimEnd('/');
            }

            HttpRequest? request = _httpContextAccessor?.HttpContext?.Request;
            if (request != null && request.Host.HasValue)
            {
                return $"{request.Scheme}://{request.Host}{request.PathBase}".TrimEnd('/');
            }

            return null;
        }
    }
}