using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    private const int PageSize = 25;

    // GET: /AdminJobs?status=1&q=...
    // Mặc định (không truyền status) hiển thị hàng đợi chờ duyệt.
    // Cách chạy: đọc bộ lọc từ URL -> lấy một trang tin và số lượng từng trạng thái -> hiện bảng.
    [HttpGet]
    public async Task<IActionResult> Index(AdminJobListFilters filters)
    {
        try
        {
            if (!ModelState.IsValid || filters.Q?.Length > 150) return BadRequest();

            try
            {
                byte? selectedStatus = ParseStatus(filters.Status);
                string? keyword = string.IsNullOrWhiteSpace(filters.Q) ? null : filters.Q.Trim();
                var model = new AdminJobListViewModel
                {
                    SelectedStatus = selectedStatus,
                    Keyword = keyword,
                    Results = await jobPostingService.SearchForAdminAsync(selectedStatus, keyword, filters.Page, PageSize),
                    StatusCounts = await jobPostingService.CountByStatusAsync()
                };
                return View(model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi tải danh sách tin tuyển dụng cho Admin");
                return RedirectToAction("Error", "LandingPage");
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // GET: /AdminJobs/Details/{id}?lang=vi|en
    // Cách chạy: lấy tin, tag, lịch sử duyệt và tin chờ duyệt kế tiếp để Admin duyệt liên tục.
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, string? lang, AdminJobListFilters filters)
    {
        try
        {
            JobPosting? posting = await jobPostingService.GetDetailAsync(id);
            if (posting == null || posting.Status == JobPostingStatuses.Draft)
            {
                // Tin nháp chưa gửi duyệt là dữ liệu riêng của nhà tuyển dụng.
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng.";
                return RedirectToAction(nameof(Index), new { status = filters.Status, q = filters.Q, page = filters.Page });
            }

            List<Guid> pendingQueue = await jobPostingService.GetPendingReviewIdsAsync();

            var model = new AdminJobDetailViewModel { ListFilters = filters };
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
    // Cách chạy: giao cho RunDecisionAsync gọi service duyệt tin.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id, string? lang, AdminJobListFilters filters)
    {
        try
        {
            return await RunDecisionAsync(id, lang, filters, "Đã duyệt tin, tin đã được đăng công khai.", adminId => jobPostingService.ApproveAsync(id, adminId));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // POST: /AdminJobs/Reject (bắt buộc lý do)
    // Cách chạy: thiếu lý do thì quay lại trang chi tiết; đủ thì RunDecisionAsync gọi service từ chối tin.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, string? reason, string? lang, AdminJobListFilters filters)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập lý do từ chối.";
                return RedirectToDetails(id, lang, filters);
            }
            return await RunDecisionAsync(id, lang, filters, "Đã từ chối tin, nhà tuyển dụng có thể chỉnh sửa và gửi lại.", adminId => jobPostingService.RejectAsync(id, adminId, reason));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // ===== Hàm phụ =====

    // Chạy một quyết định của quản trị viên, gắn thông báo vào TempData rồi quay lại trang chi tiết.
    private async Task<IActionResult> RunDecisionAsync(Guid jobPostingId, string? lang, AdminJobListFilters filters, string successMessage, Func<Guid, Task> decision)
    {
        try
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
                return RedirectToAction(nameof(Index), new { status = filters.Status, q = filters.Q, page = filters.Page });
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] = "Tin vừa được cập nhật. Hãy kiểm tra lại trạng thái trước khi tiếp tục.";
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

            return RedirectToDetails(jobPostingId, lang, filters);
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(RunDecisionAsync));
            throw;
        }
    }

    // Quay lại trang chi tiết tin, giữ ngôn ngữ và bộ lọc của danh sách.
    private RedirectToActionResult RedirectToDetails(Guid id, string? lang, AdminJobListFilters filters)
    {
        try
        {
            return RedirectToAction(nameof(Details), new { id, lang, status = filters.Status, q = filters.Q, page = filters.Page });
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(RedirectToDetails));
            throw;
        }
    }

    // Tin chờ duyệt kế tiếp sau tin hiện tại (hàng đợi xếp tin gửi sớm nhất trước).
    // Nếu tin hiện tại không nằm trong hàng đợi (đã xử lý xong) thì lấy tin đầu hàng đợi.
    private static Guid? FindNextPendingId(List<Guid> pendingQueue, Guid currentId)
    {
        try
        {
            int index = pendingQueue.IndexOf(currentId);
            if (index < 0)
            {
                return pendingQueue.Count > 0 ? pendingQueue[0] : null;
            }
            if (index + 1 < pendingQueue.Count)
            {
                return pendingQueue[index + 1];
            }
            // Đang ở cuối hàng đợi: quay về tin đầu nếu còn tin khác.
            return pendingQueue.Count > 1 ? pendingQueue[0] : null;
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(FindNextPendingId));
            throw;
        }
    }

    // Đọc trạng thái lọc từ URL: trống -> chờ duyệt; "all" -> tất cả; số hợp lệ (không phải nháp) -> trạng thái đó.
    private static byte? ParseStatus(string? status)
    {
        try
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
        catch (Exception ex)
        {
            ex.AddStep(nameof(ParseStatus));
            throw;
        }
    }
}
