using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Controllers;

[Authorize(Roles = AppRoles.Student)]
public sealed class StudentApplicationsController(
    IStudentProfileService studentProfiles,
    IApplicationService applications,
    IInterviewService interviews) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        StudentProfile? profile = await GetProfileAsync();
        if (profile is null) return Forbid();

        return View(await applications.GetByStudentAsync(profile.Id));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        StudentProfile? profile = await GetProfileAsync();
        if (profile is null) return Forbid();

        Application? application = await applications.GetDetailAsync(id);
        if (application is null || application.StudentProfileId != profile.Id) return NotFound();

        return View(new ApplicationDetailViewModel
        {
            Application = application,
            History = await applications.GetHistoryAsync(id),
            Interviews = await interviews.GetByApplicationAsync(id)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(Guid id, ApplyInput input, string? lang)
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectSlot(Guid id, Guid interviewId, Guid slotId, string? version)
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

    private Task<StudentProfile?> GetProfileAsync() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)
            ? studentProfiles.GetByUserIdAsync(userId)
            : Task.FromResult<StudentProfile?>(null);
}
