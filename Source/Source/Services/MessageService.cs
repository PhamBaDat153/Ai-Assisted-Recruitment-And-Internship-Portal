using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Source.Constants;
using Source.Hubs;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IMessageService (kiểm tra quyền chặt, khóa lịch sử khi đơn dừng tuyển,
    /// inbox phân trang keyset, SignalR real-time và thông báo in-app).
    /// </summary>
    public class MessageService : IMessageService
    {
        private const int MaxMessageLength = 2000;
        private const int DefaultPageSize = 30;
        private const int MinPageSize = 10;
        private const int MaxPageSize = 100;

        private readonly IMessageRepository _messageRepository;
        private readonly IApplicationRepository _applicationRepository;
        private readonly IEmployerProfileRepository _employerProfileRepository;
        private readonly ICompanyRecruiterRepository _recruiterRepository;
        private readonly INotificationService _notificationService;
        private readonly IHubContext<RealtimeHub> _hubContext;
        private readonly ILogger<MessageService> _logger;

        public MessageService(
            IMessageRepository messageRepository,
            IApplicationRepository applicationRepository,
            IEmployerProfileRepository employerProfileRepository,
            ICompanyRecruiterRepository recruiterRepository,
            INotificationService notificationService,
            IHubContext<RealtimeHub> hubContext,
            ILogger<MessageService> logger)
        {
            _messageRepository = messageRepository;
            _applicationRepository = applicationRepository;
            _employerProfileRepository = employerProfileRepository;
            _recruiterRepository = recruiterRepository;
            _notificationService = notificationService;
            _hubContext = hubContext;
            _logger = logger;
        }

        // Lấy toàn bộ cuộc trò chuyện (giữ tương thích interface cũ).
        public async Task<List<Message>> GetConversationAsync(Guid applicationId, Guid viewerUserId)
        {
            await EnsureParticipantAsync(applicationId, viewerUserId);
            return await _messageRepository.GetByApplicationAsync(applicationId);
        }

        // Lấy danh sách hội thoại cho cột trái /Messages.
        // Cách chạy: xác định người xem là sinh viên hay nhà tuyển dụng -> lấy các hồ sơ liên quan
        // -> ghép tin nhắn cuối và số chưa đọc -> lọc theo từ khóa -> hoạt động mới nhất xếp trước.
        public async Task<List<MessageThreadViewModel>> GetThreadsAsync(
            Guid viewerUserId,
            string? keyword = null,
            bool unreadOnly = false)
        {
            ViewerScope scope = await ResolveViewerScopeAsync(viewerUserId);
            if (scope.IsBlockedEmployer)
            {
                return new List<MessageThreadViewModel>();
            }

            // Dùng string Include để tránh cảnh báo nullability và khớp quy ước JobPostingRepository.
            IQueryable<Application> query = _applicationRepository.Query()
                .AsNoTracking()
                .Include(nameof(Application.StudentProfile))
                .Include(nameof(Application.JobPosting) + "." + nameof(JobPosting.Company))
                .Include(nameof(Application.JobPosting) + "." + nameof(JobPosting.JobPostingTranslations));

            query = scope.IsEmployer
                ? query.Where(app => app.JobPosting != null && app.JobPosting.CompanyId == scope.CompanyId!.Value)
                : query.Where(app => app.StudentProfile != null && app.StudentProfile.UserId == viewerUserId);

            List<Application> applications = await query.ToListAsync();
            if (applications.Count == 0)
            {
                return new List<MessageThreadViewModel>();
            }

            List<Guid> applicationIds = applications.Select(app => app.Id).ToList();
            Dictionary<Guid, Message> latestMap = await _messageRepository.GetLatestByApplicationsAsync(applicationIds);
            Dictionary<Guid, int> unreadMap = await _messageRepository.CountUnreadByApplicationsAsync(applicationIds, viewerUserId);

            string? normalizedKeyword = TextHelper.TrimOrNull(keyword);
            List<MessageThreadViewModel> threads = new List<MessageThreadViewModel>(applications.Count);

            foreach (Application application in applications)
            {
                latestMap.TryGetValue(application.Id, out Message? latestMessage);
                unreadMap.TryGetValue(application.Id, out int unreadCount);

                if (unreadOnly && unreadCount == 0)
                {
                    continue;
                }

                string jobTitle = ResolveJobTitle(application.JobPosting);
                (string counterpartName, string? counterpartAvatar) = ResolveCounterpart(application, scope.IsEmployer);

                if (normalizedKeyword != null
                    && !counterpartName.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase)
                    && !jobTitle.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? lockReason = GetLockReason(application.CurrentStatusId);
                DateTime? lastSentAtUtc = latestMessage == null ? null : ToUtc(latestMessage.SentAt);
                DateTime fallbackTime = application.LastStatusChangedAt != default
                    ? application.LastStatusChangedAt
                    : application.SubmittedAt;

                threads.Add(new MessageThreadViewModel
                {
                    ApplicationId = application.Id,
                    JobPostingId = application.JobPostingId,
                    JobTitle = jobTitle,
                    CounterpartName = counterpartName,
                    CounterpartAvatarUrl = counterpartAvatar,
                    CounterpartInitials = BuildInitials(counterpartName),
                    ApplicationStatusId = application.CurrentStatusId,
                    ApplicationStatusLabel = GetStatusLabel(application.CurrentStatusId),
                    CanSendMessage = lockReason == null,
                    LockReason = lockReason,
                    HasMessages = latestMessage != null,
                    LastMessageId = latestMessage?.Id,
                    LastMessagePreview = latestMessage == null ? null : BuildMessagePreview(latestMessage),
                    LastMessageSenderUserId = latestMessage?.SenderUserId,
                    LastMessageSentAt = lastSentAtUtc,
                    LastActivityAt = lastSentAtUtc ?? ToUtc(fallbackTime),
                    UnreadCount = unreadCount
                });
            }

            return threads
                .OrderByDescending(thread => thread.LastActivityAt)
                .ToList();
        }

        // Lấy một trang tin nhắn theo mốc (có kiểm tra quyền, khóa gửi tin & tên người gửi).
        // Cách chạy: kiểm tra quyền -> lấy dư một tin để biết còn tin cũ hơn không -> ghép tên người gửi -> trả về trang hội thoại.
        public async Task<MessageConversationPageViewModel> GetConversationPageAsync(
            Guid applicationId,
            Guid viewerUserId,
            DateTime? beforeSentAt = null,
            IReadOnlyCollection<Guid>? excludeIds = null,
            int pageSize = DefaultPageSize)
        {
            (Application application, bool isEmployerViewer) = await EnsureParticipantWithRoleAsync(applicationId, viewerUserId);

            int safePageSize = Math.Clamp(pageSize, MinPageSize, MaxPageSize);
            List<Message> rawMessages = await _messageRepository.GetPageAsync(
                applicationId,
                beforeSentAt,
                excludeIds,
                safePageSize + 1);

            bool hasMore = rawMessages.Count > safePageSize;
            if (hasMore)
            {
                rawMessages.RemoveAt(0);
            }

            Dictionary<Guid, string> senderNameCache = await BuildSenderNameCacheAsync(application, rawMessages);
            (string counterpartName, string? counterpartAvatar) = ResolveCounterpart(application, isEmployerViewer);
            string? lockReason = GetLockReason(application.CurrentStatusId);

            List<MessageItemViewModel> items = rawMessages.Select(message => new MessageItemViewModel
            {
                Id = message.Id,
                ApplicationId = message.ApplicationId,
                SenderUserId = message.SenderUserId,
                SenderName = senderNameCache.TryGetValue(message.SenderUserId, out string? resolvedName)
                    ? resolvedName
                    : "Người dùng",
                IsMine = message.SenderUserId == viewerUserId,
                Body = message.Body,
                AttachmentUrl = message.AttachmentUrl,
                SentAt = ToUtc(message.SentAt),
                ReadAt = ToUtcNullable(message.ReadAt),
                EditedAt = ToUtcNullable(message.EditedAt)
            }).ToList();

            return new MessageConversationPageViewModel
            {
                ApplicationId = application.Id,
                JobPostingId = application.JobPostingId,
                JobTitle = ResolveJobTitle(application.JobPosting),
                ApplicationDetailUrl = isEmployerViewer
                    ? $"/EmployerApplications/Details/{application.Id}"
                    : $"/StudentApplications/Details/{application.Id}",
                CounterpartName = counterpartName,
                CounterpartAvatarUrl = counterpartAvatar,
                CounterpartInitials = BuildInitials(counterpartName),
                ApplicationStatusId = application.CurrentStatusId,
                ApplicationStatusLabel = GetStatusLabel(application.CurrentStatusId),
                CanSendMessage = lockReason == null,
                LockReason = lockReason,
                HasMore = hasMore,
                Messages = items
            };
        }

        // Gửi tin nhắn.
        // Cách chạy: kiểm tra nội dung, quyền và hồ sơ còn mở -> lưu tin nhắn -> đẩy real-time -> tạo thông báo cho người nhận.
        public async Task<Message> SendAsync(Guid applicationId, Guid senderUserId, string body, string? attachmentUrl)
        {
            string trimmedBody = ValidateMessageBody(body);
            string? safeAttachmentUrl = ValidateAttachmentUrl(attachmentUrl);

            Application application = await EnsureParticipantAsync(applicationId, senderUserId);
            EnsureConversationOpen(application);

            // SentAt do DB tự gán.
            Message newMessage = new Message
            {
                ApplicationId = applicationId,
                SenderUserId = senderUserId,
                Body = trimmedBody,
                AttachmentUrl = safeAttachmentUrl
            };

            await _messageRepository.AddAsync(newMessage);
            await _messageRepository.SaveChangesAsync();

            List<Guid> participantUserIds = await GetParticipantUserIdsAsync(application);
            string senderName = await ResolveSenderNameAsync(application, senderUserId);

            await PushMessageCreatedSafeAsync(newMessage, senderName, participantUserIds);
            await NotifyRecipientsSafeAsync(application, newMessage, senderUserId, senderName, participantUserIds);

            return newMessage;
        }

        // Đánh dấu đã đọc (vẫn cho phép trên hồ sơ đã khóa để xóa badge chưa đọc).
        // Cách chạy: đánh dấu các tin của bên kia là đã đọc -> báo real-time để bên gửi thấy "đã xem".
        public async Task MarkAsReadAsync(Guid applicationId, Guid readerUserId)
        {
            Application application = await EnsureParticipantAsync(applicationId, readerUserId);

            List<Message> unreadMessages = await _messageRepository.GetUnreadAsync(applicationId, readerUserId);
            if (unreadMessages.Count == 0)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            List<Guid> messageIds = new List<Guid>(unreadMessages.Count);
            foreach (Message message in unreadMessages)
            {
                message.ReadAt = now;
                messageIds.Add(message.Id);
            }
            await _messageRepository.SaveChangesAsync();

            List<Guid> participantUserIds = await GetParticipantUserIdsAsync(application);
            await PushEventSafeAsync(
                participantUserIds,
                RealtimeEvents.MessagesRead,
                new
                {
                    applicationId,
                    readerUserId,
                    readAt = now,
                    messageIds
                },
                "MessagesRead",
                applicationId);
        }

        // Đếm số tin chưa đọc trong một hồ sơ.
        public async Task<int> CountUnreadAsync(Guid applicationId, Guid readerUserId)
        {
            await EnsureParticipantAsync(applicationId, readerUserId);
            return await _messageRepository.CountUnreadAsync(applicationId, readerUserId);
        }

        // Đếm tổng số tin chưa đọc trên mọi hồ sơ của người dùng hiện tại.
        public async Task<int> CountTotalUnreadAsync(Guid viewerUserId)
        {
            ViewerScope scope = await ResolveViewerScopeAsync(viewerUserId);
            if (scope.IsBlockedEmployer)
            {
                return 0;
            }

            IQueryable<Application> query = _applicationRepository.Query().AsNoTracking();
            query = scope.IsEmployer
                ? query.Where(app => app.JobPosting != null && app.JobPosting.CompanyId == scope.CompanyId!.Value)
                : query.Where(app => app.StudentProfile != null && app.StudentProfile.UserId == viewerUserId);

            List<Guid> applicationIds = await query.Select(app => app.Id).ToListAsync();
            Dictionary<Guid, int> unreadMap = await _messageRepository.CountUnreadByApplicationsAsync(applicationIds, viewerUserId);
            return unreadMap.Values.Sum();
        }

        // Sửa tin nhắn của chính mình (khóa nếu hồ sơ đã Rejected / Withdrawn).
        // Cách chạy: tin phải của mình, chưa xóa và hồ sơ còn mở -> lưu nội dung mới -> cập nhật real-time cho hai bên.
        public async Task EditAsync(Guid messageId, Guid senderUserId, string newBody)
        {
            string trimmedBody = ValidateMessageBody(newBody);

            Message message = await GetOwnMessageAsync(messageId, senderUserId);
            if (message.DeletedAt.HasValue)
            {
                throw new InvalidOperationException("Tin nhắn đã bị xóa, không thể chỉnh sửa.");
            }

            Application application = await EnsureParticipantAsync(message.ApplicationId, senderUserId);
            EnsureConversationOpen(application);

            DateTime editedAt = DateTime.UtcNow;
            message.Body = trimmedBody;
            message.EditedAt = editedAt;
            await _messageRepository.SaveChangesAsync();

            List<Guid> participantUserIds = await GetParticipantUserIdsAsync(application);
            await PushEventSafeAsync(
                participantUserIds,
                RealtimeEvents.MessageEdited,
                new
                {
                    id = message.Id,
                    applicationId = message.ApplicationId,
                    body = message.Body,
                    editedAt
                },
                "MessageEdited",
                message.ApplicationId);
        }

        // Xóa mềm tin nhắn của chính mình (khóa nếu hồ sơ đã Rejected / Withdrawn).
        // Cách chạy: đánh dấu DeletedAt rồi báo real-time để hai bên ẩn tin nhắn.
        public async Task DeleteAsync(Guid messageId, Guid senderUserId)
        {
            Message message = await GetOwnMessageAsync(messageId, senderUserId);
            Application application = await EnsureParticipantAsync(message.ApplicationId, senderUserId);
            EnsureConversationOpen(application);

            if (message.DeletedAt.HasValue)
            {
                return;
            }

            DateTime deletedAt = DateTime.UtcNow;
            message.DeletedAt = deletedAt;
            await _messageRepository.SaveChangesAsync();

            List<Guid> participantUserIds = await GetParticipantUserIdsAsync(application);
            await PushEventSafeAsync(
                participantUserIds,
                RealtimeEvents.MessageDeleted,
                new
                {
                    id = message.Id,
                    applicationId = message.ApplicationId,
                    deletedAt
                },
                "MessageDeleted",
                message.ApplicationId);
        }

        // ===== Quy tắc khóa gửi tin & quyền truy cập =====

        private static string? GetLockReason(byte statusId) => statusId switch
        {
            ApplicationStatusIds.Rejected => "Hồ sơ đã bị từ chối. Cuộc trò chuyện đã chuyển sang chế độ chỉ xem.",
            ApplicationStatusIds.Withdrawn => "Ứng viên đã rút hồ sơ. Cuộc trò chuyện đã chuyển sang chế độ chỉ xem.",
            _ => null
        };

        // Hồ sơ đã dừng thì chỉ được xem, không gửi / sửa / xóa.
        private static void EnsureConversationOpen(Application application)
        {
            string? lockReason = GetLockReason(application.CurrentStatusId);
            if (lockReason != null)
            {
                throw new InvalidOperationException(lockReason);
            }
        }

        // Xác định người xem: sinh viên, nhà tuyển dụng của công ty nào, hay nhà tuyển dụng chưa đủ quyền.
        private async Task<ViewerScope> ResolveViewerScopeAsync(Guid userId)
        {
            EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(userId);
            if (employerProfile != null)
            {
                CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfile.Id);
                bool isApprovedActive = membership != null
                    && membership.JoinStatus == RecruiterJoinStatuses.Active
                    && membership.Company?.VerificationStatus == CompanyVerificationStatuses.Approved;

                return isApprovedActive
                    ? new ViewerScope(true, membership!.CompanyId, false)
                    : new ViewerScope(true, null, true);
            }

            return new ViewerScope(false, null, false);
        }

        // Kiểm tra người dùng thuộc cuộc trò chuyện và trả về hồ sơ.
        private async Task<Application> EnsureParticipantAsync(Guid applicationId, Guid userId)
        {
            (Application application, _) = await EnsureParticipantWithRoleAsync(applicationId, userId);
            return application;
        }

        // Cho vào nếu là sinh viên của hồ sơ hoặc thành viên đang hoạt động của công ty đã xác minh; còn lại báo không có quyền.
        private async Task<(Application Application, bool IsEmployerViewer)> EnsureParticipantWithRoleAsync(
            Guid applicationId,
            Guid userId)
        {
            Application? application = await _applicationRepository.GetDetailAsync(applicationId);
            if (application == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }

            if (application.StudentProfile != null && application.StudentProfile.UserId == userId)
            {
                return (application, false);
            }

            EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(userId);
            if (employerProfile != null)
            {
                CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfile.Id);
                bool isApprovedCompanyMember = membership != null
                    && application.JobPosting != null
                    && membership.CompanyId == application.JobPosting.CompanyId
                    && membership.JoinStatus == RecruiterJoinStatuses.Active
                    && membership.Company?.VerificationStatus == CompanyVerificationStatuses.Approved;

                if (isApprovedCompanyMember)
                {
                    return (application, true);
                }
            }

            throw new UnauthorizedAccessException("Bạn không có quyền truy cập cuộc trò chuyện này.");
        }

        // Lấy tin nhắn do chính người dùng gửi; tin của người khác coi như không tồn tại.
        private async Task<Message> GetOwnMessageAsync(Guid messageId, Guid senderUserId)
        {
            Message? message = await _messageRepository.GetByIdAsync(messageId);
            if (message == null || message.SenderUserId != senderUserId)
            {
                throw new KeyNotFoundException("Không tìm thấy tin nhắn.");
            }
            return message;
        }

        // ===== Các hàm phụ kiểm tra dữ liệu, hiển thị & real-time =====

        private static string ValidateMessageBody(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                throw new ArgumentException("Nội dung tin nhắn không được để trống.");
            }

            string trimmed = body.Trim();
            if (trimmed.Length > MaxMessageLength)
            {
                throw new ArgumentException($"Nội dung tin nhắn tối đa {MaxMessageLength} ký tự.");
            }

            return trimmed;
        }

        // Chỉ nhận đường dẫn nội bộ hoặc http / https, chặn các dạng link nguy hiểm.
        private static string? ValidateAttachmentUrl(string? attachmentUrl)
        {
            string? trimmed = TextHelper.TrimOrNull(attachmentUrl);
            if (trimmed == null)
            {
                return null;
            }

            bool isSafeLocal = trimmed.StartsWith('/')
                && !trimmed.StartsWith("//", StringComparison.Ordinal)
                && !trimmed.StartsWith("/\\", StringComparison.Ordinal);

            bool isSafeAbsolute = Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

            if (!isSafeLocal && !isSafeAbsolute)
            {
                throw new ArgumentException("Đường dẫn tệp đính kèm không hợp lệ.");
            }

            return trimmed;
        }

        // Danh sách tài khoản nhận sự kiện: sinh viên và mọi nhà tuyển dụng đang hoạt động của công ty.
        private async Task<List<Guid>> GetParticipantUserIdsAsync(Application application)
        {
            HashSet<Guid> userIds = new HashSet<Guid>();
            if (application.StudentProfile != null)
            {
                userIds.Add(application.StudentProfile.UserId);
            }

            if (application.JobPosting != null)
            {
                List<CompanyRecruiter> recruiters = await _recruiterRepository.GetByCompanyAsync(
                    application.JobPosting.CompanyId,
                    RecruiterJoinStatuses.Active);

                foreach (CompanyRecruiter recruiter in recruiters)
                {
                    if (recruiter.EmployerProfile != null)
                    {
                        userIds.Add(recruiter.EmployerProfile.UserId);
                    }
                }
            }

            return userIds.ToList();
        }

        // Tra tên người gửi một lần cho cả trang tin nhắn để không truy vấn lặp lại.
        private async Task<Dictionary<Guid, string>> BuildSenderNameCacheAsync(
            Application application,
            List<Message> messages)
        {
            Dictionary<Guid, string> cache = new Dictionary<Guid, string>();
            Guid? studentUserId = application.StudentProfile?.UserId;
            if (studentUserId.HasValue)
            {
                string studentName = string.IsNullOrWhiteSpace(application.StudentProfile?.FullName)
                    ? "Ứng viên"
                    : application.StudentProfile.FullName.Trim();
                cache[studentUserId.Value] = studentName;
            }

            foreach (Guid senderUserId in messages.Select(message => message.SenderUserId).Distinct())
            {
                if (cache.ContainsKey(senderUserId))
                {
                    continue;
                }

                EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(senderUserId);
                cache[senderUserId] = string.IsNullOrWhiteSpace(employerProfile?.FullName)
                    ? "Nhà tuyển dụng"
                    : employerProfile.FullName.Trim();
            }

            return cache;
        }

        // Tên hiển thị của người gửi một tin nhắn.
        private async Task<string> ResolveSenderNameAsync(Application application, Guid senderUserId)
        {
            if (application.StudentProfile != null && application.StudentProfile.UserId == senderUserId)
            {
                return string.IsNullOrWhiteSpace(application.StudentProfile.FullName)
                    ? "Ứng viên"
                    : application.StudentProfile.FullName.Trim();
            }

            EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(senderUserId);
            return string.IsNullOrWhiteSpace(employerProfile?.FullName)
                ? "Nhà tuyển dụng"
                : employerProfile.FullName.Trim();
        }

        // Tên và ảnh của bên kia: nhà tuyển dụng thấy sinh viên, sinh viên thấy công ty.
        private static (string Name, string? AvatarUrl) ResolveCounterpart(Application application, bool isEmployerViewer)
        {
            if (isEmployerViewer)
            {
                string studentName = string.IsNullOrWhiteSpace(application.StudentProfile?.FullName)
                    ? "Ứng viên"
                    : application.StudentProfile.FullName.Trim();
                return (studentName, application.StudentProfile?.AvatarUrl);
            }

            Company? company = application.JobPosting?.Company;
            string companyName = string.IsNullOrWhiteSpace(company?.NameVi)
                ? "Doanh nghiệp"
                : company.NameVi.Trim();
            return (companyName, company?.LogoUrl);
        }

        // Tiêu đề tiếng Việt của tin, cắt còn 120 ký tự.
        private static string ResolveJobTitle(JobPosting? posting)
        {
            if (posting == null || posting.JobPostingTranslations.Count == 0)
            {
                return "Tin tuyển dụng";
            }

            string rawTitle = JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese).Title;
            return string.IsNullOrWhiteSpace(rawTitle) ? "Tin tuyển dụng" : TruncateText(rawTitle, 120);
        }

        // Đoạn xem trước của tin nhắn cuối trong danh sách.
        private static string BuildMessagePreview(Message message)
        {
            if (!string.IsNullOrWhiteSpace(message.Body))
            {
                return TruncateText(message.Body, 80);
            }

            return string.IsNullOrWhiteSpace(message.AttachmentUrl) ? string.Empty : "[Tệp đính kèm]";
        }

        // Hai chữ cái đầu để hiện khi không có ảnh đại diện.
        private static string BuildInitials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "U";
            }

            string[] parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                return parts[0].Length >= 2
                    ? parts[0][..2].ToUpperInvariant()
                    : parts[0].ToUpperInvariant();
            }

            return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
        }

        // Gắn nhãn UTC cho thời gian lấy từ DB để trình duyệt đổi đúng giờ địa phương.
        private static DateTime ToUtc(DateTime value)
        {
            DateTime safe = value == default ? DateTime.UtcNow : value;
            return safe.Kind == DateTimeKind.Local
                ? safe.ToUniversalTime()
                : DateTime.SpecifyKind(safe, DateTimeKind.Utc);
        }

        // Như ToUtc nhưng cho phép giá trị trống.
        private static DateTime? ToUtcNullable(DateTime? value) =>
            value.HasValue ? ToUtc(value.Value) : null;

        // Đẩy tin nhắn mới tới màn hình của mọi người trong cuộc trò chuyện.
        private async Task PushMessageCreatedSafeAsync(
            Message message,
            string senderName,
            List<Guid> participantUserIds)
        {
            var payload = new
            {
                id = message.Id,
                applicationId = message.ApplicationId,
                senderUserId = message.SenderUserId,
                senderName,
                body = message.Body,
                attachmentUrl = message.AttachmentUrl,
                sentAt = ToUtc(message.SentAt),
                readAt = ToUtcNullable(message.ReadAt),
                editedAt = ToUtcNullable(message.EditedAt)
            };

            await PushEventSafeAsync(
                participantUserIds,
                RealtimeEvents.ReceiveMessage,
                payload,
                "ReceiveMessage",
                message.ApplicationId);
        }

        // Gửi một sự kiện SignalR; lỗi chỉ ghi log vì dữ liệu đã lưu trong DB.
        private async Task PushEventSafeAsync(
            List<Guid> recipientUserIds,
            string eventName,
            object payload,
            string logLabel,
            Guid applicationId)
        {
            if (recipientUserIds.Count == 0)
            {
                return;
            }

            try
            {
                List<string> userKeys = recipientUserIds.Select(id => id.ToString()).ToList();
                await _hubContext.Clients.Users(userKeys).SendAsync(eventName, payload);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không đẩy được sự kiện SignalR {EventName} cho đơn {ApplicationId}.",
                    logLabel,
                    applicationId);
            }
        }

        // Tạo thông báo cho người nhận (trừ người gửi); đang có thông báo chưa đọc của cuộc này thì không tạo thêm.
        private async Task NotifyRecipientsSafeAsync(
            Application application,
            Message message,
            Guid senderUserId,
            string senderName,
            List<Guid> participantUserIds)
        {
            string threadUrl = $"/Messages?applicationId={application.Id}";
            string preview = TruncateText(message.Body, 120);

            foreach (Guid recipientUserId in participantUserIds)
            {
                if (recipientUserId == senderUserId)
                {
                    continue;
                }

                try
                {
                    // Chống spam chuông: bỏ qua nếu người nhận đang còn thông báo tin nhắn chưa đọc của đúng đơn này.
                    List<Notification> recent = await _notificationService.GetLatestAsync(recipientUserId, 20);
                    bool alreadyHasUnreadForThread = recent.Any(n =>
                        !n.ReadAt.HasValue &&
                        string.Equals(n.Type, NotificationTypes.NewMessage, StringComparison.Ordinal) &&
                        string.Equals(n.LinkUrl, threadUrl, StringComparison.OrdinalIgnoreCase));

                    if (alreadyHasUnreadForThread)
                    {
                        continue;
                    }

                    await _notificationService.CreateAsync(
                        recipientUserId,
                        NotificationTypes.NewMessage,
                        "Tin nhắn mới",
                        $"{senderName}: {preview}",
                        threadUrl,
                        NotificationEntityTypes.Message,
                        message.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Không tạo được thông báo tin nhắn {MessageId} cho user {UserId}.",
                        message.Id,
                        recipientUserId);
                }
            }
        }

        // Cắt chữ quá dài và thêm dấu ba chấm.
        private static string TruncateText(string value, int maxLength)
        {
            string trimmed = value.Trim();
            return trimmed.Length <= maxLength
                ? trimmed
                : string.Concat(trimmed.AsSpan(0, maxLength - 1), "…");
        }

        // Tên tiếng Việt của trạng thái hồ sơ.
        private static string GetStatusLabel(byte statusId) => statusId switch
        {
            ApplicationStatusIds.Submitted => "Đã nộp",
            ApplicationStatusIds.Reviewing => "Đang xem xét",
            ApplicationStatusIds.Interviewing => "Đang phỏng vấn",
            ApplicationStatusIds.Offered => "Đề nghị nhận việc",
            ApplicationStatusIds.Hired => "Đã tuyển",
            ApplicationStatusIds.Rejected => "Từ chối",
            ApplicationStatusIds.Withdrawn => "Đã rút hồ sơ",
            _ => "Đã cập nhật"
        };

        private readonly record struct ViewerScope(bool IsEmployer, Guid? CompanyId, bool IsBlockedEmployer);
    }
}