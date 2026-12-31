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

// Bảng điều khiển Nhà tuyển dụng. Layout: Views/Shared/_EmployerLayout.cshtml
// Dùng "EmployerOnly" (không phải "ApprovedEmployer"): NTD mới chưa có công ty vẫn cần vào đây
// để thấy trạng thái và đường dẫn hoàn tất hồ sơ công ty.
[Authorize(Policy = "EmployerOnly")]
public class EmployerDashboardController(
    IEmployerDashboardService dashboard,
    IExportLogService exportLogs,
    ILogger<EmployerDashboardController> logger) : Controller
{
    // GET: /EmployerDashboard?period=4w|3m|6m
    // Cách chạy: service tính số liệu theo kỳ; công ty chưa được duyệt thì trang hiện hướng dẫn bước tiếp theo.
    [HttpGet]
    public async Task<IActionResult> Index(string? period = null)
    {
        try
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)) return Challenge();

            try
            {
                return View(await dashboard.GetAsync(userId, period));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi mở bảng điều khiển nhà tuyển dụng");
                return RedirectToAction("Error", "LandingPage");
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // GET: /EmployerDashboard/ExportPdf?period=4w|3m|6m
    // Báo cáo thống kê, không có tên ứng viên.
    // Cách chạy: ExportAsync kiểm tra quyền và lấy số liệu, phần truyền vào tạo tệp PDF và ghi nhật ký.
    [HttpGet]
    public async Task<IActionResult> ExportPdf(string? period = null)
    {
        try
        {
            return await ExportAsync(period, async (userId, companyId, model) =>
            {
                byte[] content = DashboardPdfReport.CreateForEmployer(model);
                await LogExportAsync(userId, companyId, ExportTypes.Statistics, ExportFormats.Pdf, model.ReceivedCount, model.Period);
                return new ExportFile(content, DashboardPdfReport.ContentType,
                    ExportFileName.Create($"Báo cáo tuyển dụng {model.CompanyName}", "pdf"));
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // GET: /EmployerDashboard/ExportExcel?period=4w|3m|6m
    // Thống kê và danh sách ứng viên nộp đơn trong kỳ, của mọi tin.
    // Cách chạy: ExportAsync kiểm tra quyền và lấy số liệu, phần truyền vào lấy ứng viên, tạo tệp Excel và ghi nhật ký.
    [HttpGet]
    public async Task<IActionResult> ExportExcel(string? period = null)
    {
        try
        {
            return await ExportAsync(period, async (userId, companyId, model) =>
            {
                List<ExportApplicant> applicants = await dashboard.GetApplicantsAsync(companyId, model.Period);
                byte[] content = EmployerExcelReport.CreateForCompany(model, applicants);
                await LogExportAsync(userId, companyId, ExportTypes.ApplicantList, ExportFormats.Excel, applicants.Count, model.Period);
                return new ExportFile(content, EmployerExcelReport.ContentType,
                    ExportFileName.Create($"Tuyển dụng {model.CompanyName}", "xlsx"));
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Chỉ xuất khi công ty đã được duyệt và có tin; ngược lại quay về dashboard, nơi có hướng dẫn bước tiếp theo.
    private async Task<IActionResult> ExportAsync(
        string? period, Func<Guid, Guid, EmployerDashboardViewModel, Task<ExportFile>> create)
    {
        try
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)) return Challenge();

            try
            {
                EmployerDashboardViewModel model = await dashboard.GetAsync(userId, period);
                if (model.Setup != EmployerDashboardSetup.Ready || !model.HasPostings || model.CompanyId is not Guid companyId)
                {
                    return RedirectToAction(nameof(Index));
                }

                ExportFile file = await create(userId, companyId, model);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi xuất báo cáo tuyển dụng");
                return RedirectToAction("Error", "LandingPage");
            }
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ExportAsync));
            throw;
        }
    }

    // Ghi nhật ký trước khi trả tệp: không ghi được thì không xuất.
    private async Task LogExportAsync(Guid userId, Guid companyId, byte type, byte format, int rows, DashboardPeriod period)
    {
        try
        {
            await exportLogs.LogAsync(userId, companyId, null, type, format, rows, JsonSerializer.Serialize(new { period = period.Key }));
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(LogExportAsync));
            throw;
        }
    }
}
