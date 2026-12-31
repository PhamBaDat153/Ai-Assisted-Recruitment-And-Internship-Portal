using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IEmployerDashboardService.
    /// </summary>
    public class EmployerDashboardService(
        IEmployerProfileService employerProfiles,
        ICompanyRecruiterService recruiters,
        ICompanyService companies,
        IMessageService messages,
        IJobPostingRepository postingRepository,
        IApplicationRepository applicationRepository,
        IApplicationStatusHistoryRepository historyRepository,
        IInterviewRepository interviewRepository,
        IMatchingResultRepository matchingResultRepository) : IEmployerDashboardService
    {
        // Lấy số liệu Dashboard nhà tuyển dụng. Công ty chưa sẵn sàng thì chỉ trả bước hướng dẫn tiếp theo.
        public async Task<EmployerDashboardViewModel> GetAsync(Guid userId, string? periodKey)
        {
            DashboardPeriod period = DashboardPeriod.Resolve(periodKey);

            EmployerProfile? profile = await employerProfiles.GetByUserIdAsync(userId);
            CompanyRecruiter? membership = profile is null ? null : await recruiters.GetCurrentMembershipAsync(profile.Id);
            Company? company = membership is null
                ? null
                : membership.Company ?? await companies.GetDetailAsync(membership.CompanyId);

            EmployerDashboardSetup setup = ResolveSetup(membership, company);
            if (setup != EmployerDashboardSetup.Ready)
            {
                return new EmployerDashboardViewModel
                {
                    CompanyName = company?.NameVi ?? "",
                    Setup = setup,
                    Period = period
                };
            }

            return await BuildAsync(userId, company!, period);
        }

        // Danh sách ứng viên nộp trong kỳ để xuất Excel. Email, số điện thoại chỉ lấy khi sinh viên cho phép.
        public async Task<List<ExportApplicant>> GetApplicantsAsync(Guid companyId, DashboardPeriod period)
        {
            DateOnly periodStart = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow)).AddDays(1 - period.Days);
            DateTime startUtc = VietnamTime.ToUtc(periodStart.ToDateTime(TimeOnly.MinValue));

            Dictionary<Guid, string> titles = (await postingRepository.GetByCompanyAsync(companyId)).ToDictionary(
                posting => posting.Id,
                posting => JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese).Title);

            var rows = await applicationRepository.Query()
                .AsNoTracking()
                .Where(application => application.JobPosting.CompanyId == companyId && application.JobPosting.DeletedAt == null
                    && application.SubmittedAt >= startUtc)
                .OrderByDescending(application => application.SubmittedAt)
                .Select(application => new
                {
                    application.JobPostingId,
                    application.CVId,
                    application.SubmittedAt,
                    application.StudentProfile.FullName,
                    application.StudentProfile.ShowEmailToEmployers,
                    application.StudentProfile.ShowPhoneToEmployers,
                    Email = application.StudentProfile.ShowEmailToEmployers ? application.StudentProfile.User.Email : null,
                    PhoneNumber = application.StudentProfile.ShowPhoneToEmployers ? application.StudentProfile.PhoneNumber : null,
                    CvTitle = application.CV.Title,
                    Status = application.CurrentStatus.NameVi
                })
                .ToListAsync();

            Dictionary<(Guid, Guid), MatchingResult> scores = (await matchingResultRepository.Query()
                    .AsNoTracking()
                    .Where(result => result.IsLatest && result.JobPosting.CompanyId == companyId)
                    .ToListAsync())
                .ToDictionary(result => (result.CVId, result.JobPostingId));

            return rows.Select(row =>
            {
                MatchingResult? match = scores.GetValueOrDefault((row.CVId, row.JobPostingId));
                return new ExportApplicant(
                    row.FullName, titles.GetValueOrDefault(row.JobPostingId, "Tin đã xóa"),
                    row.ShowEmailToEmployers, row.Email, row.ShowPhoneToEmployers, row.PhoneNumber, row.CvTitle,
                    match is null ? null : EmployerApplicantDisplay.RoundScore(match.Score),
                    match is not null && EmployerApplicantDisplay.IsAiScore(match), row.Status, row.SubmittedAt);
            }).ToList();
        }

        // Tính mọi số liệu của công ty. Cách chạy: lấy tin, đơn, lịch phỏng vấn một lần -> đếm và nhóm trong bộ nhớ -> gom vào view model.
        private async Task<EmployerDashboardViewModel> BuildAsync(Guid userId, Company company, DashboardPeriod period)
        {
            DateTime now = DateTime.UtcNow;
            DateOnly today = DateOnly.FromDateTime(VietnamTime.FromUtc(now));

            List<JobPosting> postings = await postingRepository.GetByCompanyAsync(company.Id);
            Dictionary<Guid, string> titles = postings.ToDictionary(
                posting => posting.Id,
                posting => JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese).Title);

            // Chỉ lấy các cột cần đếm, không tải cả hồ sơ.
            List<ApplicationRow> applications = await applicationRepository.Query()
                .AsNoTracking()
                .Where(application => application.JobPosting.CompanyId == company.Id && application.JobPosting.DeletedAt == null)
                .Select(application => new ApplicationRow(
                    application.Id, application.JobPostingId, application.CVId, application.StudentProfile.FullName,
                    application.CurrentStatusId, application.SubmittedAt))
                .ToListAsync();

            List<JobPosting> active = postings
                .Where(posting => posting.Status == JobPostingStatuses.Published && posting.ApplicationDeadline >= today)
                .OrderBy(posting => posting.ApplicationDeadline)
                .ToList();

            // Kỳ đang xem gồm cả hôm nay; kỳ trước là khoảng dài bằng vậy ngay trước đó.
            DateOnly periodStart = today.AddDays(1 - period.Days);
            DateOnly previousStart = periodStart.AddDays(-period.Days);
            List<ApplicationRow> received = applications.Where(row => LocalDate(row.SubmittedAt) >= periodStart).ToList();

            List<InterviewRow> interviews = await LoadInterviewsAsync(company.Id);
            List<InterviewRow> upcoming = interviews
                .Where(round => round.Status == InterviewStatuses.Scheduled && round.EndAt > now)
                .OrderBy(round => round.StartAt)
                .ToList();
            // Đã phỏng vấn xong mà chưa ghi kết quả: hồ sơ chưa sang được bước Đề nghị nhận việc.
            int needResult = interviews.Count(round => round.Status == InterviewStatuses.Scheduled && round.EndAt <= now);
            List<InterviewRow> waiting = interviews
                .Where(round => round.Status == InterviewStatuses.SlotsOffered)
                .ToList();

            List<ApplicationRow> newApplications = applications
                .Where(row => row.StatusId == ApplicationStatusIds.Submitted)
                .ToList();
            int unreadMessages = await messages.CountTotalUnreadAsync(userId);

            return new EmployerDashboardViewModel
            {
                CompanyId = company.Id,
                CompanyName = company.NameVi,
                Period = period,
                HasPostings = postings.Count > 0,
                Tasks = BuildTasks(postings, active, newApplications, needResult, waiting, titles, unreadMessages, now, today),

                ActivePostings = active.Count,
                PendingPostings = postings.Count(posting => posting.Status == JobPostingStatuses.PendingReview),
                ReceivedCount = received.Count,
                PreviousReceivedCount = applications.Count(row =>
                    LocalDate(row.SubmittedAt) >= previousStart && LocalDate(row.SubmittedAt) < periodStart),
                InterviewsNext7Days = upcoming.Count(round => LocalDate(round.StartAt!.Value) < today.AddDays(7)),
                HiredCount = applications.Count(row =>
                    row.StatusId == ApplicationStatusIds.Hired && active.Exists(posting => posting.Id == row.JobPostingId)),
                HeadcountTotal = active.Sum(posting => posting.Headcount),

                Trend = BuildTrend(received, period, periodStart),
                Funnel = await BuildFunnelAsync(received),
                RejectedCount = received.Count(row => row.StatusId == ApplicationStatusIds.Rejected),
                WithdrawnCount = received.Count(row => row.StatusId == ApplicationStatusIds.Withdrawn),

                Candidates = await BuildCandidatesAsync(newApplications, titles),
                NewCandidateCount = newApplications.Count,

                Interviews = upcoming.Take(EmployerDashboardRules.ListSize)
                    .Select(round => new EmployerDashboardInterview(
                        round.ApplicationId, round.StudentName, titles.GetValueOrDefault(round.JobPostingId, "Tin đã xóa"),
                        round.RoundNumber, round.Mode, round.MeetingUrl, round.StartAt!.Value, round.EndAt!.Value))
                    .ToList(),
                WaitingInterviewCount = waiting.Count,

                Jobs = active.Select(posting =>
                {
                    List<ApplicationRow> rows = applications.Where(row => row.JobPostingId == posting.Id).ToList();
                    return new EmployerDashboardJob(
                        posting.Id, titles[posting.Id], posting.ViewCount, rows.Count,
                        rows.Count(row => row.StatusId == ApplicationStatusIds.Submitted),
                        rows.Count(row => row.StatusId == ApplicationStatusIds.Hired),
                        posting.Headcount, posting.ApplicationDeadline,
                        posting.ApplicationDeadline.DayNumber - today.DayNumber);
                }).ToList()
            };
        }

        // Xác định công ty đang ở bước nào: chưa có công ty, chờ duyệt thành viên, chờ xác minh... hay đã sẵn sàng.
        private static EmployerDashboardSetup ResolveSetup(CompanyRecruiter? membership, Company? company)
        {
            if (membership is null || company is null) return EmployerDashboardSetup.NoCompany;
            if (membership.JoinStatus == RecruiterJoinStatuses.Requested) return EmployerDashboardSetup.WaitingForMembership;
            if (membership.JoinStatus != RecruiterJoinStatuses.Active) return EmployerDashboardSetup.NoCompany;

            return company.VerificationStatus switch
            {
                CompanyVerificationStatuses.Approved => EmployerDashboardSetup.Ready,
                CompanyVerificationStatuses.Rejected => EmployerDashboardSetup.CompanyRejected,
                CompanyVerificationStatuses.Suspended => EmployerDashboardSetup.CompanySuspended,
                _ => EmployerDashboardSetup.WaitingForVerification
            };
        }

        // Lấy các vòng phỏng vấn đang chờ của công ty, chỉ những cột Dashboard cần.
        private Task<List<InterviewRow>> LoadInterviewsAsync(Guid companyId) => interviewRepository.Query()
            .AsNoTracking()
            // Chỉ hồ sơ đang ở bước Phỏng vấn mới có lịch cần theo dõi.
            .Where(round => round.Application.JobPosting.CompanyId == companyId
                && round.Application.CurrentStatusId == ApplicationStatusIds.Interviewing
                && (round.Status == InterviewStatuses.Scheduled || round.Status == InterviewStatuses.SlotsOffered))
            .Select(round => new InterviewRow(
                round.ApplicationId, round.Application.JobPostingId, round.Application.StudentProfile.FullName,
                round.RoundNumber, round.Mode, round.MeetingUrl, round.Status,
                round.SelectedSlot == null ? null : (DateTime?)round.SelectedSlot.StartAt,
                round.SelectedSlot == null ? null : (DateTime?)round.SelectedSlot.EndAt,
                round.InterviewSlots.Max(slot => (DateTime?)slot.StartAt)))
            .ToListAsync();

        // Các việc cần làm ngay, theo thứ tự ưu tiên. Việc nào không có thì bỏ qua.
        private static List<EmployerDashboardTask> BuildTasks(
            List<JobPosting> postings, List<JobPosting> active, List<ApplicationRow> newApplications,
            int needResult, List<InterviewRow> waiting, Dictionary<Guid, string> titles, int unreadMessages, DateTime now, DateOnly today)
        {
            var tasks = new List<EmployerDashboardTask>();

            // Đơn quá hạn: trang ứng viên xem theo từng tin, nên dẫn tới tin đang có nhiều đơn quá hạn nhất.
            List<IGrouping<Guid, ApplicationRow>> overdue = newApplications
                .Where(row => row.SubmittedAt <= now.AddDays(-EmployerDashboardRules.OverdueDays))
                .GroupBy(row => row.JobPostingId)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Min(row => row.SubmittedAt))
                .ToList();
            if (overdue.Count > 0)
            {
                Guid jobId = overdue[0].Key;
                tasks.Add(new EmployerDashboardTask(
                    EmployerDashboardTaskKind.OverdueApplications, overdue.Sum(group => group.Count()),
                    jobId, titles[jobId], overdue.Count));
            }

            if (needResult > 0)
            {
                tasks.Add(new EmployerDashboardTask(EmployerDashboardTaskKind.InterviewResults, needResult));
            }

            // Khung giờ cuối cùng còn dưới 24 giờ hoặc đã qua mà ứng viên chưa chọn.
            int expiringSlots = waiting.Count(round =>
                round.LastSlotAt is null || round.LastSlotAt <= now.AddHours(EmployerDashboardRules.SlotWarningHours));
            if (expiringSlots > 0)
            {
                tasks.Add(new EmployerDashboardTask(EmployerDashboardTaskKind.ExpiringInterviewSlots, expiringSlots));
            }

            AddPostingTask(EmployerDashboardTaskKind.RejectedPostings,
                postings.Where(posting => posting.Status == JobPostingStatuses.Rejected).ToList());
            AddPostingTask(EmployerDashboardTaskKind.ExpiringPostings,
                active.Where(posting => posting.ApplicationDeadline <= today.AddDays(EmployerDashboardRules.DeadlineWarningDays)).ToList());

            if (unreadMessages > 0)
            {
                tasks.Add(new EmployerDashboardTask(EmployerDashboardTaskKind.UnreadMessages, unreadMessages));
            }

            return tasks;

            // Chỉ có một tin thì mở thẳng tin đó, nhiều tin thì mở danh sách.
            void AddPostingTask(EmployerDashboardTaskKind kind, List<JobPosting> items)
            {
                if (items.Count == 0) return;
                Guid? single = items.Count == 1 ? items[0].Id : null;
                tasks.Add(new EmployerDashboardTask(kind, items.Count, single, single is null ? null : titles[items[0].Id], items.Count));
            }
        }

        // Chia kỳ thành các cột 1 hoặc 2 tuần rồi đếm số đơn trong từng cột.
        private static List<DashboardBar> BuildTrend(
            List<ApplicationRow> received, DashboardPeriod period, DateOnly periodStart)
        {
            var bars = new List<DashboardBar>();
            for (int offset = 0; offset < period.Days; offset += period.BarDays)
            {
                DateOnly from = periodStart.AddDays(offset);
                DateOnly to = from.AddDays(period.BarDays - 1);
                bars.Add(new DashboardBar(from, to,
                    received.Count(row => LocalDate(row.SubmittedAt) >= from && LocalDate(row.SubmittedAt) <= to)));
            }

            return bars;
        }

        // Phễu tính theo bước xa nhất hồ sơ từng đạt (lịch sử trạng thái),
        // nên hồ sơ bị từ chối sau phỏng vấn vẫn được tính là đã qua phỏng vấn.
        // Cách chạy: tìm bước xa nhất của từng đơn -> mỗi bước đếm số đơn đã tới ít nhất bước đó -> tính phần trăm.
        private async Task<List<DashboardStage>> BuildFunnelAsync(List<ApplicationRow> received)
        {
            List<Guid> ids = received.Select(row => row.Id).ToList();
            Dictionary<Guid, byte> furthest = await historyRepository.Query()
                .AsNoTracking()
                .Where(history => ids.Contains(history.ApplicationId) && history.ToStatusId <= ApplicationStatusIds.Hired)
                .GroupBy(history => history.ApplicationId)
                .Select(group => new { ApplicationId = group.Key, Stage = group.Max(history => history.ToStatusId) })
                .ToDictionaryAsync(item => item.ApplicationId, item => item.Stage);

            List<byte> stages = received
                .Select(row => Math.Max(
                    furthest.GetValueOrDefault(row.Id, ApplicationStatusIds.Submitted),
                    row.StatusId <= ApplicationStatusIds.Hired ? row.StatusId : ApplicationStatusIds.Submitted))
                .ToList();

            (byte Id, string Label)[] steps =
            [
                (ApplicationStatusIds.Submitted, "Đã nộp"),
                (ApplicationStatusIds.Reviewing, "Đã xem xét"),
                (ApplicationStatusIds.Interviewing, "Phỏng vấn"),
                (ApplicationStatusIds.Offered, "Đề nghị"),
                (ApplicationStatusIds.Hired, "Đã tuyển")
            ];
            return steps.Select(step =>
            {
                int count = stages.Count(stage => stage >= step.Id);
                int percent = stages.Count == 0 ? 0 : (int)Math.Round(count * 100m / stages.Count, MidpointRounding.AwayFromZero);
                return new DashboardStage(step.Label, count, percent);
            }).ToList();
        }

        // Đơn mới nộp: điểm phù hợp cao xếp trước, cùng điểm thì đơn chờ lâu hơn trước, chưa có điểm xếp cuối.
        // Cách chạy: lấy điểm phù hợp của các đơn mới -> ghép với đơn -> sắp xếp và lấy vài đơn đầu.
        private async Task<List<EmployerDashboardCandidate>> BuildCandidatesAsync(
            List<ApplicationRow> newApplications, Dictionary<Guid, string> titles)
        {
            List<Guid> cvIds = newApplications.Select(row => row.CVId).Distinct().ToList();
            List<Guid> jobIds = newApplications.Select(row => row.JobPostingId).Distinct().ToList();
            var results = await matchingResultRepository.Query()
                .AsNoTracking()
                .Where(result => result.IsLatest && cvIds.Contains(result.CVId) && jobIds.Contains(result.JobPostingId))
                .Select(result => new { result.CVId, result.JobPostingId, result.Score })
                .ToListAsync();
            Dictionary<(Guid, Guid), decimal> scores = results.ToDictionary(
                result => (result.CVId, result.JobPostingId), result => result.Score);

            return newApplications
                .Select(row => (Row: row, Score: scores.TryGetValue((row.CVId, row.JobPostingId), out decimal score) ? score : (decimal?)null))
                .OrderByDescending(item => item.Score.HasValue)
                .ThenByDescending(item => item.Score)
                .ThenBy(item => item.Row.SubmittedAt)
                .Take(EmployerDashboardRules.ListSize)
                .Select(item => new EmployerDashboardCandidate(
                    item.Row.Id, item.Row.StudentName, titles[item.Row.JobPostingId], item.Row.SubmittedAt,
                    item.Score is null ? null : EmployerApplicantDisplay.RoundScore(item.Score.Value)))
                .ToList();
        }

        // Đổi thời điểm UTC sang ngày Việt Nam.
        private static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(VietnamTime.FromUtc(utc));

        private sealed record ApplicationRow(
            Guid Id, Guid JobPostingId, Guid CVId, string StudentName, byte StatusId, DateTime SubmittedAt);

        private sealed record InterviewRow(
            Guid ApplicationId, Guid JobPostingId, string StudentName, byte RoundNumber, byte Mode, string? MeetingUrl,
            byte Status, DateTime? StartAt, DateTime? EndAt, DateTime? LastSlotAt);
    }
}
