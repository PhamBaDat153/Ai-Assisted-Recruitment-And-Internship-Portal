using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Services.Interfaces;

namespace Source.Controllers;

/// <summary>Trang tra cứu nhật ký AuditLogs dành riêng cho quản trị viên.</summary>
[Authorize(Policy = "AdminOnly")]
public class AdminAuditLogsController(
    IAuditLogService auditLogService,
    ILogger<AdminAuditLogsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(byte? category = null)
    {
        try
        {
            DateTime toUtc = DateTime.UtcNow;
            // Giới hạn khoảng tra cứu và số dòng để trang quản trị không tải lượng dữ liệu quá lớn.
            List<AuditLog> logs = await auditLogService.SearchAsync(
                toUtc.AddDays(-30), toUtc, category, take: 200);

            ViewData["SelectedCategory"] = category;
            return View(logs);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải nhật ký hệ thống cho Admin");
            return RedirectToAction("Error", "LandingPage");
        }
    }
}
