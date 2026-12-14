using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Services.Interfaces;

namespace Source.Controllers;

// Bảng điều khiển Admin. Layout: Views/Shared/_AdminLayout.cshtml
// Gắn ở cấp class -> áp dụng cho mọi action. Chưa đăng nhập -> /Account/Login; sai vai trò -> /Account/AccessDenied.
[Authorize(Policy = "AdminOnly")]
public class AdminDashboardController(
    IAuditLogService auditLogService,
    ILogger<AdminDashboardController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        try
        {
            DateTime toUtc = DateTime.UtcNow;
            List<Source.Models.Entities.AuditLog> recentLogs = await auditLogService.SearchAsync(
                toUtc.AddDays(-30), toUtc, category: null, take: 6);
            return View(recentLogs);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở bảng điều khiển Admin");
            return RedirectToAction("Error", "LandingPage");
        }
    }
}
