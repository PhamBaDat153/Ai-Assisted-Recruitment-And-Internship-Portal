using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private const int DefaultPageSize = 30;
        private readonly IMessageService _messageService;

        public MessagesController(IMessageService messageService)
        {
            _messageService = messageService;
        }

        // Trang tin nhắn. Cách chạy:
        // 1. Lấy danh sách cuộc trò chuyện của người dùng.
        // 2. Mở cuộc trò chuyện được chọn trên URL, không có thì mở cuộc mới nhất, và đánh dấu đã đọc.
        [HttpGet]
        public async Task<IActionResult> Index(Guid? applicationId = null)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Challenge();
                }

                List<MessageThreadViewModel> threads = await _messageService.GetThreadsAsync(userId);
                MessageConversationPageViewModel? selected = null;
                bool hasExplicitSelection = applicationId.HasValue;

                Guid? targetAppId = applicationId ?? threads.FirstOrDefault()?.ApplicationId;
                if (targetAppId.HasValue)
                {
                    try
                    {
                        selected = await _messageService.GetConversationPageAsync(
                            targetAppId.Value,
                            userId,
                            beforeSentAt: null,
                            excludeIds: null,
                            pageSize: DefaultPageSize);

                        await _messageService.MarkAsReadAsync(targetAppId.Value, userId);

                        MessageThreadViewModel? activeThread = threads
                            .FirstOrDefault(t => t.ApplicationId == targetAppId.Value);
                        if (activeThread != null)
                        {
                            activeThread.UnreadCount = 0;
                        }
                    }
                    catch (KeyNotFoundException)
                    {
                        if (hasExplicitSelection)
                        {
                            TempData["ErrorMessage"] = "Không tìm thấy cuộc trò chuyện hoặc hồ sơ ứng tuyển.";
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        if (hasExplicitSelection)
                        {
                            TempData["ErrorMessage"] = "Bạn không có quyền truy cập cuộc trò chuyện này.";
                        }
                    }
                }

                var viewModel = new MessagesIndexViewModel
                {
                    CurrentUserId = userId,
                    HasExplicitSelection = hasExplicitSelection,
                    TotalUnreadCount = threads.Sum(t => t.UnreadCount),
                    Threads = threads,
                    SelectedConversation = selected
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API danh sách cuộc trò chuyện (JSON), dùng khi tìm kiếm hoặc lọc chưa đọc.
        [HttpGet]
        public async Task<IActionResult> Threads(string? keyword = null, bool unreadOnly = false)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                List<MessageThreadViewModel> threads = await _messageService.GetThreadsAsync(userId, keyword, unreadOnly);
                return Json(new
                {
                    ok = true,
                    threads = threads.Select(t => ToThreadDto(t, userId)).ToList()
                });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API mở một cuộc trò chuyện (JSON): lấy trang tin nhắn mới nhất, đánh dấu đã đọc, trả tổng số chưa đọc.
        [HttpGet]
        public async Task<IActionResult> Conversation(Guid applicationId)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                try
                {
                    MessageConversationPageViewModel page = await _messageService.GetConversationPageAsync(
                        applicationId,
                        userId,
                        beforeSentAt: null,
                        excludeIds: null,
                        pageSize: DefaultPageSize);

                    await _messageService.MarkAsReadAsync(applicationId, userId);
                    int totalUnread = await _messageService.CountTotalUnreadAsync(userId);

                    return Json(new
                    {
                        ok = true,
                        totalUnread,
                        conversation = ToConversationDto(page)
                    });
                }
                catch (KeyNotFoundException ex)
                {
                    return NotFound(new { ok = false, message = ex.Message });
                }
                catch (UnauthorizedAccessException ex)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new { ok = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API tải tin nhắn cũ hơn khi cuộn lên (JSON).
        // beforeSentAt là mốc thời gian, excludeIds là các tin đã có trên màn hình để không lặp.
        [HttpGet]
        public async Task<IActionResult> History(
            Guid applicationId,
            DateTime? beforeSentAt = null,
            [FromQuery] List<Guid>? excludeIds = null,
            int pageSize = DefaultPageSize)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                try
                {
                    MessageConversationPageViewModel page = await _messageService.GetConversationPageAsync(
                        applicationId,
                        userId,
                        beforeSentAt,
                        excludeIds,
                        pageSize);

                    return Json(new
                    {
                        ok = true,
                        hasMore = page.HasMore,
                        messages = page.Messages.Select(ToMessageDto).ToList()
                    });
                }
                catch (KeyNotFoundException ex)
                {
                    return NotFound(new { ok = false, message = ex.Message });
                }
                catch (UnauthorizedAccessException ex)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new { ok = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API tổng số tin nhắn chưa đọc, dùng cho số đỏ trên menu.
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                int unreadCount = await _messageService.CountTotalUnreadAsync(userId);
                return Json(new { unreadCount });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API gửi tin nhắn. Service kiểm tra quyền và lưu; lỗi trả mã 400 / 403 / 404 kèm thông báo.
        [HttpPost]
        public async Task<IActionResult> Send(Guid applicationId, string body)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                try
                {
                    Message message = await _messageService.SendAsync(applicationId, userId, body, attachmentUrl: null);
                    DateTime sentAtUtc = ToUtc(message.SentAt);

                    return Json(new
                    {
                        ok = true,
                        message = new
                        {
                            id = message.Id,
                            applicationId = message.ApplicationId,
                            senderUserId = message.SenderUserId,
                            senderName = GetCurrentDisplayName(),
                            isMine = true,
                            body = message.Body,
                            attachmentUrl = message.AttachmentUrl,
                            sentAt = sentAtUtc,
                            readAt = (DateTime?)null,
                            editedAt = (DateTime?)null
                        }
                    });
                }
                catch (KeyNotFoundException ex)
                {
                    return NotFound(new { ok = false, message = ex.Message });
                }
                catch (UnauthorizedAccessException ex)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new { ok = false, message = ex.Message });
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(new { ok = false, message = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    return BadRequest(new { ok = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API đánh dấu đã đọc cả cuộc trò chuyện, trả tổng số chưa đọc còn lại.
        [HttpPost]
        public async Task<IActionResult> MarkRead(Guid applicationId)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                try
                {
                    await _messageService.MarkAsReadAsync(applicationId, userId);
                    int totalUnread = await _messageService.CountTotalUnreadAsync(userId);
                    return Json(new { ok = true, totalUnread });
                }
                catch (KeyNotFoundException ex)
                {
                    return NotFound(new { ok = false, message = ex.Message });
                }
                catch (UnauthorizedAccessException ex)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new { ok = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API sửa tin nhắn của chính mình.
        [HttpPost]
        public async Task<IActionResult> Edit(Guid messageId, string body)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                try
                {
                    await _messageService.EditAsync(messageId, userId, body);
                    return Json(new
                    {
                        ok = true,
                        id = messageId,
                        body = body.Trim(),
                        editedAt = DateTime.UtcNow
                    });
                }
                catch (KeyNotFoundException ex)
                {
                    return NotFound(new { ok = false, message = ex.Message });
                }
                catch (UnauthorizedAccessException ex)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new { ok = false, message = ex.Message });
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(new { ok = false, message = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    return BadRequest(new { ok = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API xóa (mềm) tin nhắn của chính mình.
        [HttpPost]
        public async Task<IActionResult> Delete(Guid messageId)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                try
                {
                    await _messageService.DeleteAsync(messageId, userId);
                    return Json(new { ok = true, id = messageId });
                }
                catch (KeyNotFoundException ex)
                {
                    return NotFound(new { ok = false, message = ex.Message });
                }
                catch (UnauthorizedAccessException ex)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new { ok = false, message = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    return BadRequest(new { ok = false, message = ex.Message });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // Đọc Id người dùng từ cookie đăng nhập; trả false nếu không đọc được.
        private bool TryGetCurrentUserId(out Guid userId)
        {
            try
            {
                return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(TryGetCurrentUserId));
                throw;
            }
        }

        // Tên hiển thị của người đang đăng nhập.
        private string GetCurrentDisplayName()
        {
            try
            {
                return string.IsNullOrWhiteSpace(User.Identity?.Name)
                    ? "Bạn"
                    : User.Identity.Name.Trim();
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(GetCurrentDisplayName));
                throw;
            }
        }

        // Gắn nhãn UTC cho thời gian để JavaScript đổi đúng sang giờ máy người xem.
        private static DateTime ToUtc(DateTime value)
        {
            try
            {
                DateTime safe = value == default ? DateTime.UtcNow : value;
                return safe.Kind == DateTimeKind.Local
                    ? safe.ToUniversalTime()
                    : DateTime.SpecifyKind(safe, DateTimeKind.Utc);
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(ToUtc));
                throw;
            }
        }

        // Chọn các trường của cuộc trò chuyện để trả về JSON.
        private static object ToThreadDto(MessageThreadViewModel t, Guid currentUserId)
        {
            try
            {
                return new
                {
                    applicationId = t.ApplicationId,
                    jobPostingId = t.JobPostingId,
                    jobTitle = t.JobTitle,
                    counterpartName = t.CounterpartName,
                    counterpartAvatarUrl = t.CounterpartAvatarUrl,
                    counterpartInitials = t.CounterpartInitials,
                    applicationStatusId = t.ApplicationStatusId,
                    applicationStatusLabel = t.ApplicationStatusLabel,
                    canSendMessage = t.CanSendMessage,
                    lockReason = t.LockReason,
                    hasMessages = t.HasMessages,
                    lastMessageId = t.LastMessageId,
                    lastMessagePreview = t.LastMessagePreview,
                    lastMessageIsMine = t.LastMessageSenderUserId.HasValue && t.LastMessageSenderUserId.Value == currentUserId,
                    lastMessageSentAt = t.LastMessageSentAt,
                    lastActivityAt = t.LastActivityAt,
                    unreadCount = t.UnreadCount
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(ToThreadDto));
                throw;
            }
        }

        // Chọn các trường của một tin nhắn để trả về JSON.
        private static object ToMessageDto(MessageItemViewModel m)
        {
            try
            {
                return new
                {
                    id = m.Id,
                    applicationId = m.ApplicationId,
                    senderUserId = m.SenderUserId,
                    senderName = m.SenderName,
                    isMine = m.IsMine,
                    body = m.Body,
                    attachmentUrl = m.AttachmentUrl,
                    sentAt = m.SentAt,
                    readAt = m.ReadAt,
                    editedAt = m.EditedAt
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(ToMessageDto));
                throw;
            }
        }

        // Chọn các trường của trang hội thoại (kèm danh sách tin nhắn) để trả về JSON.
        private static object ToConversationDto(MessageConversationPageViewModel c)
        {
            try
            {
                return new
                {
                    applicationId = c.ApplicationId,
                    jobPostingId = c.JobPostingId,
                    jobTitle = c.JobTitle,
                    applicationDetailUrl = c.ApplicationDetailUrl,
                    counterpartName = c.CounterpartName,
                    counterpartAvatarUrl = c.CounterpartAvatarUrl,
                    counterpartInitials = c.CounterpartInitials,
                    applicationStatusId = c.ApplicationStatusId,
                    applicationStatusLabel = c.ApplicationStatusLabel,
                    canSendMessage = c.CanSendMessage,
                    lockReason = c.LockReason,
                    hasMore = c.HasMore,
                    messages = c.Messages.Select(ToMessageDto).ToList()
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(ToConversationDto));
                throw;
            }
        }
    }
}

namespace Source.Models.ViewModels
{
    /// <summary>
    /// Dữ liệu khởi tạo cho trang /Messages (split-pane 2 cột).
    /// </summary>
    public class MessagesIndexViewModel
    {
        public Guid CurrentUserId { get; set; }
        public bool HasExplicitSelection { get; set; }
        public int TotalUnreadCount { get; set; }
        public List<MessageThreadViewModel> Threads { get; set; } = new();
        public MessageConversationPageViewModel? SelectedConversation { get; set; }
    }
}