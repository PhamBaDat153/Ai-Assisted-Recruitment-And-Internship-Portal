using Source.Constants;
using Source.Models.Entities;
using Source.Utilities;

namespace Source.Models.ViewModels
{
    public class NotificationItemViewModel
    {
        public Guid Id { get; init; }
        public string Type { get; init; } = string.Empty;
        public string TypeLabel { get; init; } = string.Empty;
        public string IconClass { get; init; } = "bi-bell";
        public string AccentClass { get; init; } = "primary";
        public string Title { get; init; } = string.Empty;
        public string Body { get; init; } = string.Empty;
        public string? LinkUrl { get; init; }
        public bool IsRead { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public string CreatedAtUtcIso { get; init; } = string.Empty;
        public string CreatedAtDisplay { get; init; } = string.Empty;
        public string RelativeTime { get; init; } = string.Empty;
    }

    public class NotificationIndexViewModel
    {
        public string Filter { get; init; } = "all"; // "all" | "unread"
        public int CurrentPage { get; init; } = 1;
        public int PageSize { get; init; } = 15;
        public int TotalCount { get; init; }
        public int UnreadCount { get; init; }
        public int TotalPages => TotalCount <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool IsCapped { get; init; }
        public List<NotificationItemViewModel> Items { get; init; } = new();
    }

    public static class NotificationUiHelper
    {
        public static (string IconClass, string AccentClass, string Label) GetMeta(string? type)
        {
            return type switch
            {
                NotificationTypes.ApplicationSubmitted => ("bi-file-earmark-arrow-up", "primary", "Hồ sơ mới"),
                NotificationTypes.ApplicationStatusChanged => ("bi-arrow-repeat", "info", "Trạng thái đơn"),
                NotificationTypes.InterviewSlotsOffered => ("bi-calendar-plus", "success", "Mời phỏng vấn"),
                NotificationTypes.InterviewScheduled => ("bi-calendar-check", "success", "Đã chốt lịch"),
                NotificationTypes.InterviewRescheduled => ("bi-calendar2-event", "warning", "Đổi lịch"),
                NotificationTypes.InterviewCancelled => ("bi-calendar-x", "danger", "Hủy lịch"),
                NotificationTypes.InterviewCompleted => ("bi-clipboard-check", "secondary", "Kết quả PV"),
                NotificationTypes.InterviewNoShow => ("bi-person-x", "danger", "Vắng mặt"),
                NotificationTypes.NewMessage => ("bi-chat-dots", "primary", "Tin nhắn mới"),
                _ => ("bi-bell", "secondary", "Hệ thống")
            };
        }

        public static string? GetSafeLocalUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            string trimmed = url.Trim();
            if (!trimmed.StartsWith('/') || trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("/\\", StringComparison.Ordinal))
            {
                return null;
            }

            return trimmed;
        }

        public static string FormatRelativeTime(DateTime createdAtUtc, DateTime nowUtc)
        {
            TimeSpan diff = nowUtc - createdAtUtc;
            if (diff.TotalSeconds < 60)
            {
                return "Vừa xong";
            }
            if (diff.TotalMinutes < 60)
            {
                return $"{Math.Max(1, (int)diff.TotalMinutes)} phút trước";
            }
            if (diff.TotalHours < 24)
            {
                return $"{(int)diff.TotalHours} giờ trước";
            }
            if (diff.TotalDays < 2)
            {
                return "Hôm qua";
            }
            if (diff.TotalDays < 7)
            {
                return $"{(int)diff.TotalDays} ngày trước";
            }

            return VietnamTime.FromUtc(createdAtUtc).ToString("dd/MM/yyyy");
        }

        public static NotificationItemViewModel ToItemViewModel(Notification notification, DateTime nowUtc)
        {
            var meta = GetMeta(notification.Type);
            DateTime createdAtUtc = DateTime.SpecifyKind(
                notification.CreatedAt == default ? nowUtc : notification.CreatedAt,
                DateTimeKind.Utc);
            DateTime vnTime = VietnamTime.FromUtc(createdAtUtc);

            return new NotificationItemViewModel
            {
                Id = notification.Id,
                Type = notification.Type,
                TypeLabel = meta.Label,
                IconClass = meta.IconClass,
                AccentClass = meta.AccentClass,
                Title = notification.Title,
                Body = notification.Body,
                LinkUrl = GetSafeLocalUrl(notification.LinkUrl),
                IsRead = notification.ReadAt.HasValue,
                CreatedAtUtc = createdAtUtc,
                CreatedAtUtcIso = createdAtUtc.ToString("o"),
                CreatedAtDisplay = vnTime.ToString("dd/MM/yyyy HH:mm"),
                RelativeTime = FormatRelativeTime(createdAtUtc, nowUtc)
            };
        }
    }
}