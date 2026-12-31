using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

[Authorize(Roles = AppRoles.Student)]
public sealed class StudentApplicationsController(
    IStudentProfileService studentProfiles,
    IApplicationService applications,
    IInterviewService interviews) : Controller
{
    // Danh sách đơn sinh viên đã nộp, kèm bước hiện tại của từng đơn.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            StudentProfile? profile = await GetProfileAsync();
            if (profile is null) return Forbid();

            return View(await applications.GetByStudentAsync(profile.Id));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Chi tiết một đơn: các bước quy trình, vòng phỏng vấn, lịch sử. Đơn của người khác trả 404.
    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        try
        {
            StudentProfile? profile = await GetProfileAsync();
            if (profile is null) return Forbid();

            Application? application = await applications.GetDetailAsync(id);
            if (application is null || application.StudentProfileId != profile.Id) return NotFound();

            List<Interview> rounds = await interviews.GetByApplicationAsync(id);
            return View(new ApplicationDetailViewModel
            {
                Application = application,
                History = await applications.GetHistoryAsync(id),
                Interviews = rounds,
                Stage = RecruitmentFlow.GetStage(application.CurrentStatusId, rounds, DateTime.UtcNow)
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Nộp hồ sơ. Cách chạy: kiểm tra đã chọn CV -> service kiểm tra tin còn mở, tag, điểm AI, chưa nộp trùng -> lưu.
    // Không đạt thì quay lại trang tin kèm lý do.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(Guid id, ApplyInput input, string? lang)
    {
        try
        {
            StudentProfile? profile = await GetProfileAsync();
            if (profile is null) return Forbid();

            if (!ModelState.IsValid || input.CvId == Guid.Empty)
            {
                TempData["ApplicationError"] = "Hãy chọn CV và nhập thư giới thiệu tối đa 4.000 ký tự.";
            }
            else
            {
                try
                {
                    Application application = await applications.ApplyAsync(profile.Id, profile.UserId, id, input.CvId, input.CoverLetter);
                    TempData["SuccessMessage"] = "Đã nộp hồ sơ ứng tuyển.";
                    return RedirectToAction(nameof(Details), new { id = application.Id });
                }
                catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
                {
                    TempData["ApplicationError"] = ex.Message;
                }
            }

            return RedirectToAction("Details", "Jobs", new { id, lang }, "apply");
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Chọn khung giờ phỏng vấn. Vòng phải thuộc đơn của sinh viên; version giúp phát hiện lịch vừa bị đổi.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectSlot(Guid id, Guid interviewId, Guid slotId, string? version)
    {
        try
        {
            StudentProfile? profile = await GetProfileAsync();
            if (profile is null) return Forbid();

            Interview? interview = await interviews.GetDetailAsync(interviewId);
            if (interview is null || interview.ApplicationId != id || interview.Application.StudentProfileId != profile.Id)
            {
                return NotFound();
            }

            try
            {
                await interviews.SelectSlotAsync(interviewId, slotId, profile.Id, version);
                TempData["SuccessMessage"] = "Đã xác nhận giờ phỏng vấn.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] = "Lịch phỏng vấn vừa thay đổi. Hãy xem lại khung giờ hiện tại.";
            }
            catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), null, new { id }, "interviews");
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Nhận lời mời nhận việc: hoàn thành bước 4, hồ sơ sang "Đã tuyển".
    // Cách chạy: DecideAsync kiểm tra sinh viên, service kiểm tra đang có lời mời rồi chuyển hồ sơ sang Đã tuyển.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptOffer(Guid id)
    {
        try
        {
            return await DecideAsync(id, null, async profile =>
            {
                await applications.AcceptOfferAsync(id, profile.Id, profile.UserId);
                return "Bạn đã nhận lời mời nhận việc. Chúc mừng bạn!";
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Rút hồ sơ ở bước đang mở; ở bước 4 là từ chối lời mời.
    // Cách chạy: DecideAsync kiểm tra sinh viên, service hủy lịch đang chờ rồi chuyển hồ sơ sang Đã rút.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(Guid id, byte step, string? reason)
    {
        try
        {
            return await DecideAsync(id, reason, async profile =>
            {
                await applications.WithdrawAsync(id, step, profile.Id, profile.UserId, reason);
                return step == ApplicationStatusIds.Offered ? "Bạn đã từ chối lời mời nhận việc." : "Bạn đã rút hồ sơ.";
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Phần chung của nhận lời / rút hồ sơ: lấy hồ sơ sinh viên -> chạy thao tác -> đổi lỗi nghiệp vụ thành thông báo.
    private async Task<IActionResult> DecideAsync(Guid id, string? text, Func<StudentProfile, Task<string>> action)
    {
        try
        {
            StudentProfile? profile = await GetProfileAsync();
            if (profile is null) return Forbid();

            if (!ModelState.IsValid || text?.Length > 1000)
            {
                TempData["ErrorMessage"] = "Nội dung gửi lên chưa hợp lệ hoặc dài hơn 1.000 ký tự.";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                TempData["SuccessMessage"] = await action(profile);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] = "Hồ sơ vừa được cập nhật ở nơi khác. Hãy xem lại bước hiện tại.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(DecideAsync));
            throw;
        }
    }

    // Lấy hồ sơ sinh viên theo tài khoản đang đăng nhập.
    private async Task<StudentProfile?> GetProfileAsync()
    {
        try
        {
            return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)
                ? await studentProfiles.GetByUserIdAsync(userId)
                : null;
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(GetProfileAsync));
            throw;
        }
    }
}
