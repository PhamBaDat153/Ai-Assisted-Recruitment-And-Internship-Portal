using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services;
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
    IMatchingResultService matchingResults,
    IExportLogService exportLogs) : Controller
{
    // Danh sách ứng viên của một tin, lọc theo bước quy trình / đã dừng / đến lượt nhà tuyển dụng.
    // Tin không thuộc công ty đang đăng nhập thì trả 404.
    [HttpGet]
    public async Task<IActionResult> Index(Guid? jobId, byte? statusId, bool stopped, bool mine, string? sort)
    {
        try
        {
            EmployerContext? employer = await GetEmployerAsync();
            if (employer is null) return Forbid();

            EmployerApplicationsViewModel? list = await BuildListAsync(employer.CompanyId, jobId, statusId, stopped, mine, sort);
            return list is null ? NotFound() : View(list);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Xuất đúng danh sách đang xem (tin, trạng thái, thứ tự) kèm thống kê của tin.
    // Cách chạy: dùng lại đúng dữ liệu của danh sách -> tạo tệp Excel -> ghi nhật ký xuất -> trả tệp.
    [HttpGet]
    public async Task<IActionResult> ExportExcel(Guid jobId, byte? statusId, bool stopped, bool mine, string? sort)
    {
        try
        {
            EmployerContext? employer = await GetEmployerAsync();
            if (employer is null) return Forbid();

            EmployerApplicationsViewModel? list = await BuildListAsync(employer.CompanyId, jobId, statusId, stopped, mine, sort);
            if (list?.SelectedPosting is not JobPosting posting) return NotFound();

            string jobTitle = JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese).Title;
            List<ExportApplicant> applicants = list.Rows.Select(row =>
            {
                StudentProfile student = row.Application.StudentProfile;
                return new ExportApplicant(
                    student.FullName, jobTitle, student.ShowEmailToEmployers, student.User?.Email,
                    student.ShowPhoneToEmployers, student.PhoneNumber, row.Application.CV.Title,
                    row.Score, row.IsAiScore, row.Application.CurrentStatus.NameVi, row.Application.SubmittedAt, row.Rank);
            }).ToList();
            string filterName = string.Join(", ", new[]
            {
                list.SelectedStatus is byte step ? RecruitmentFlow.StepName(step) : null,
                list.OnlyStopped ? "Đã dừng" : null,
                list.OnlyMine ? "Đến lượt nhà tuyển dụng" : null
            }.OfType<string>());
            string? statusName = filterName.Length == 0 ? null : filterName;

            byte[] content = EmployerExcelReport.CreateForPosting(jobTitle, statusName, applicants, list);
            // Ghi nhật ký trước khi trả tệp: không ghi được thì không xuất.
            await exportLogs.LogAsync(employer.Profile.UserId, employer.CompanyId, posting.Id, ExportTypes.ApplicantList,
                ExportFormats.Excel, applicants.Count, JsonSerializer.Serialize(new { status = statusId, stopped, mine, sort = list.Sort }));
            return File(content, EmployerExcelReport.ContentType, ExportFileName.Create($"Ứng viên {jobTitle}", "xlsx"));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Danh sách ứng viên của một tin theo bộ lọc. Trả về null khi tin không thuộc công ty.
    // Cách chạy: chọn tin -> lấy mọi hồ sơ và điểm phù hợp -> xếp hạng theo điểm -> xác định việc đang chờ -> lọc và sắp xếp.
    private async Task<EmployerApplicationsViewModel?> BuildListAsync(
        Guid companyId, Guid? jobId, byte? statusId, bool stopped, bool mine, string? sort)
    {
        try
        {
            // Bộ lọc bước chỉ nhận 5 bước của quy trình; hồ sơ từ chối / tự rút lọc bằng "đã dừng".
            if (statusId is ApplicationStatusIds.Rejected or ApplicationStatusIds.Withdrawn) stopped = true;
            if (stopped || statusId is < RecruitmentFlow.FirstStep or > RecruitmentFlow.LastStep) statusId = null;

            List<JobPosting> postings = await jobs.GetByCompanyAsync(companyId);
            JobPosting? selected = jobId.HasValue
                ? postings.Find(posting => posting.Id == jobId)
                : postings.Find(posting => posting.Status == JobPostingStatuses.Published) ?? postings.FirstOrDefault();
            if (jobId.HasValue && selected is null) return null;

            string sortKey = sort is EmployerApplicationsViewModel.SortNewest or EmployerApplicationsViewModel.SortOldest
                ? sort
                : EmployerApplicationsViewModel.SortScore;
            List<ApplicationStatus> statuses = await applications.GetStatusesAsync();
            if (selected is null)
            {
                return new EmployerApplicationsViewModel
                {
                    Postings = postings,
                    SelectedStatus = statusId,
                    OnlyStopped = stopped,
                    OnlyMine = mine,
                    Sort = sortKey,
                    Statuses = statuses
                };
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

            DateTime now = DateTime.UtcNow;
            Dictionary<Guid, RecruitmentStage> stages = all.ToDictionary(
                application => application.Id,
                application => RecruitmentFlow.GetStage(application.CurrentStatusId, application.Interviews, now));

            List<EmployerApplicantRow> rows = all
                .Where(application => statusId is null || application.CurrentStatusId == statusId)
                .Where(application => !stopped || RecruitmentFlow.IsStopped(application.CurrentStatusId))
                .Where(application => !mine || RecruitmentFlow.IsEmployerTurn(stages[application.Id]))
                .Select(application =>
                {
                    MatchingResult? match = scores.GetValueOrDefault(application.CVId);
                    return new EmployerApplicantRow
                    {
                        Application = application,
                        Match = match,
                        Rank = match is null ? null : rankedScores.IndexOf(match.Score) + 1,
                        Stage = stages[application.Id]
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

            return new EmployerApplicationsViewModel
            {
                Postings = postings,
                SelectedPosting = selected,
                SelectedStatus = statusId,
                OnlyStopped = stopped,
                OnlyMine = mine,
                Sort = sortKey,
                Statuses = statuses,
                Rows = rows,
                TotalCount = all.Count,
                StatusCounts = all.GroupBy(application => application.CurrentStatusId)
                    .ToDictionary(group => group.Key, group => group.Count()),
                MineCounts = all.Where(application => RecruitmentFlow.IsEmployerTurn(stages[application.Id]))
                    .GroupBy(application => application.CurrentStatusId)
                    .ToDictionary(group => group.Key, group => group.Count()),
                ScoredCount = rankedScores.Count,
                AverageScore = rankedScores.Count == 0 ? null : Math.Round(rankedScores.Average(), 1),
                TopScore = rankedScores.Count == 0 ? null : rankedScores[0]
            };
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(BuildListAsync));
            throw;
        }
    }

    // Trang chi tiết ứng viên: lấy hồ sơ, các vòng phỏng vấn, lịch sử, điểm phù hợp và việc đang chờ của bước hiện tại.
    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        try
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
                Stage = RecruitmentFlow.GetStage(application.CurrentStatusId, rounds, DateTime.UtcNow)
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang xem CV đã nộp; chỉ mở được hồ sơ thuộc công ty của nhà tuyển dụng.
    [HttpGet]
    public async Task<IActionResult> CvDetails(Guid id)
    {
        try
        {
            EmployerContext? employer = await GetEmployerAsync();
            if (employer is null) return Forbid();

            Application? application = await FindApplicationAsync(id, employer.CompanyId);
            if (application is null) return NotFound();

            return View(application);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Hoàn thành bước đang mở và sang bước kế tiếp: nhận hồ sơ, kết luận Đạt, gửi đề nghị (kèm lời đề nghị).
    // Cách chạy: ChangeAsync kiểm tra quyền -> service kiểm tra bước hiện tại đã đủ điều kiện -> mở bước kế tiếp và báo ứng viên.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Advance(Guid id, byte step, string? note, string? returnUrl)
    {
        try
        {
            return await ChangeAsync(id, note, returnUrl, async employer =>
            {
                await applications.AdvanceAsync(id, step, employer.Profile.UserId, note);
                return step switch
                {
                    ApplicationStatusIds.Submitted => "Đã nhận hồ sơ. Bước Xem xét đã mở.",
                    ApplicationStatusIds.Reviewing => "Hồ sơ đạt. Bước Phỏng vấn đã mở.",
                    _ => "Đã gửi đề nghị nhận việc. Đang chờ ứng viên trả lời."
                };
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Dừng hồ sơ ở bước đang mở.
    // Cách chạy: service bắt buộc có lý do, hủy lịch phỏng vấn đang chờ rồi chuyển hồ sơ sang Từ chối.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, byte step, string? reason)
    {
        try
        {
            return await ChangeAsync(id, reason, null, async employer =>
            {
                await applications.RejectAsync(id, step, employer.Profile.UserId, reason);
                return "Đã dừng hồ sơ và gửi lý do cho ứng viên.";
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Ghi kết quả vòng phỏng vấn: Đạt, Không đạt (dừng hồ sơ) hoặc Vắng mặt (mời lại).
    // Cách chạy: vòng phỏng vấn phải thuộc hồ sơ này; Vắng mặt gọi MarkNoShowAsync, Đạt / Không đạt gọi RecordResultAsync.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordResult(Guid id, Guid interviewId, string? version, byte outcome, string? feedback, string? reason)
    {
        try
        {
            return await ChangeAsync(id, reason, null, async employer =>
            {
                Interview? interview = await interviews.GetDetailAsync(interviewId);
                if (interview is null || interview.ApplicationId != id) throw new KeyNotFoundException("Không tìm thấy buổi phỏng vấn.");
                if (feedback?.Length > 2000) throw new ArgumentException("Nhận xét dài hơn 2.000 ký tự.");

                if (outcome == InterviewResultInput.NoShow)
                {
                    await interviews.MarkNoShowAsync(interviewId, feedback, version);
                    return "Đã ghi nhận ứng viên vắng mặt. Bạn có thể mời lại hoặc từ chối hồ sơ.";
                }

                await interviews.RecordResultAsync(interviewId, outcome, feedback, reason, employer.Profile.UserId, version);
                return outcome == InterviewOutcomes.Pass
                    ? "Đã ghi kết quả Đạt. Bạn có thể gửi đề nghị nhận việc."
                    : "Đã ghi kết quả Không đạt. Hồ sơ dừng tại bước Phỏng vấn.";
            });
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Phần chung của các thao tác trên hồ sơ: kiểm tra quyền, chạy, báo kết quả rồi quay lại trang.
    // Luật chuyển bước nằm ở tầng service; ở đây chỉ hiện lại lỗi service trả về.
    private async Task<IActionResult> ChangeAsync(Guid id, string? text, string? returnUrl, Func<EmployerContext, Task<string>> action)
    {
        try
        {
            EmployerContext? employer = await GetEmployerAsync();
            if (employer is null) return Forbid();

            Application? application = await FindApplicationAsync(id, employer.CompanyId);
            if (application is null) return NotFound();

            if (!ModelState.IsValid || text?.Length > 1000)
            {
                TempData["ErrorMessage"] = "Thông tin gửi lên chưa hợp lệ hoặc nội dung dài hơn 1.000 ký tự.";
            }
            else
            {
                try
                {
                    TempData["SuccessMessage"] = await action(employer);
                }
                catch (DbUpdateConcurrencyException)
                {
                    TempData["ErrorMessage"] = "Hồ sơ vừa được cập nhật ở nơi khác. Hãy xem lại bước hiện tại.";
                }
                catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or KeyNotFoundException)
                {
                    TempData["ErrorMessage"] = ex.Message;
                }
            }

            // Thao tác từ danh sách thì quay lại đúng danh sách (giữ bộ lọc); còn lại về trang chi tiết.
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ChangeAsync));
            throw;
        }
    }

    // Trang lịch phỏng vấn: lấy mọi vòng phỏng vấn của công ty, view chia thành các nhóm.
    [HttpGet]
    public async Task<IActionResult> Interviews()
    {
        try
        {
            EmployerContext? employer = await GetEmployerAsync();
            if (employer is null) return Forbid();

            return View(await interviews.GetByCompanyAsync(employer.CompanyId));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Mở form khung giờ. Có interviewId là đổi lịch vòng cũ (điền sẵn dữ liệu), không có là mời vòng mới.
    // Hồ sơ không ở bước Phỏng vấn thì quay lại trang chi tiết kèm lý do.
    [HttpGet]
    public async Task<IActionResult> Schedule(Guid id, Guid? interviewId)
    {
        try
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

                if (!application.IsInterviewing || !CanModify(interview))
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
            else if (!RecruitmentFlow.CanInvite(RecruitmentFlow.GetStage(
                application.CurrentStatusId, await interviews.GetByApplicationAsync(id), DateTime.UtcNow)))
            {
                TempData["ErrorMessage"] = application.IsInterviewing
                    ? "Hồ sơ đang có một vòng phỏng vấn chưa xong, chưa thể mời thêm vòng."
                    : "Chỉ mời phỏng vấn được khi hồ sơ đang ở bước Phỏng vấn.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(model);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Lưu khung giờ. Cách chạy: kiểm tra form -> đổi giờ Việt Nam sang UTC -> tạo vòng mới hoặc đổi lịch -> về trang chi tiết.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(Guid id, InterviewFormViewModel model)
    {
        try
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
                    await interviews.CreateAsync(id, data, slots, employer.Profile.Id);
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
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Hủy vòng phỏng vấn chưa diễn ra. version giúp phát hiện lịch đã bị người khác sửa trước đó.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelInterview(Guid id, Guid interviewId, string? version, string? returnUrl)
    {
        try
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
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Lấy hồ sơ và kiểm tra hồ sơ thuộc công ty; không thuộc thì trả null (trang báo 404).
    private async Task<Application?> FindApplicationAsync(Guid id, Guid companyId)
    {
        try
        {
            Application? application = await applications.GetDetailAsync(id);
            return application?.JobPosting.CompanyId == companyId ? application : null;
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(FindApplicationAsync));
            throw;
        }
    }

    // Từ tài khoản đăng nhập tìm hồ sơ nhà tuyển dụng và công ty; chưa là thành viên chính thức thì trả null.
    private async Task<EmployerContext?> GetEmployerAsync()
    {
        try
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)) return null;

            EmployerProfile? profile = await employerProfiles.GetByUserIdAsync(userId);
            if (profile is null) return null;

            CompanyRecruiter? membership = await recruiters.GetCurrentMembershipAsync(profile.Id);
            return membership?.JoinStatus == RecruiterJoinStatuses.Active
                ? new EmployerContext(profile, membership.CompanyId)
                : null;
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(GetEmployerAsync));
            throw;
        }
    }

    // Chỉ đổi / hủy được vòng còn hiệu lực và chưa tới giờ phỏng vấn.
    private static bool CanModify(Interview interview)
    {
        try
        {
            return interview.IsActive &&
                (interview.SelectedSlot is null || interview.SelectedSlot.StartAt > DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(CanModify));
            throw;
        }
    }

    private sealed record EmployerContext(EmployerProfile Profile, Guid CompanyId);
}
