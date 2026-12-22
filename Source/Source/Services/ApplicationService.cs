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

        // Nhà tuyển dụng đổi trạng thái hồ sơ.
        public async Task ChangeStatusAsync(Guid applicationId, byte newStatusId, Guid changedByUserId, string? note)
        {
            // Rút hồ sơ là quyền của sinh viên, đi qua hàm WithdrawAsync.
            if (newStatusId == ApplicationStatusIds.Withdrawn)
            {
                throw new InvalidOperationException("Chỉ sinh viên mới được rút hồ sơ.");
            }

            Application application = await GetApplicationOrThrowAsync(applicationId);
            if (newStatusId == ApplicationStatusIds.Offered && application.CurrentStatusId != newStatusId &&
                await _interviewRepository.Query().AnyAsync(interview =>
                    interview.ApplicationId == applicationId && interview.Status == InterviewStatuses.SlotsOffered))
            {
                throw new InvalidOperationException("Ứng viên chưa chọn giờ phỏng vấn. Hãy đợi xác nhận giờ hoặc hủy lịch trước khi gửi đề nghị nhận việc.");
            }

            bool changed = await MoveToStatusAsync(application, newStatusId, changedByUserId, note);
            if (changed)
            {
                await NotifyStatusChangedToStudentSafeAsync(application, newStatusId);
            }
        }

        // Sinh viên rút hồ sơ.
        public async Task WithdrawAsync(Guid applicationId, Guid studentProfileId, Guid studentUserId)
        {
            // Bước 1: hồ sơ phải thuộc về sinh viên.
            Application application = await GetApplicationOrThrowAsync(applicationId);
            if (application.StudentProfileId != studentProfileId)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }

            // Bước 2: chuyển sang "Đã rút hồ sơ".
            bool changed = await MoveToStatusAsync(application, ApplicationStatusIds.Withdrawn, studentUserId, null);
            if (changed)
            {
                await NotifyApplicationWithdrawnSafeAsync(application);
            }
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

        // Đổi trạng thái hồ sơ và ghi lịch sử (dùng chung cho nhà tuyển dụng và sinh viên).
        // Trả về true nếu trạng thái thực sự thay đổi và đã lưu thành công.
        private async Task<bool> MoveToStatusAsync(Application application, byte newStatusId, Guid changedByUserId, string? note)
        {
            // Bước 1: hồ sơ đã ở trạng thái kết thúc (Đã tuyển / Từ chối / Đã rút) thì không đổi được nữa.
            ApplicationStatus? currentStatus = await _statusRepository.GetByIdAsync(application.CurrentStatusId);
            if (currentStatus != null && currentStatus.IsFinal)
            {
                throw new InvalidOperationException("Hồ sơ đã kết thúc, không thể đổi trạng thái.");
            }

            // Bước 2: trạng thái mới phải tồn tại và khác trạng thái hiện tại.
            ApplicationStatus? newStatus = await _statusRepository.GetByIdAsync(newStatusId);
            if (newStatus == null)
            {
                throw new ArgumentException("Trạng thái không hợp lệ.");
            }
            if (newStatusId == application.CurrentStatusId)
            {
                return false;   // không thay đổi gì
            }

            // Bước 3: ghi dòng lịch sử (từ trạng thái cũ sang trạng thái mới).
            DateTime now = DateTime.UtcNow;
            ApplicationStatusHistory history = new ApplicationStatusHistory();
            history.ApplicationId = application.Id;
            history.FromStatusId = application.CurrentStatusId;
            history.ToStatusId = newStatusId;
            history.ChangedByUserId = changedByUserId;
            history.ChangedAt = now;
            history.Note = TextHelper.TrimOrNull(note);
            await _historyRepository.AddAsync(history);

            // Bước 4: cập nhật trạng thái hiện tại của hồ sơ (bản sao của dòng lịch sử mới nhất).
            application.CurrentStatusId = newStatusId;
            application.LastStatusChangedAt = now;

            // Bước 5: lưu cả 2 thay đổi trong một transaction.
            await _applicationRepository.SaveChangesAsync();
            return true;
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

        private async Task NotifyStatusChangedToStudentSafeAsync(Application application, byte newStatusId)
        {
            try
            {
                // Khi InterviewService.CreateAsync tự chuyển trạng thái sang Interviewing kèm lịch SlotsOffered,
                // InterviewService sẽ gửi riêng thông báo interview_slots_offered để tránh bắn trùng 2 chuông.
                if (newStatusId == ApplicationStatusIds.Interviewing &&
                    await _interviewRepository.Query().AnyAsync(interview =>
                        interview.ApplicationId == application.Id &&
                        interview.Status == InterviewStatuses.SlotsOffered))
                {
                    return;
                }

                StudentProfile? student = await _studentProfileRepository.GetByIdAsync(application.StudentProfileId);
                if (student == null)
                {
                    return;
                }

                string jobTitle = await GetJobTitleAsync(application.JobPostingId);
                string statusLabel = GetStatusLabel(newStatusId);

                await _notificationService.CreateAsync(
                    student.UserId,
                    NotificationTypes.ApplicationStatusChanged,
                    "Cập nhật trạng thái hồ sơ",
                    $"Hồ sơ ứng tuyển vị trí \"{jobTitle}\" đã chuyển sang trạng thái \"{statusLabel}\".",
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

        private async Task NotifyApplicationWithdrawnSafeAsync(Application application)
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
                    "Ứng viên đã rút hồ sơ",
                    $"Một ứng viên đã rút hồ sơ khỏi vị trí \"{jobTitle}\".",
                    $"/EmployerApplications/Details/{application.Id}",
                    application.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không tạo được thông báo rút hồ sơ cho đơn {ApplicationId}.",
                    application.Id);
            }
        }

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

        private async Task<string> GetJobTitleAsync(Guid jobPostingId)
        {
            JobPosting? posting = await _jobPostingRepository.GetDetailAsync(jobPostingId);
            return posting == null ? "tin tuyển dụng" : ResolveJobTitle(posting);
        }

        private static string ResolveJobTitle(JobPosting posting)
        {
            string rawTitle = posting.JobPostingTranslations.Count > 0
                ? JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese).Title
                : "tin tuyển dụng";

            return TruncateText(rawTitle, 120);
        }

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

        private static string GetStatusLabel(byte statusId) => statusId switch
        {
            ApplicationStatusIds.Submitted => "Đã nộp",
            ApplicationStatusIds.Reviewing => "Đang xem xét",
            ApplicationStatusIds.Interviewing => "Đang phỏng vấn",
            ApplicationStatusIds.Offered => "Đề nghị nhận việc",
            ApplicationStatusIds.Hired => "Đã tuyển",
            ApplicationStatusIds.Rejected => "Từ chối",
            ApplicationStatusIds.Withdrawn => "Đã rút hồ sơ",
            _ => "Đã cập nhật"
        };
    }
}