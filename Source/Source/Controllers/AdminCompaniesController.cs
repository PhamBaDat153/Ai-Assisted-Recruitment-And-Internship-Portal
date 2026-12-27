using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Controllers;

/// <summary>
/// Trang quản trị: duyệt / từ chối / đình chỉ / khôi phục công ty do nhà tuyển dụng đăng ký.
/// Toàn bộ nghiệp vụ nằm trong ICompanyService; controller chỉ nhận dữ liệu và hiển thị.
/// </summary>
[Authorize(Policy = "AdminOnly")]
public class AdminCompaniesController(
    ICompanyService companyService,
    ICompanyRecruiterService companyRecruiters,
    UserManager<User> userManager,
    ILogger<AdminCompaniesController> logger) : Controller
{
    // Giá trị "status" trên URL để xem tất cả trạng thái.
    private const string AllStatuses = "all";
    private const int MaxRows = 200;

    // GET: /AdminCompanies?status=0&q=...
    // Mặc định (không truyền status) hiển thị hàng đợi chờ xác minh.
    [HttpGet]
    public async Task<IActionResult> Index(string? status = null, string? q = null)
    {
        try
        {
            byte? selectedStatus = ParseStatus(status);
            AdminCompanyListViewModel model = new AdminCompanyListViewModel();
            model.SelectedStatus = selectedStatus;
            model.Keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            model.MaxRows = MaxRows;
            model.Companies = await companyService.SearchForAdminAsync(selectedStatus, model.Keyword, MaxRows);
            model.StatusCounts = await companyService.CountByVerificationStatusAsync();
            return View(model);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải danh sách công ty cho Admin");
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // GET: /AdminCompanies/Details/{id}
    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        try
        {
            Company? company = await companyService.GetDetailAsync(id);
            if (company == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy công ty.";
                return RedirectToAction(nameof(Index));
            }

            List<CompanyVerification> history = await companyService.GetVerificationHistoryAsync(id);

            AdminCompanyDetailViewModel model = new AdminCompanyDetailViewModel();
            model.Company = company;
            model.History = history;
            model.Documents = history.Where(item => !string.IsNullOrWhiteSpace(item.DocumentUrl)).ToList();
            model.Recruiters = await companyRecruiters.GetMembersAsync(id);
            model.Recruiters.AddRange(await companyRecruiters.GetPendingRequestsAsync(id));
            return View(model);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải chi tiết công ty {CompanyId} cho Admin", id);
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // POST: /AdminCompanies/Approve
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(Guid id)
    {
        return RunDecisionAsync(id, "Đã duyệt công ty.", adminId => companyService.ApproveAsync(id, adminId));
    }

    // POST: /AdminCompanies/Reject (bắt buộc lý do)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(Guid id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập lý do từ chối.";
            return Task.FromResult<IActionResult>(RedirectToAction(nameof(Details), new { id }));
        }
        return RunDecisionAsync(id, "Đã từ chối công ty.", adminId => companyService.RejectAsync(id, adminId, reason));
    }

    // POST: /AdminCompanies/Suspend (bắt buộc lý do; mọi tin đang đăng của công ty bị đóng)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Suspend(Guid id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập lý do đình chỉ.";
            return Task.FromResult<IActionResult>(RedirectToAction(nameof(Details), new { id }));
        }
        return RunDecisionAsync(id, "Đã đình chỉ công ty và đóng các tin đang đăng.", adminId => companyService.SuspendAsync(id, adminId, reason));
    }

    // POST: /AdminCompanies/Reinstate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reinstate(Guid id)
    {
        return RunDecisionAsync(id, "Đã khôi phục công ty.", adminId => companyService.ReinstateAsync(id, adminId));
    }

    // ===== Hàm phụ =====

    // Chạy một quyết định của quản trị viên, gắn thông báo vào TempData rồi quay lại trang chi tiết.
    private async Task<IActionResult> RunDecisionAsync(Guid companyId, string successMessage, Func<Guid, Task> decision)
    {
        string? rawUserId = userManager.GetUserId(User);
        if (!Guid.TryParse(rawUserId, out Guid adminUserId))
        {
            return Challenge();
        }

        try
        {
            await decision(adminUserId);
            TempData["SuccessMessage"] = successMessage;
        }
        catch (KeyNotFoundException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            // Lỗi nghiệp vụ (sai trạng thái, thiếu lý do): báo cho quản trị viên.
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi xử lý quyết định xác minh công ty {CompanyId}", companyId);
            TempData["ErrorMessage"] = "Đã xảy ra lỗi, vui lòng thử lại.";
        }

        return RedirectToAction(nameof(Details), new { id = companyId });
    }

    // Đọc trạng thái lọc từ URL: trống -> chờ duyệt; "all" -> tất cả; số hợp lệ -> trạng thái đó.
    private static byte? ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return CompanyVerificationStatuses.Pending;
        }
        if (string.Equals(status, AllStatuses, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        if (byte.TryParse(status, out byte value) && value <= CompanyVerificationStatuses.Suspended)
        {
            return value;
        }
        return CompanyVerificationStatuses.Pending;
    }
}
