using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.ViewModels;
using Source.Services;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

// Bảng điều khiển Admin. Layout: Views/Shared/_AdminLayout.cshtml
// Gắn ở cấp class -> áp dụng cho mọi action. Chưa đăng nhập -> /Account/Login; sai vai trò -> /Account/AccessDenied.
[Authorize(Policy = "AdminOnly")]
public class AdminDashboardController(
    IAdminDashboardService dashboardService,
    IExportLogService exportLogs,
    ILogger<AdminDashboardController> logger) : Controller
{
    // GET: /AdminDashboard?period=4w|3m|6m&actionsPage=2
    // Cách chạy: service tính toàn bộ số liệu theo kỳ đang chọn, view chỉ hiển thị.
    [HttpGet]
    public async Task<IActionResult> Index(string? period = null, int actionsPage = 1)
    {
        try
        {
            return View(await dashboardService.GetAsync(period, actionsPage));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở bảng điều khiển Admin");
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // GET: /AdminDashboard/ExportPdf?period=4w|3m|6m
    // Cách chạy: lấy đúng số liệu của Dashboard -> tạo tệp PDF -> ghi nhật ký xuất -> trả tệp cho trình duyệt tải về.
    [HttpGet]
    public async Task<IActionResult> ExportPdf(string? period = null)
    {
        try
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)) return Challenge();

            try
            {
                AdminDashboardViewModel model = await dashboardService.GetAsync(period, 1);
                byte[] content = DashboardPdfReport.CreateForAdmin(model);
                // Ghi nhật ký trước khi trả tệp: không ghi được thì không xuất.
                await exportLogs.LogAsync(userId, null, null, ExportTypes.Statistics, ExportFormats.Pdf,
                    model.ApplicationCount, JsonSerializer.Serialize(new { period = model.Period.Key }));
                return File(content, DashboardPdfReport.ContentType, ExportFileName.Create("Báo cáo hệ thống", "pdf"));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi xuất báo cáo PDF của Admin");
                return RedirectToAction("Error", "LandingPage");
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
