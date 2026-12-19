using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

/// <summary>
/// Trang quản trị: kiểm duyệt tin tuyển dụng (xem chi tiết đầy đủ rồi duyệt / từ chối).
/// Toàn bộ nghiệp vụ nằm trong IJobPostingService; controller chỉ nhận dữ liệu và hiển thị.
/// </summary>
[Authorize(Policy = "AdminOnly")]
public class AdminJobsController(
    IJobPostingService jobPostingService,
    IRecruitmentTagService recruitmentTagService,
    UserManager<User> userManager,
    ILogger<AdminJobsController> logger) : Controller
{
    // Giá trị "status" trên URL để xem tất cả trạng thái.
    private const string AllStatuses = "all";
    private const int MaxRows = 200;

    // GET: /AdminJobs?status=1&q=...
    // Mặc định (không truyền status) hiển thị hàng đợi chờ duyệt.
    [HttpGet]
    public async Task<IActionResult> Index(string? status = null, string? q = null)
    {
        try
        {
            byte? selectedStatus = ParseStatus(status);
            AdminJobListViewModel model = new AdminJobListViewModel();
            model.SelectedStatus = selectedStatus;
            model.Keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            model.MaxRows = MaxRows;
            model.Postings = await jobPostingService.SearchForAdminAsync(selectedStatus, model.Keyword, MaxRows);
            model.StatusCounts = await jobPostingService.CountByStatusAsync();
            return View(model);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải danh sách tin tuyển dụng cho Admin");
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // GET: /AdminJobs/Details/{id}?lang=vi|en
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, string? lang = null)
    {
        try
        {
            JobPosting? posting = await jobPostingService.GetDetailAsync(id);
            if (posting == null || posting.Status == JobPostingStatuses.Draft)
            {
                // Tin nháp chưa gửi duyệt là dữ liệu riêng của nhà tuyển dụng.
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng.";
                return RedirectToAction(nameof(Index));
            }

            List<JobPosting> pendingQueue = await jobPostingService.GetPendingReviewAsync();

            AdminJobDetailViewModel model = new AdminJobDetailViewModel();
            model.Posting = posting;
            model.Content = JobPostingLocalizationHelper.ResolveContent(posting, lang);
            model.Tags = await recruitmentTagService.GetByJobPostingAsync(posting.Id);
            model.ReviewHistory = await jobPostingService.GetReviewHistoryAsync(posting.Id);
            model.PendingCount = pendingQueue.Count;
            model.NextPendingId = FindNextPendingId(pendingQueue, posting.Id);
            return View(model);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải chi tiết tin tuyển dụng {JobPostingId} cho Admin", id);
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // POST: /AdminJobs/Approve
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(Guid id)
    {
        return RunDecisionAsync(id, "Đã duyệt tin, tin đã được đăng công khai.", adminId => jobPostingService.ApproveAsync(id, adminId));
    }

    // POST: /AdminJobs/Reject (bắt buộc lý do)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(Guid id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập lý do từ chối.";
            return Task.FromResult<IActionResult>(RedirectToAction(nameof(Details), new { id }));
        }
        return RunDecisionAsync(id, "Đã từ chối tin, nhà tuyển dụng có thể chỉnh sửa và gửi lại.", adminId => jobPostingService.RejectAsync(id, adminId, reason));
    }

    // ===== Hàm phụ =====

    // Chạy một quyết định của quản trị viên, gắn thông báo vào TempData rồi quay lại trang chi tiết.
    private async Task<IActionResult> RunDecisionAsync(Guid jobPostingId, string successMessage, Func<Guid, Task> decision)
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
            logger.LogError(ex, "Lỗi khi xử lý quyết định kiểm duyệt tin {JobPostingId}", jobPostingId);
            TempData["ErrorMessage"] = "Đã xảy ra lỗi, vui lòng thử lại.";
        }

        return RedirectToAction(nameof(Details), new { id = jobPostingId });
    }

    // Tin chờ duyệt kế tiếp sau tin hiện tại (hàng đợi xếp tin gửi sớm nhất trước).
    // Nếu tin hiện tại không nằm trong hàng đợi (đã xử lý xong) thì lấy tin đầu hàng đợi.
    private static Guid? FindNextPendingId(List<JobPosting> pendingQueue, Guid currentId)
    {
        int index = pendingQueue.FindIndex(item => item.Id == currentId);
        if (index < 0)
        {
            return pendingQueue.Count > 0 ? pendingQueue[0].Id : null;
        }
        if (index + 1 < pendingQueue.Count)
        {
            return pendingQueue[index + 1].Id;
        }
        // Đang ở cuối hàng đợi: quay về tin đầu nếu còn tin khác.
        return pendingQueue.Count > 1 ? pendingQueue[0].Id : null;
    }

    // Đọc trạng thái lọc từ URL: trống -> chờ duyệt; "all" -> tất cả; số hợp lệ (không phải nháp) -> trạng thái đó.
    private static byte? ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return JobPostingStatuses.PendingReview;
        }
        if (string.Equals(status, AllStatuses, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        if (byte.TryParse(status, out byte value)
            && value > JobPostingStatuses.Draft
            && value <= JobPostingStatuses.Expired)
        {
            return value;
        }
        return JobPostingStatuses.PendingReview;
    }
}
