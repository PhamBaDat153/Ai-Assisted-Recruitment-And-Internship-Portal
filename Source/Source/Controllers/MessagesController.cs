using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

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

        [HttpGet]
        public async Task<IActionResult> Index(Guid? applicationId = null)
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

        [HttpGet]
        public async Task<IActionResult> Threads(string? keyword = null, bool unreadOnly = false)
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

        [HttpGet]
        public async Task<IActionResult> Conversation(Guid applicationId)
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

        [HttpGet]
        public async Task<IActionResult> History(
            Guid applicationId,
            DateTime? beforeSentAt = null,
            [FromQuery] List<Guid>? excludeIds = null,
            int pageSize = DefaultPageSize)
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

        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            if (!TryGetCurrentUserId(out Guid userId))
            {
                return Unauthorized();
            }

            int unreadCount = await _messageService.CountTotalUnreadAsync(userId);
            return Json(new { unreadCount });
        }

        [HttpPost]
        public async Task<IActionResult> Send(Guid applicationId, string body)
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

        [HttpPost]
        public async Task<IActionResult> MarkRead(Guid applicationId)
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

        [HttpPost]
        public async Task<IActionResult> Edit(Guid messageId, string body)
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

        [HttpPost]
        public async Task<IActionResult> Delete(Guid messageId)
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

        private bool TryGetCurrentUserId(out Guid userId)
        {
            return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }

        private string GetCurrentDisplayName()
        {
            return string.IsNullOrWhiteSpace(User.Identity?.Name)
                ? "Bạn"
                : User.Identity.Name.Trim();
        }

        private static DateTime ToUtc(DateTime value)
        {
            DateTime safe = value == default ? DateTime.UtcNow : value;
            return safe.Kind == DateTimeKind.Local
                ? safe.ToUniversalTime()
                : DateTime.SpecifyKind(safe, DateTimeKind.Utc);
        }

        private static object ToThreadDto(MessageThreadViewModel t, Guid currentUserId) => new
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

        private static object ToMessageDto(MessageItemViewModel m) => new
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

        private static object ToConversationDto(MessageConversationPageViewModel c) => new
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