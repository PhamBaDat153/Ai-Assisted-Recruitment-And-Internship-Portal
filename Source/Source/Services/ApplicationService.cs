using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IApplicationService.
    ///
    /// Bảng Applications có cột RowVersion: nếu hai người cùng đổi trạng thái một hồ sơ cùng lúc,
    /// người lưu sau sẽ nhận lỗi DbUpdateConcurrencyException thay vì ghi đè âm thầm.
    /// </summary>
    public class ApplicationService : IApplicationService
    {
        private readonly IApplicationRepository _applicationRepository;
        private readonly IApplicationStatusHistoryRepository _historyRepository;
        private readonly IApplicationStatusRepository _statusRepository;
        private readonly IJobPostingRepository _jobPostingRepository;
        private readonly ICVRepository _cvRepository;
        private readonly IStudentProfileRepository _studentProfileRepository;
        private readonly IRecruitmentTagRepository _tagRepository;
        private readonly IInterviewRepository _interviewRepository;
        private readonly IMatchingResultRepository _matchingResultRepository;
        private readonly ICompanyRecruiterRepository _companyRecruiterRepository;
        private readonly INotificationService _notificationService;
        private readonly ILogger<ApplicationService> _logger;

        public ApplicationService(
            IApplicationRepository applicationRepository,
            IApplicationStatusHistoryRepository historyRepository,
            IApplicationStatusRepository statusRepository,
            IJobPostingRepository jobPostingRepository,
            ICVRepository cvRepository,
            IStudentProfileRepository studentProfileRepository,
            IRecruitmentTagRepository tagRepository,
            IInterviewRepository interviewRepository,
            IMatchingResultRepository matchingResultRepository,
            ICompanyRecruiterRepository companyRecruiterRepository,
            INotificationService notificationService,
            ILogger<ApplicationService> logger)
        {
            _matchingResultRepository = matchingResultRepository;
            _tagRepository = tagRepository;
            _interviewRepository = interviewRepository;
            _applicationRepository = applicationRepository;
            _historyRepository = historyRepository;
            _statusRepository = statusRepository;
            _jobPostingRepository = jobPostingRepository;
            _cvRepository = cvRepository;
            _studentProfileRepository = studentProfileRepository;
            _companyRecruiterRepository = companyRecruiterRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        // Lấy danh sách trạng thái.
        public async Task<List<ApplicationStatus>> GetStatusesAsync()
        {
            List<ApplicationStatus> statuses = await _statusRepository.GetAllOrderedAsync();
            return statuses;
        }

        // Lấy các hồ sơ của sinh viên.
        public async Task<List<Application>> GetByStudentAsync(Guid studentProfileId)
        {
            List<Application> applications = await _applicationRepository.GetByStudentAsync(studentProfileId);
            return applications;
        }

        // Lấy hồ sơ của sinh viên ở một tin, để biết đã nộp tin đó chưa.
        public Task<Application?> GetForPostingAsync(Guid studentProfileId, Guid jobPostingId) =>
            _applicationRepository.GetByStudentAndPostingAsync(studentProfileId, jobPostingId);

        // Lấy các hồ sơ của một tin.
        public async Task<List<Application>> GetByJobPostingAsync(Guid jobPostingId, byte? statusId)
        {
            List<Application> applications = await _applicationRepository.GetByJobPostingAsync(jobPostingId, statusId);
            Dictionary<Guid, string?> emails = await _studentProfileRepository.GetEmailsByUserIdsAsync(
                applications
                    .Where(application => application.StudentProfile?.ShowEmailToEmployers == true)
                    .Select(application => application.StudentProfile!.UserId));
            foreach (Application application in applications)
            {
                if (application.StudentProfile is not null)
                {
                    emails.TryGetValue(application.StudentProfile.UserId, out string? email);
                    StudentProfilePrivacyHelper.ApplyEmployerContactPreferences(application.StudentProfile, email);
                }
            }
            return applications;
        }

        // Lấy hồ sơ đầy đủ.
        public async Task<Application?> GetDetailAsync(Guid applicationId)
        {
            Application? application = await _applicationRepository.GetDetailAsync(applicationId);
            return application;
        }

        // Lấy lịch sử đổi trạng thái.
        public async Task<List<ApplicationStatusHistory>> GetHistoryAsync(Guid applicationId)
        {
            List<ApplicationStatusHistory> history = await _historyRepository.GetByApplicationAsync(applicationId);
            return history;
        }

        // Sinh viên nộp hồ sơ.
        public async Task<Application> ApplyAsync(Guid studentProfileId, Guid studentUserId, Guid jobPostingId, Guid cvId, string? coverLetter)
        {
            // Bước 1: tin phải đang đăng và còn hạn nộp.
            JobPosting? posting = await _jobPostingRepository.GetByIdAsync(jobPostingId);
            if (posting == null || posting.Status != JobPostingStatuses.Published)
            {
                throw new InvalidOperationException("Tin tuyển dụng không còn nhận hồ sơ.");
            }
            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (posting.ApplicationDeadline < today)
            {
                throw new InvalidOperationException("Tin tuyển dụng đã hết hạn nộp hồ sơ.");
            }

            // Bước 2: CV phải thuộc về sinh viên và chưa bị xóa.
            CV? cv = await _cvRepository.GetByIdAsync(cvId);
            if (cv == null || cv.StudentProfileId != studentProfileId || cv.DeletedAt.HasValue)
            {
                throw new KeyNotFoundException("Không tìm thấy CV.");
            }

            // Bước 2b: luật tag - tin có tag thì CV phải có ít nhất một tag trùng.
            if (!await _tagRepository.CVMatchesJobPostingAsync(cvId, jobPostingId))
            {
                throw new InvalidOperationException(
                    "CV này chưa có tag ngành phù hợp với tin tuyển dụng. Hãy gắn tag tương ứng cho CV trong trang Quản lý CV rồi nộp lại.");
            }

            // Bước 2c: tin đặt mức phù hợp AI tối thiểu thì CV phải được AI đánh giá đạt ngưỡng (kết quả còn hiệu lực).
            if (posting.MinAiMatchScore.HasValue)
            {
                MatchingResult? latestMatch = await _matchingResultRepository.GetLatestAsync(cvId, jobPostingId);
                CvApplyGate gate = CvJobMatchRules.Evaluate(posting, cv, latestMatch);
                switch (gate.Status)
                {
                    case CvApplyGateStatus.NotEvaluated:
                        throw new InvalidOperationException(
                            $"Nhà tuyển dụng yêu cầu CV phù hợp tối thiểu {gate.MinScore}% theo đánh giá AI. "
                            + "Hãy bấm \"Đánh giá mức độ phù hợp bằng AI\" cho CV này rồi nộp lại.");
                    case CvApplyGateStatus.Stale:
                        throw new InvalidOperationException(
                            "Tin tuyển dụng hoặc CV đã thay đổi sau lần đánh giá AI gần nhất. Hãy đánh giá lại rồi nộp hồ sơ.");
                    case CvApplyGateStatus.BelowMinimum:
                        throw new InvalidOperationException(
                            $"CV này đạt {gate.Score}%, chưa đủ mức phù hợp tối thiểu {gate.MinScore}% nhà tuyển dụng yêu cầu. "
                            + "Hãy chọn CV khác hoặc cập nhật CV rồi đánh giá lại.");
                }
            }

            // Bước 3: mỗi sinh viên chỉ ứng tuyển một lần cho mỗi tin.
            Application? existing = await _applicationRepository.GetByStudentAndPostingAsync(studentProfileId, jobPostingId);
            if (existing != null)
            {
                throw new InvalidOperationException("Bạn đã ứng tuyển tin này rồi.");
            }

            // Bước 4: tạo hồ sơ ở trạng thái "Đã nộp". Tự sinh Id để bảng lịch sử tham chiếu được.
            DateTime now = DateTime.UtcNow;
            Application newApplication = new Application();
            newApplication.Id = Guid.CreateVersion7();
            newApplication.StudentProfileId = studentProfileId;
            newApplication.JobPostingId = jobPostingId;
            newApplication.CVId = cvId;
            newApplication.CoverLetter = TextHelper.TrimOrNull(coverLetter);
            newApplication.CurrentStatusId = ApplicationStatusIds.Submitted;
            newApplication.SubmittedAt = now;
            newApplication.LastStatusChangedAt = now;
            await _applicationRepository.AddAsync(newApplication);

            // Bước 5: ghi dòng lịch sử đầu tiên: (chưa có) -> Đã nộp.
            ApplicationStatusHistory firstHistory = new ApplicationStatusHistory();
            firstHistory.ApplicationId = newApplication.Id;
            firstHistory.FromStatusId = null;
            firstHistory.ToStatusId = ApplicationStatusIds.Submitted;
            firstHistory.ChangedByUserId = studentUserId;
            firstHistory.ChangedAt = now;
            await _historyRepository.AddAsync(firstHistory);

            // Bước 6: lưu cả 2 bảng trong một transaction.
            try
            {
                await _applicationRepository.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new InvalidOperationException("Bạn đã ứng tuyển tin này rồi.", ex);
            }

            // Bước 7: gửi thông báo cho các nhà tuyển dụng Active của công ty (không làm fail luồng nộp đơn nếu lỗi).
            await NotifyApplicationSubmittedSafeAsync(newApplication, posting.CompanyId);

            return newApplication;
        }

        // Nhà tuyển dụng hoàn thành bước đang mở.
        public async Task AdvanceAsync(Guid applicationId, byte expectedStep, Guid employerUserId, string? note)
        {
            // Bước 1: hồ sơ phải còn ở đúng bước người dùng đang thấy.
            Application application = await GetApplicationOrThrowAsync(applicationId);
            EnsureStep(application, expectedStep);

            // Bước 2: bước đang mở phải đủ điều kiện hoàn thành.
            List<Interview> rounds = await _interviewRepository.GetByApplicationAsync(applicationId);
            RecruitmentStage stage = RecruitmentFlow.GetStage(application.CurrentStatusId, rounds, DateTime.UtcNow);
            if (RecruitmentFlow.NextStepForEmployer(stage) is not byte nextStep)
            {
                throw new InvalidOperationException(RecruitmentFlow.GetBlockedReason(stage));
            }
            if (nextStep == ApplicationStatusIds.Offered && string.IsNullOrWhiteSpace(note))
            {
                throw new InvalidOperationException("Hãy viết lời đề nghị gửi ứng viên.");
            }

            // Bước 3: mở bước kế tiếp.
            await MoveToStatusAsync(application, nextStep, employerUserId, note);
            await NotifyStatusChangedToStudentSafeAsync(application, nextStep);
        }

        // Nhà tuyển dụng dừng hồ sơ.
        public async Task RejectAsync(Guid applicationId, byte expectedStep, Guid employerUserId, string? reason)
        {
            Application application = await GetApplicationOrThrowAsync(applicationId);
            EnsureStep(application, expectedStep);
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new InvalidOperationException("Hãy ghi lý do gửi ứng viên.");
            }

            await CancelOpenRoundsAsync(applicationId);
            await MoveToStatusAsync(application, ApplicationStatusIds.Rejected, employerUserId, reason);
            await NotifyStatusChangedToStudentSafeAsync(application, ApplicationStatusIds.Rejected);
        }

        // Sinh viên nhận lời đề nghị.
        public async Task AcceptOfferAsync(Guid applicationId, Guid studentProfileId, Guid studentUserId)
        {
            Application application = await GetOwnApplicationOrThrowAsync(applicationId, studentProfileId);
            if (application.CurrentStatusId != ApplicationStatusIds.Offered)
            {
                throw new InvalidOperationException("Hồ sơ này không có lời mời nhận việc đang chờ trả lời.");
            }

            await MoveToStatusAsync(application, ApplicationStatusIds.Hired, studentUserId, null);
            await NotifyStudentDecisionSafeAsync(application, "Ứng viên đã nhận lời", "đã nhận lời mời nhận việc cho vị trí");
        }

        // Sinh viên rút hồ sơ hoặc từ chối lời mời.
        public async Task WithdrawAsync(Guid applicationId, byte expectedStep, Guid studentProfileId, Guid studentUserId, string? reason)
        {
            Application application = await GetOwnApplicationOrThrowAsync(applicationId, studentProfileId);
            EnsureStep(application, expectedStep);
            bool declinesOffer = application.CurrentStatusId == ApplicationStatusIds.Offered;

            await CancelOpenRoundsAsync(applicationId);
            await MoveToStatusAsync(application, ApplicationStatusIds.Withdrawn, studentUserId, reason);
            await NotifyStudentDecisionSafeAsync(
                application,
                declinesOffer ? "Ứng viên từ chối lời mời" : "Ứng viên đã rút hồ sơ",
                declinesOffer ? "đã từ chối lời mời nhận việc cho vị trí" : "đã rút hồ sơ khỏi vị trí");
        }

        // ===== Các hàm phụ dùng nội bộ =====

        // Tìm hồ sơ; báo lỗi nếu không có.
        private async Task<Application> GetApplicationOrThrowAsync(Guid applicationId)
        {
            Application? application = await _applicationRepository.GetByIdAsync(applicationId);
            if (application == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }
            return application;
        }

        // Tìm hồ sơ của chính sinh viên; hồ sơ của người khác coi như không có.
        private async Task<Application> GetOwnApplicationOrThrowAsync(Guid applicationId, Guid studentProfileId)
        {
            Application application = await GetApplicationOrThrowAsync(applicationId);
            if (application.StudentProfileId != studentProfileId)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }
            return application;
        }

        // Hồ sơ phải đang mở và còn ở đúng bước người dùng nhìn thấy lúc bấm.
        private static void EnsureStep(Application application, byte expectedStep)
        {
            if (!RecruitmentFlow.IsOpen(application.CurrentStatusId))
            {
                throw new InvalidOperationException("Hồ sơ đã kết thúc, không thể thay đổi.");
            }
            if (application.CurrentStatusId != expectedStep)
            {
                throw new InvalidOperationException($"Hồ sơ đã sang bước {RecruitmentFlow.StepName(application.CurrentStatusId)}. Hãy xem lại trước khi thao tác.");
            }
        }

        // Hồ sơ dừng thì lịch phỏng vấn đang chờ cũng hủy theo. Lưu cùng lúc với trạng thái hồ sơ.
        private async Task CancelOpenRoundsAsync(Guid applicationId)
        {
            List<Interview> rounds = await _interviewRepository.Query()
                .Include(round => round.SelectedSlot)
                .Where(round => round.ApplicationId == applicationId
                    && (round.Status == InterviewStatuses.SlotsOffered || round.Status == InterviewStatuses.Scheduled))
                .ToListAsync();

            // Vòng vừa ghi kết quả trong cùng thao tác đã đổi trong bộ nhớ nên phải kiểm tra lại IsActive.
            foreach (Interview round in rounds.Where(round => round.IsActive))
            {
                round.Status = InterviewStatuses.Cancelled;
                round.UpdatedAt = DateTime.UtcNow;
                if (round.SelectedSlot != null)
                {
                    round.SelectedSlot.IsBooked = false;
                }
            }
        }

        // Đổi trạng thái hồ sơ và ghi lịch sử. Nơi gọi phải kiểm tra luật chuyển bước trước.
        private async Task MoveToStatusAsync(Application application, byte newStatusId, Guid changedByUserId, string? note)
        {
            // Bước 1: ghi dòng lịch sử (từ trạng thái cũ sang trạng thái mới).
            DateTime now = DateTime.UtcNow;
            ApplicationStatusHistory history = new ApplicationStatusHistory();
            history.ApplicationId = application.Id;
            history.FromStatusId = application.CurrentStatusId;
            history.ToStatusId = newStatusId;
            history.ChangedByUserId = changedByUserId;
            history.ChangedAt = now;
            history.Note = TextHelper.TrimOrNull(note);
            await _historyRepository.AddAsync(history);

            // Bước 2: cập nhật trạng thái hiện tại của hồ sơ (bản sao của dòng lịch sử mới nhất).
            application.CurrentStatusId = newStatusId;
            application.LastStatusChangedAt = now;

            // Bước 3: lưu tất cả thay đổi trong một transaction.
            await _applicationRepository.SaveChangesAsync();
        }

        // ===== Các hàm gửi thông báo an toàn (không làm hỏng nghiệp vụ chính) =====

        private async Task NotifyApplicationSubmittedSafeAsync(Application application, Guid companyId)
        {
            try
            {
                string jobTitle = await GetJobTitleAsync(application.JobPostingId);
                await NotifyActiveRecruitersAsync(
                    companyId,
                    NotificationTypes.ApplicationSubmitted,
                    "Có hồ sơ ứng tuyển mới",
                    $"Một ứng viên vừa nộp hồ sơ vào vị trí \"{jobTitle}\".",
                    $"/EmployerApplications/Details/{application.Id}",
                    application.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không tạo được thông báo nộp hồ sơ cho đơn {ApplicationId}.",
                    application.Id);
            }
        }

        // Báo cho sinh viên khi hồ sơ đổi bước. Lỗi gửi thông báo chỉ ghi log, không làm hỏng thao tác chính.
        private async Task NotifyStatusChangedToStudentSafeAsync(Application application, byte newStatusId)
        {
            try
            {
                StudentProfile? student = await _studentProfileRepository.GetByIdAsync(application.StudentProfileId);
                if (student == null)
                {
                    return;
                }

                string jobTitle = await GetJobTitleAsync(application.JobPostingId);
                (string title, string body) = DescribeForStudent(newStatusId, jobTitle);

                await _notificationService.CreateAsync(
                    student.UserId,
                    NotificationTypes.ApplicationStatusChanged,
                    title,
                    body,
                    $"/StudentApplications/Details/{application.Id}",
                    NotificationEntityTypes.Application,
                    application.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không tạo được thông báo đổi trạng thái cho đơn {ApplicationId}.",
                    application.Id);
            }
        }

        // Báo cho nhà tuyển dụng khi sinh viên nhận lời, từ chối lời mời hoặc rút hồ sơ.
        // Gửi cho mọi nhà tuyển dụng đang hoạt động của công ty; lỗi chỉ ghi log.
        private async Task NotifyStudentDecisionSafeAsync(Application application, string title, string action)
        {
            try
            {
                JobPosting? posting = await _jobPostingRepository.GetDetailAsync(application.JobPostingId);
                if (posting == null)
                {
                    return;
                }

                string jobTitle = ResolveJobTitle(posting);
                await NotifyActiveRecruitersAsync(
                    posting.CompanyId,
                    NotificationTypes.ApplicationStatusChanged,
                    title,
                    $"Một ứng viên {action} \"{jobTitle}\".",
                    $"/EmployerApplications/Details/{application.Id}",
                    application.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không tạo được thông báo quyết định của ứng viên cho đơn {ApplicationId}.",
                    application.Id);
            }
        }

        // Lấy các thành viên đang hoạt động của công ty rồi tạo cho mỗi người một thông báo.
        private async Task NotifyActiveRecruitersAsync(
            Guid companyId,
            string type,
            string title,
            string body,
            string linkUrl,
            Guid applicationId)
        {
            List<CompanyRecruiter> recruiters = await _companyRecruiterRepository.GetByCompanyAsync(
                companyId,
                RecruiterJoinStatuses.Active);

            List<Guid> recipientUserIds = recruiters
                .Where(recruiter => recruiter.EmployerProfile != null)
                .Select(recruiter => recruiter.EmployerProfile.UserId)
                .Distinct()
                .ToList();

            foreach (Guid recipientUserId in recipientUserIds)
            {
                await _notificationService.CreateAsync(
                    recipientUserId,
                    type,
                    title,
                    body,
                    linkUrl,
                    NotificationEntityTypes.Application,
                    applicationId);
            }
        }

        // Lấy tên tin tuyển dụng để đưa vào nội dung thông báo.
        private async Task<string> GetJobTitleAsync(Guid jobPostingId)
        {
            JobPosting? posting = await _jobPostingRepository.GetDetailAsync(jobPostingId);
            return posting == null ? "tin tuyển dụng" : ResolveJobTitle(posting);
        }

        // Lấy tiêu đề tiếng Việt của tin, chưa có nội dung thì dùng cụm từ chung.
        private static string ResolveJobTitle(JobPosting posting)
        {
            string rawTitle = posting.JobPostingTranslations.Count > 0
                ? JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese).Title
                : "tin tuyển dụng";

            return TruncateText(rawTitle, 120);
        }

        // Cắt chữ quá dài và thêm dấu ba chấm.
        private static string TruncateText(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "tin tuyển dụng";
            }

            string trimmed = value.Trim();
            return trimmed.Length <= maxLength
                ? trimmed
                : string.Concat(trimmed.AsSpan(0, maxLength - 1), "…");
        }

        // Tiêu đề và nội dung thông báo cho sinh viên khi hồ sơ đổi bước.
        private static (string Title, string Body) DescribeForStudent(byte statusId, string jobTitle) => statusId switch
        {
            ApplicationStatusIds.Reviewing => ("Hồ sơ đang được xem xét",
                $"Nhà tuyển dụng đã nhận hồ sơ của bạn cho vị trí \"{jobTitle}\" và đang xem xét."),
            ApplicationStatusIds.Interviewing => ("Hồ sơ của bạn đã đạt",
                $"Hồ sơ cho vị trí \"{jobTitle}\" đã đạt và sang bước Phỏng vấn. Bạn sẽ nhận khung giờ để chọn."),
            ApplicationStatusIds.Offered => ("Bạn có lời mời nhận việc",
                $"Nhà tuyển dụng mời bạn nhận việc ở vị trí \"{jobTitle}\". Hãy mở đơn để đọc lời mời và trả lời."),
            ApplicationStatusIds.Rejected => ("Hồ sơ đã dừng",
                $"Hồ sơ cho vị trí \"{jobTitle}\" không đi tiếp. Mở đơn để xem lý do từ nhà tuyển dụng."),
            _ => ("Cập nhật trạng thái hồ sơ", $"Hồ sơ cho vị trí \"{jobTitle}\" vừa được cập nhật.")
        };
    }
}