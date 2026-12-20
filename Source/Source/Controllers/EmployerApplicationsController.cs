using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

[Authorize(Policy = "ApprovedEmployer")]
public sealed class EmployerApplicationsController(
    IEmployerProfileService employerProfiles,
    ICompanyRecruiterService recruiters,
    IJobPostingService jobs,
    IApplicationService applications,
    IInterviewService interviews) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid? jobId, byte? statusId)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        List<JobPosting> postings = await jobs.GetByCompanyAsync(employer.CompanyId);
        JobPosting? selected = jobId.HasValue
            ? postings.Find(posting => posting.Id == jobId)
            : postings.Find(posting => posting.Status == JobPostingStatuses.Published) ?? postings.FirstOrDefault();
        if (jobId.HasValue && selected is null) return NotFound();

        return View(new EmployerApplicationsViewModel
        {
            Postings = postings,
            SelectedPosting = selected,
            SelectedStatus = statusId,
            Statuses = await applications.GetStatusesAsync(),
            Applications = selected is null ? [] : await applications.GetByJobPostingAsync(selected.Id, statusId)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        List<Interview> rounds = await interviews.GetByApplicationAsync(id);
        return View(new ApplicationDetailViewModel
        {
            Application = application,
            History = await applications.GetHistoryAsync(id),
            Interviews = rounds,
            NextStatuses = (await applications.GetStatusesAsync())
                .Where(status => CanChangeStatus(application.CurrentStatusId, status.Id))
                .Where(status => status.Id != ApplicationStatusIds.Offered ||
                    !rounds.Any(round => round.Status == InterviewStatuses.SlotsOffered))
                .ToList(),
            CanCreateInterview = application.CanProposeInterview && !rounds.Any(round => round.IsActive)
        });
    }

    [HttpGet]
    public async Task<IActionResult> CvDetails(Guid id)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        return View(application);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(Guid id, byte statusId, byte expectedStatus, string? note)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        if (!ModelState.IsValid || note?.Length > 1000 ||
            application.CurrentStatusId != expectedStatus || !CanChangeStatus(application.CurrentStatusId, statusId))
        {
            TempData["ErrorMessage"] = "Trạng thái không còn phù hợp hoặc ghi chú dài hơn 1.000 ký tự.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await applications.ChangeStatusAsync(id, statusId, employer.Profile.UserId, note);
            TempData["SuccessMessage"] = "Đã cập nhật trạng thái hồ sơ.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "Hồ sơ vừa được cập nhật. Hãy kiểm tra trạng thái hiện tại.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Interviews()
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        return View(await interviews.GetByCompanyAsync(employer.CompanyId));
    }

    [HttpGet]
    public async Task<IActionResult> Schedule(Guid id, Guid? interviewId)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        var model = new InterviewFormViewModel
        {
            ApplicationId = id,
            ApplicantName = application.StudentProfile.FullName
        };

        if (interviewId.HasValue)
        {
            Interview? interview = await interviews.GetDetailAsync(interviewId.Value);
            if (interview is null || interview.ApplicationId != id) return NotFound();

            if (!application.CanUseExistingInterview || !CanModify(interview))
            {
                TempData["ErrorMessage"] = "Buổi phỏng vấn hiện không thể đổi lịch.";
                return RedirectToAction(nameof(Details), new { id });
            }

            model.InterviewId = interview.Id;
            model.Version = Convert.ToBase64String(interview.RowVersion);
            model.Title = interview.Title;
            model.Mode = interview.Mode;
            model.MeetingUrl = interview.MeetingUrl;
            model.Location = interview.Location;
            model.DurationMinutes = interview.DurationMinutes;
            model.StartTimes = interview.InterviewSlots
                .Where(slot => slot.StartAt > DateTime.UtcNow)
                .OrderBy(slot => slot.StartAt)
                .Select(slot => (DateTime?)VietnamTime.FromUtc(slot.StartAt))
                .ToList();
        }
        else if (!application.CanProposeInterview || (await interviews.GetByApplicationAsync(id)).Any(round => round.IsActive))
        {
            TempData["ErrorMessage"] = "Hồ sơ hiện không thể tạo thêm vòng phỏng vấn.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(Guid id, InterviewFormViewModel model)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        if (model.InterviewId.HasValue)
        {
            Interview? interview = await interviews.GetDetailAsync(model.InterviewId.Value);
            if (interview is null || interview.ApplicationId != id) return NotFound();
        }

        model.ApplicationId = id;
        model.ApplicantName = application.StudentProfile.FullName;
        if (model.StartTimes.Count > 10)
        {
            ModelState.AddModelError(string.Empty, "Chỉ đề xuất tối đa 10 khung giờ cho một vòng.");
        }
        if (!ModelState.IsValid) return View(model);

        try
        {
            List<InterviewSlot> slots = model.StartTimes.OfType<DateTime>().Select(start =>
            {
                DateTime startUtc = VietnamTime.ToUtc(start);
                return new InterviewSlot { StartAt = startUtc, EndAt = startUtc.AddMinutes(model.DurationMinutes) };
            }).ToList();
            var data = new Interview
            {
                Title = model.Title,
                Mode = model.Mode,
                MeetingUrl = model.Mode == InterviewModes.Online ? model.MeetingUrl : null,
                Location = model.Mode == InterviewModes.Onsite ? model.Location : null,
                DurationMinutes = model.DurationMinutes
            };

            if (model.InterviewId is Guid interviewId)
            {
                await interviews.RescheduleAsync(interviewId, data, slots, model.Version);
                TempData["SuccessMessage"] = "Đã gửi khung giờ mới để ứng viên chọn lại.";
            }
            else
            {
                await interviews.CreateAsync(id, data, slots, employer.Profile.Id, employer.Profile.UserId);
                TempData["SuccessMessage"] = "Đã gửi các khung giờ phỏng vấn.";
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "Hồ sơ hoặc lịch phỏng vấn vừa thay đổi. Hãy kiểm tra lại.";
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            TempData["ErrorMessage"] = "Vòng phỏng vấn hoặc khung giờ vừa thay đổi. Hãy kiểm tra lại.";
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), null, new { id }, "interviews");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelInterview(Guid id, Guid interviewId, string? version)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        Interview? interview = await interviews.GetDetailAsync(interviewId);
        if (interview is null || interview.ApplicationId != id) return NotFound();

        try
        {
            await interviews.CancelAsync(interviewId, version);
            TempData["SuccessMessage"] = "Đã hủy lịch phỏng vấn.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "Lịch phỏng vấn vừa thay đổi. Hãy kiểm tra lại.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), null, new { id }, "interviews");
    }

    private async Task<Application?> FindApplicationAsync(Guid id, Guid companyId)
    {
        Application? application = await applications.GetDetailAsync(id);
        return application?.JobPosting.CompanyId == companyId ? application : null;
    }

    private async Task<EmployerContext?> GetEmployerAsync()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)) return null;

        EmployerProfile? profile = await employerProfiles.GetByUserIdAsync(userId);
        if (profile is null) return null;

        CompanyRecruiter? membership = await recruiters.GetCurrentMembershipAsync(profile.Id);
        return membership?.JoinStatus == RecruiterJoinStatuses.Active
            ? new EmployerContext(profile, membership.CompanyId)
            : null;
    }

    private static bool CanChangeStatus(byte current, byte next) => current switch
    {
        ApplicationStatusIds.Submitted => next is ApplicationStatusIds.Reviewing or ApplicationStatusIds.Rejected,
        ApplicationStatusIds.Reviewing or ApplicationStatusIds.Interviewing => next is ApplicationStatusIds.Offered or ApplicationStatusIds.Rejected,
        ApplicationStatusIds.Offered => next is ApplicationStatusIds.Hired or ApplicationStatusIds.Rejected,
        _ => false
    };

    private static bool CanModify(Interview interview) => interview.IsActive &&
        (interview.SelectedSlot is null || interview.SelectedSlot.StartAt > DateTime.UtcNow);

    private sealed record EmployerContext(EmployerProfile Profile, Guid CompanyId);
}
