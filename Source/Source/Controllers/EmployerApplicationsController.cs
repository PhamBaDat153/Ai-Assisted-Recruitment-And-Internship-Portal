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
    IInterviewService interviews,
    IMatchingResultService matchingResults) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid? jobId, byte? statusId, string? sort)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        List<JobPosting> postings = await jobs.GetByCompanyAsync(employer.CompanyId);
        JobPosting? selected = jobId.HasValue
            ? postings.Find(posting => posting.Id == jobId)
            : postings.Find(posting => posting.Status == JobPostingStatuses.Published) ?? postings.FirstOrDefault();
        if (jobId.HasValue && selected is null) return NotFound();

        string sortKey = sort is EmployerApplicationsViewModel.SortNewest or EmployerApplicationsViewModel.SortOldest
            ? sort
            : EmployerApplicationsViewModel.SortScore;
        List<ApplicationStatus> statuses = await applications.GetStatusesAsync();
        if (selected is null)
        {
            return View(new EmployerApplicationsViewModel
            {
                Postings = postings,
                SelectedStatus = statusId,
                Sort = sortKey,
                Statuses = statuses
            });
        }

        // Toàn bộ hồ sơ của tin (để đếm theo trạng thái và xếp hạng), rồi mới lọc theo trạng thái đang chọn.
        List<Application> all = await applications.GetByJobPostingAsync(selected.Id, null);
        Dictionary<Guid, MatchingResult> scores = await matchingResults.GetLatestForCVsAsync(
            selected.Id, all.Select(application => application.CVId).Distinct().ToList());

        // Hạng theo điểm matching đã đánh giá (cao nhất = 1; điểm bằng nhau cùng hạng). Hồ sơ chưa có điểm không xếp hạng.
        List<decimal> rankedScores = all
            .Where(application => scores.ContainsKey(application.CVId))
            .Select(application => scores[application.CVId].Score)
            .OrderByDescending(score => score)
            .ToList();

        List<EmployerApplicantRow> rows = all
            .Where(application => statusId is null || application.CurrentStatusId == statusId)
            .Select(application =>
            {
                MatchingResult? match = scores.GetValueOrDefault(application.CVId);
                return new EmployerApplicantRow
                {
                    Application = application,
                    Match = match,
                    Rank = match is null ? null : rankedScores.IndexOf(match.Score) + 1,
                    NextStatuses = GetNextStatuses(application.CurrentStatusId, application.Interviews, statuses)
                };
            })
            .ToList();

        rows = sortKey switch
        {
            EmployerApplicationsViewModel.SortNewest => rows.OrderByDescending(row => row.Application.SubmittedAt).ToList(),
            EmployerApplicationsViewModel.SortOldest => rows.OrderBy(row => row.Application.SubmittedAt).ToList(),
            _ => rows
                .OrderBy(row => row.Match is null)
                .ThenByDescending(row => row.Match?.Score)
                .ThenBy(row => row.Application.SubmittedAt)
                .ToList()
        };

        return View(new EmployerApplicationsViewModel
        {
            Postings = postings,
            SelectedPosting = selected,
            SelectedStatus = statusId,
            Sort = sortKey,
            Statuses = statuses,
            Rows = rows,
            TotalCount = all.Count,
            StatusCounts = all.GroupBy(application => application.CurrentStatusId)
                .ToDictionary(group => group.Key, group => group.Count()),
            ScoredCount = rankedScores.Count,
            AverageScore = rankedScores.Count == 0 ? null : Math.Round(rankedScores.Average(), 1),
            TopScore = rankedScores.Count == 0 ? null : rankedScores[0]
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
        MatchingResult? latestMatch = await matchingResults.GetLatestAsync(application.CVId, application.JobPostingId);
        return View(new ApplicationDetailViewModel
        {
            Match = latestMatch is null ? null : await matchingResults.GetDetailAsync(latestMatch.Id),
            Application = application,
            History = await applications.GetHistoryAsync(id),
            Interviews = rounds,
            NextStatuses = GetNextStatuses(application.CurrentStatusId, rounds, await applications.GetStatusesAsync()),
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
    public async Task<IActionResult> UpdateStatus(Guid id, byte statusId, byte expectedStatus, string? note, string? returnUrl)
    {
        EmployerContext? employer = await GetEmployerAsync();
        if (employer is null) return Forbid();

        Application? application = await FindApplicationAsync(id, employer.CompanyId);
        if (application is null) return NotFound();

        // Cập nhật từ danh sách ứng viên thì quay lại đúng danh sách (giữ bộ lọc); còn lại về trang chi tiết.
        IActionResult Back() => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Details), new { id });

        if (!ModelState.IsValid || note?.Length > 1000 ||
            application.CurrentStatusId != expectedStatus || !CanChangeStatus(application.CurrentStatusId, statusId))
        {
            TempData["ErrorMessage"] = "Trạng thái không còn phù hợp hoặc ghi chú dài hơn 1.000 ký tự.";
            return Back();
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

        return Back();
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
            ApplicantName = application.StudentProfile.FullName,
            JobTitle = JobPostingLocalizationHelper.ResolveContent(application.JobPosting, LanguageCodes.Vietnamese).Title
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
            model.RoundNumber = interview.RoundNumber;
            model.CurrentSlotStart = interview.SelectedSlot is { } booked ? VietnamTime.FromUtc(booked.StartAt) : null;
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
            model.RoundNumber = interview.RoundNumber;
            model.CurrentSlotStart = interview.SelectedSlot is { } booked ? VietnamTime.FromUtc(booked.StartAt) : null;
        }

        model.ApplicationId = id;
        model.ApplicantName = application.StudentProfile.FullName;
        model.JobTitle = JobPostingLocalizationHelper.ResolveContent(application.JobPosting, LanguageCodes.Vietnamese).Title;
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
    public async Task<IActionResult> CancelInterview(Guid id, Guid interviewId, string? version, string? returnUrl)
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

        // Hủy từ trang Lịch phỏng vấn thì quay lại trang đó.
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Details), null, new { id }, "interviews");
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

    // Các trạng thái được chuyển tới từ trạng thái hiện tại.
    // Chưa cho "Đề nghị nhận việc" khi còn vòng phỏng vấn đang chờ ứng viên chọn giờ.
    private static List<ApplicationStatus> GetNextStatuses(byte current, IEnumerable<Interview> rounds, IEnumerable<ApplicationStatus> statuses)
    {
        bool waitingForSlot = rounds.Any(round => round.Status == InterviewStatuses.SlotsOffered);
        return statuses
            .Where(status => CanChangeStatus(current, status.Id))
            .Where(status => status.Id != ApplicationStatusIds.Offered || !waitingForSlot)
            .ToList();
    }

    private static bool CanModify(Interview interview) => interview.IsActive &&
        (interview.SelectedSlot is null || interview.SelectedSlot.StartAt > DateTime.UtcNow);

    private sealed record EmployerContext(EmployerProfile Profile, Guid CompanyId);
}
