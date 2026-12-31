using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

/// <summary>Trang tra cứu nhật ký AuditLogs dành riêng cho quản trị viên.</summary>
[Authorize(Policy = "AdminOnly")]
public class AdminAuditLogsController(
    IAuditLogService auditLogService,
    ILogger<AdminAuditLogsController> logger) : Controller
{
    // Trang nhật ký hệ thống. Cách chạy:
    // 1. Không chọn ngày thì mặc định 30 ngày gần nhất.
    // 2. Kiểm tra khoảng ngày, từ khóa, loại; sai thì hiện trang rỗng kèm lỗi.
    // 3. Đổi ngày Việt Nam sang UTC rồi tìm và phân trang.
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, byte? category, bool? success, string? q, int page = 1)
    {
        try
        {
            DateOnly today = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));
            DateOnly last = to ?? today;
            DateOnly first = from ?? (last.DayNumber >= 29 ? last.AddDays(-29) : DateOnly.MinValue);
            string? keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

            if (first > last || last == DateOnly.MaxValue)
                ModelState.AddModelError(string.Empty, "Chọn khoảng ngày hợp lệ.");
            if (keyword?.Length > 100 || category is < AuditCategories.Data or > AuditCategories.PersonalDataAccess)
                ModelState.AddModelError(string.Empty, "Bộ lọc nhật ký không hợp lệ.");

            if (!ModelState.IsValid)
                return View(new AdminAuditLogViewModel(new PagedResult<AuditLog>([], 1, 1, 0), first, last, category, success, keyword));

            try
            {
                DateTime fromUtc = VietnamTime.ToUtc(first.ToDateTime(TimeOnly.MinValue));
                DateTime toUtc = VietnamTime.ToUtc(last.AddDays(1).ToDateTime(TimeOnly.MinValue));
                var logs = await auditLogService.SearchPageAsync(new AuditLogQuery(fromUtc, toUtc, category, success, keyword), page);
                return View(new AdminAuditLogViewModel(logs, first, last, category, success, keyword));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi tải nhật ký hệ thống cho Admin");
                return RedirectToAction("Error", "LandingPage");
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
