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
    public class NotificationsController : Controller
    {
        private const int DefaultPageSize = 15;
        private const int MaxFetchCount = 200;

        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        // Trang thông báo. Cách chạy: lấy tối đa 200 thông báo mới nhất -> lọc chưa đọc (nếu chọn) -> cắt trang 15 dòng.
        [HttpGet]
        public async Task<IActionResult> Index(string? filter = "all", int page = 1)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Challenge();
                }

                string normalizedFilter = string.Equals(filter, "unread", StringComparison.OrdinalIgnoreCase)
                    ? "unread"
                    : "all";

                List<Notification> fetched = await _notificationService.GetLatestAsync(userId, MaxFetchCount);
                int unreadCount = await _notificationService.CountUnreadAsync(userId);

                IEnumerable<Notification> filtered = normalizedFilter == "unread"
                    ? fetched.Where(n => !n.ReadAt.HasValue)
                    : fetched;

                List<Notification> filteredList = filtered.ToList();
                int totalCount = filteredList.Count;
                int totalPages = totalCount <= 0 ? 1 : (int)Math.Ceiling(totalCount / (double)DefaultPageSize);
                int currentPage = Math.Clamp(page, 1, totalPages);

                DateTime nowUtc = DateTime.UtcNow;
                List<NotificationItemViewModel> pageItems = filteredList
                    .Skip((currentPage - 1) * DefaultPageSize)
                    .Take(DefaultPageSize)
                    .Select(n => NotificationUiHelper.ToItemViewModel(n, nowUtc))
                    .ToList();

                var viewModel = new NotificationIndexViewModel
                {
                    Filter = normalizedFilter,
                    CurrentPage = currentPage,
                    PageSize = DefaultPageSize,
                    TotalCount = totalCount,
                    UnreadCount = unreadCount,
                    IsCapped = fetched.Count >= MaxFetchCount,
                    Items = pageItems
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API cho chuông thông báo: vài thông báo mới nhất và số chưa đọc.
        [HttpGet]
        public async Task<IActionResult> Recent(int take = 8)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                int safeTake = Math.Clamp(take, 1, 15);
                List<Notification> latest = await _notificationService.GetLatestAsync(userId, safeTake);
                int unreadCount = await _notificationService.CountUnreadAsync(userId);
                DateTime nowUtc = DateTime.UtcNow;

                var items = latest.Select(n =>
                {
                    NotificationItemViewModel vm = NotificationUiHelper.ToItemViewModel(n, nowUtc);
                    return new
                    {
                        id = vm.Id,
                        type = vm.Type,
                        typeLabel = vm.TypeLabel,
                        iconClass = vm.IconClass,
                        accentClass = vm.AccentClass,
                        title = vm.Title,
                        body = vm.Body,
                        linkUrl = vm.LinkUrl,
                        isRead = vm.IsRead,
                        createdAt = vm.CreatedAtUtcIso,
                        createdAtDisplay = vm.CreatedAtDisplay,
                        relativeTime = vm.RelativeTime
                    };
                }).ToList();

                return Json(new { unreadCount, items });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // API số thông báo chưa đọc.
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Unauthorized();
                }

                int unreadCount = await _notificationService.CountUnreadAsync(userId);
                return Json(new { unreadCount });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // Đánh dấu một thông báo đã đọc. JavaScript gọi thì trả JSON, bấm từ trang thì quay lại danh sách.
        [HttpPost]
        public async Task<IActionResult> MarkRead(Guid id, string? filter = "all", int page = 1)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return WantsJson() ? Unauthorized() : Challenge();
                }

                try
                {
                    await _notificationService.MarkAsReadAsync(id, userId);
                }
                catch (KeyNotFoundException)
                {
                    if (WantsJson())
                    {
                        return NotFound(new { ok = false, message = "Không tìm thấy thông báo." });
                    }

                    TempData["ErrorMessage"] = "Không tìm thấy thông báo.";
                    return RedirectToAction(nameof(Index), new { filter, page });
                }

                if (WantsJson())
                {
                    int unreadCount = await _notificationService.CountUnreadAsync(userId);
                    return Json(new { ok = true, unreadCount });
                }

                return RedirectToAction(nameof(Index), new { filter, page });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // Bấm vào thông báo: đánh dấu đã đọc rồi chuyển tới link của nó.
        // Chỉ chuyển tới đường dẫn nội bộ để tránh bị dẫn sang trang lạ.
        [HttpPost]
        public async Task<IActionResult> Open(Guid id, string? returnUrl = null)
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return Challenge();
                }

                List<Notification> notifications = await _notificationService.GetLatestAsync(userId, MaxFetchCount);
                Notification? target = notifications.FirstOrDefault(n => n.Id == id);

                try
                {
                    await _notificationService.MarkAsReadAsync(id, userId);
                }
                catch (KeyNotFoundException)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông báo.";
                    return RedirectToAction(nameof(Index));
                }

                string? safeLink = NotificationUiHelper.GetSafeLocalUrl(target?.LinkUrl);
                if (!string.IsNullOrEmpty(safeLink) && Url.IsLocalUrl(safeLink))
                {
                    return Redirect(safeLink);
                }

                string? safeFallback = NotificationUiHelper.GetSafeLocalUrl(returnUrl);
                if (!string.IsNullOrEmpty(safeFallback) && Url.IsLocalUrl(safeFallback))
                {
                    return Redirect(safeFallback);
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // Đánh dấu tất cả đã đọc; trả JSON hoặc quay lại trang tùy nơi gọi.
        [HttpPost]
        public async Task<IActionResult> MarkAllRead(string? filter = "all")
        {
            try
            {
                if (!TryGetCurrentUserId(out Guid userId))
                {
                    return WantsJson() ? Unauthorized() : Challenge();
                }

                await _notificationService.MarkAllAsReadAsync(userId);

                if (WantsJson())
                {
                    return Json(new { ok = true, unreadCount = 0 });
                }

                TempData["SuccessMessage"] = "Đã đánh dấu tất cả thông báo là đã đọc.";
                return RedirectToAction(nameof(Index), new { filter });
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

        // Nơi gọi muốn nhận JSON (fetch / AJAX) hay muốn mở trang.
        private bool WantsJson()
        {
            try
            {
                string accept = Request.Headers.Accept.ToString();
                string requestedWith = Request.Headers["X-Requested-With"].ToString();
                return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(requestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(WantsJson));
                throw;
            }
        }
    }
}