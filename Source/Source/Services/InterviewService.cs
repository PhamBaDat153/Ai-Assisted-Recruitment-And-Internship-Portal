using Microsoft.Extensions.Logging;
using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IInterviewService.
    /// </summary>
    public class InterviewService : IInterviewService
    {
        private readonly IInterviewRepository _interviewRepository;
        private readonly IInterviewSlotRepository _slotRepository;
        private readonly IApplicationRepository _applicationRepository;
        private readonly IApplicationService _applicationService;
        private readonly IJobPostingRepository _jobPostingRepository;
        private readonly IStudentProfileRepository _studentProfileRepository;
        private readonly ICompanyRecruiterRepository _companyRecruiterRepository;
        private readonly INotificationService _notificationService;
        private readonly ILogger<InterviewService> _logger;

        public InterviewService(
            IInterviewRepository interviewRepository,
            IInterviewSlotRepository slotRepository,
            IApplicationRepository applicationRepository,
            IApplicationService applicationService,
            IJobPostingRepository jobPostingRepository,
            IStudentProfileRepository studentProfileRepository,
            ICompanyRecruiterRepository companyRecruiterRepository,
            INotificationService notificationService,
            ILogger<InterviewService> logger)
        {
            _interviewRepository = interviewRepository;
            _slotRepository = slotRepository;
            _applicationRepository = applicationRepository;
            _applicationService = applicationService;
            _jobPostingRepository = jobPostingRepository;
            _studentProfileRepository = studentProfileRepository;
            _companyRecruiterRepository = companyRecruiterRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        // Lấy các vòng phỏng vấn của hồ sơ.
        public async Task<List<Interview>> GetByApplicationAsync(Guid applicationId)
        {
            List<Interview> interviews = await _interviewRepository.GetByApplicationAsync(applicationId);
            return interviews;
        }

        public Task<List<Interview>> GetByCompanyAsync(Guid companyId) => _interviewRepository.GetByCompanyAsync(companyId);

        // Lấy một vòng phỏng vấn.
        public async Task<Interview?> GetDetailAsync(Guid interviewId)
        {
            Interview? interview = await _interviewRepository.GetDetailAsync(interviewId);
            return interview;
        }

        // Tạo vòng phỏng vấn.
        public async Task<Interview> CreateAsync(Guid applicationId, Interview interviewData, List<InterviewSlot> slots, Guid employerProfileId, Guid employerUserId)
        {
            // Bước 1: hồ sơ phải tồn tại.
            Application? application = await _applicationRepository.GetByIdAsync(applicationId);
            if (application == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }
            if (!application.CanProposeInterview)
            {
                throw new InvalidOperationException("Trạng thái hồ sơ hiện tại không cho phép tạo lịch phỏng vấn.");
            }

            // Bước 2: kiểm tra thông tin phỏng vấn và các khung giờ.
            ValidateInterview(interviewData);
            ValidateSlots(slots);

            // Bước 3: số vòng = vòng lớn nhất hiện có + 1.
            byte maxRound = await _interviewRepository.GetMaxRoundNumberAsync(applicationId);
            if ((await _interviewRepository.GetByApplicationAsync(applicationId)).Any(round => round.IsActive))
            {
                throw new InvalidOperationException("Hồ sơ đang có một vòng phỏng vấn. Hãy đổi lịch hoặc hủy vòng hiện tại.");
            }
            if (maxRound == byte.MaxValue)
            {
                throw new InvalidOperationException("Đã đạt số vòng phỏng vấn tối đa.");
            }
            byte nextRound = (byte)(maxRound + 1);

            // Bước 4: tạo vòng phỏng vấn ở trạng thái "Đã đề xuất giờ". Tự sinh Id để khung giờ tham chiếu được.
            Interview newInterview = new Interview();
            newInterview.Id = Guid.CreateVersion7();
            newInterview.ApplicationId = applicationId;
            newInterview.RoundNumber = nextRound;
            newInterview.Title = interviewData.Title.Trim();
            newInterview.Mode = interviewData.Mode;
            newInterview.MeetingUrl = TextHelper.TrimOrNull(interviewData.MeetingUrl);
            newInterview.Location = TextHelper.TrimOrNull(interviewData.Location);
            newInterview.DurationMinutes = interviewData.DurationMinutes;
            newInterview.Status = InterviewStatuses.SlotsOffered;
            newInterview.CreatedByEmployerProfileId = employerProfileId;
            await _interviewRepository.AddAsync(newInterview);

            // Bước 5: thêm từng khung giờ đề xuất.
            foreach (InterviewSlot slot in slots)
            {
                InterviewSlot newSlot = new InterviewSlot();
                newSlot.InterviewId = newInterview.Id;
                newSlot.StartAt = slot.StartAt;
                newSlot.EndAt = slot.EndAt;
                newSlot.IsBooked = false;
                await _slotRepository.AddAsync(newSlot);
            }

            // Các repository dùng cùng DbContext. Một lần lưu ghi cả vòng, khung giờ và lịch sử hồ sơ.
            if (application.CurrentStatusId != ApplicationStatusIds.Interviewing)
            {
                await _applicationService.ChangeStatusAsync(applicationId, ApplicationStatusIds.Interviewing, employerUserId, "Đã mời phỏng vấn.");
            }
            else
            {
                await _interviewRepository.SaveChangesAsync();
            }

            // Bước 6: báo cho sinh viên có khung giờ phỏng vấn mới.
            await NotifyStudentSafeAsync(
                application,
                newInterview.Id,
                NotificationTypes.InterviewSlotsOffered,
                "Thư mời phỏng vấn mới",
                jobTitle => $"Nhà tuyển dụng đã mời bạn phỏng vấn vòng {newInterview.RoundNumber} cho vị trí \"{jobTitle}\" với {slots.Count} khung giờ đề xuất. Vui lòng chọn giờ phù hợp.");

            return newInterview;
        }

        // Sinh viên chọn khung giờ.
        public async Task SelectSlotAsync(Guid interviewId, Guid slotId, Guid studentProfileId, string? version)
        {
            // Bước 1: tìm vòng phỏng vấn (kèm hồ sơ và các khung giờ).
            Interview interview = await GetInterviewOrThrowAsync(interviewId);

            // Bước 2: chỉ sinh viên của hồ sơ này mới được chọn giờ.
            if (interview.Application.StudentProfileId != studentProfileId)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền với buổi phỏng vấn này.");
            }
            ValidateVersion(interview, version);

            // Bước 3: chỉ chọn được khi đang ở trạng thái "Đã đề xuất giờ".
            if (interview.Status != InterviewStatuses.SlotsOffered || !interview.Application.CanUseExistingInterview)
            {
                throw new InvalidOperationException("Buổi phỏng vấn này không còn cho chọn giờ.");
            }

            // Bước 4: tìm khung giờ trong danh sách khung giờ của vòng này.
            InterviewSlot? selectedSlot = null;
            foreach (InterviewSlot slot in interview.InterviewSlots)
            {
                if (slot.Id == slotId)
                {
                    selectedSlot = slot;
                }
            }
            if (selectedSlot == null)
            {
                throw new KeyNotFoundException("Không tìm thấy khung giờ.");
            }
            if (selectedSlot.IsBooked || selectedSlot.StartAt <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("Khung giờ này không còn khả dụng.");
            }

            // Bước 5: đặt khung giờ và chuyển sang "Đã lên lịch".
            selectedSlot.IsBooked = true;
            interview.SelectedSlotId = selectedSlot.Id;
            interview.Status = InterviewStatuses.Scheduled;
            interview.UpdatedAt = DateTime.UtcNow;

            await _interviewRepository.SaveChangesAsync();

            // Bước 6: báo cho tất cả nhà tuyển dụng Active của công ty (giờ Việt Nam UTC+7).
            await NotifySlotSelectedSafeAsync(interview, selectedSlot);
        }

        public async Task RescheduleAsync(Guid interviewId, Interview interviewData, List<InterviewSlot> slots, string? version)
        {
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            ValidateVersion(interview, version);
            EnsureUpcoming(interview);
            if (!interview.Application.CanUseExistingInterview)
            {
                throw new InvalidOperationException("Trạng thái hồ sơ hiện tại không cho phép đổi lịch.");
            }

            ValidateInterview(interviewData);
            ValidateSlots(slots);

            interview.SelectedSlot = null;
            interview.SelectedSlotId = null;
            interview.Status = InterviewStatuses.SlotsOffered;
            interview.Title = interviewData.Title.Trim();
            interview.Mode = interviewData.Mode;
            interview.MeetingUrl = TextHelper.TrimOrNull(interviewData.MeetingUrl);
            interview.Location = TextHelper.TrimOrNull(interviewData.Location);
            interview.DurationMinutes = interviewData.DurationMinutes;
            interview.UpdatedAt = DateTime.UtcNow;

            // Tái dùng những giờ bắt đầu còn giữ để không đụng khóa duy nhất (vòng, giờ bắt đầu).
            Dictionary<DateTime, InterviewSlot> proposed = slots.ToDictionary(slot => slot.StartAt);
            foreach (InterviewSlot existing in interview.InterviewSlots.ToList())
            {
                if (proposed.Remove(existing.StartAt, out InterviewSlot? replacement))
                {
                    existing.EndAt = replacement.EndAt;
                    existing.IsBooked = false;
                }
                else
                {
                    _slotRepository.Remove(existing);
                }
            }

            foreach (InterviewSlot slot in proposed.Values)
            {
                slot.InterviewId = interview.Id;
                await _slotRepository.AddAsync(slot);
            }

            await _interviewRepository.SaveChangesAsync();

            await NotifyStudentSafeAsync(
                interview.Application,
                interview.Id,
                NotificationTypes.InterviewRescheduled,
                "Lịch phỏng vấn đã được thay đổi",
                jobTitle => $"Nhà tuyển dụng đã đổi lịch phỏng vấn vòng {interview.RoundNumber} cho vị trí \"{jobTitle}\" và đề xuất {slots.Count} khung giờ mới. Vui lòng chọn lại lịch.");
        }

        // Hủy vòng phỏng vấn.
        public async Task CancelAsync(Guid interviewId, string? version)
        {
            // Bước 1: chỉ hủy được khi chưa diễn ra.
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            ValidateVersion(interview, version);
            EnsureUpcoming(interview);

            // Bước 2: trả lại khung giờ đã đặt (nếu có) và đổi trạng thái.
            if (interview.SelectedSlot != null)
            {
                interview.SelectedSlot.IsBooked = false;
            }
            interview.Status = InterviewStatuses.Cancelled;
            interview.UpdatedAt = DateTime.UtcNow;

            await _interviewRepository.SaveChangesAsync();

            await NotifyStudentSafeAsync(
                interview.Application,
                interview.Id,
                NotificationTypes.InterviewCancelled,
                "Lịch phỏng vấn đã bị hủy",
                jobTitle => $"Buổi phỏng vấn vòng {interview.RoundNumber} cho vị trí \"{jobTitle}\" đã bị hủy. Vui lòng kiểm tra chi tiết hồ sơ.");
        }

        // Ghi kết quả phỏng vấn.
        public async Task CompleteAsync(Guid interviewId, byte outcome, string? feedback)
        {
            // Bước 1: kết quả phải là Đạt (1), Không đạt (2) hoặc Chờ (3).
            if (outcome < 1 || outcome > 3)
            {
                throw new ArgumentException("Kết quả phỏng vấn không hợp lệ.");
            }

            // Bước 2: chỉ ghi kết quả cho buổi đã lên lịch.
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            if (interview.Status != InterviewStatuses.Scheduled)
            {
                throw new InvalidOperationException("Chỉ ghi kết quả cho buổi phỏng vấn đã lên lịch.");
            }

            // Bước 3: lưu kết quả.
            interview.Status = InterviewStatuses.Completed;
            interview.Outcome = outcome;
            interview.Feedback = TextHelper.TrimOrNull(feedback);
            interview.UpdatedAt = DateTime.UtcNow;

            await _interviewRepository.SaveChangesAsync();

            await NotifyStudentSafeAsync(
                interview.Application,
                interview.Id,
                NotificationTypes.InterviewCompleted,
                "Đã cập nhật kết quả phỏng vấn",
                jobTitle => $"Nhà tuyển dụng đã cập nhật kết quả phỏng vấn vòng {interview.RoundNumber} cho vị trí \"{jobTitle}\". Vui lòng mở chi tiết hồ sơ để xem.");
        }

        // Ghi nhận vắng mặt.
        public async Task MarkNoShowAsync(Guid interviewId)
        {
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            if (interview.Status != InterviewStatuses.Scheduled)
            {
                throw new InvalidOperationException("Chỉ ghi nhận vắng mặt cho buổi phỏng vấn đã lên lịch.");
            }

            interview.Status = InterviewStatuses.NoShow;
            interview.UpdatedAt = DateTime.UtcNow;
            await _interviewRepository.SaveChangesAsync();

            await NotifyStudentSafeAsync(
                interview.Application,
                interview.Id,
                NotificationTypes.InterviewNoShow,
                "Ghi nhận vắng mặt phỏng vấn",
                jobTitle => $"Buổi phỏng vấn vòng {interview.RoundNumber} cho vị trí \"{jobTitle}\" đã được ghi nhận vắng mặt. Nếu cần sắp xếp lại, vui lòng liên hệ nhà tuyển dụng.");
        }

        // ===== Các hàm gửi thông báo an toàn (không làm hỏng nghiệp vụ chính) =====

        private async Task NotifyStudentSafeAsync(
            Application application,
            Guid interviewId,
            string type,
            string title,
            Func<string, string> bodyFactory)
        {
            try
            {
                StudentProfile? student = await _studentProfileRepository.GetByIdAsync(application.StudentProfileId);
                if (student == null)
                {
                    return;
                }

                JobPosting? posting = await _jobPostingRepository.GetDetailAsync(application.JobPostingId);
                string jobTitle = posting == null ? "tin tuyển dụng" : ResolveJobTitle(posting);

                await _notificationService.CreateAsync(
                    student.UserId,
                    type,
                    title,
                    bodyFactory(jobTitle),
                    $"/StudentApplications/Details/{application.Id}#interviews",
                    NotificationEntityTypes.Interview,
                    interviewId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không tạo được thông báo phỏng vấn {NotificationType} cho vòng {InterviewId}.",
                    type,
                    interviewId);
            }
        }

        private async Task NotifySlotSelectedSafeAsync(Interview interview, InterviewSlot selectedSlot)
        {
            try
            {
                JobPosting? posting = await _jobPostingRepository.GetDetailAsync(interview.Application.JobPostingId);
                if (posting == null)
                {
                    return;
                }

                string jobTitle = ResolveJobTitle(posting);
                string startAtVietnam = VietnamTime.FromUtc(selectedSlot.StartAt).ToString("HH:mm dd/MM/yyyy");

                List<CompanyRecruiter> recruiters = await _companyRecruiterRepository.GetByCompanyAsync(
                    posting.CompanyId,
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
                        NotificationTypes.InterviewScheduled,
                        "Ứng viên đã chọn giờ phỏng vấn",
                        $"Ứng viên đã xác nhận lịch phỏng vấn vòng {interview.RoundNumber} cho vị trí \"{jobTitle}\" lúc {startAtVietnam}.",
                        $"/EmployerApplications/Details/{interview.ApplicationId}#interviews",
                        NotificationEntityTypes.Interview,
                        interview.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Không tạo được thông báo chọn giờ phỏng vấn cho vòng {InterviewId}.",
                    interview.Id);
            }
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

        // ===== Các hàm phụ dùng nội bộ =====

        private static void ValidateVersion(Interview interview, string? version)
        {
            if (version != Convert.ToBase64String(interview.RowVersion))
            {
                throw new InvalidOperationException("Lịch phỏng vấn đã thay đổi. Vui lòng xem lại các khung giờ mới.");
            }
        }

        private static void EnsureUpcoming(Interview interview)
        {
            if (!interview.IsActive || interview.SelectedSlot?.StartAt <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("Buổi phỏng vấn đã bắt đầu hoặc kết thúc, không thể đổi lịch hay hủy.");
            }
        }

        // Tìm vòng phỏng vấn; báo lỗi nếu không có.
        private async Task<Interview> GetInterviewOrThrowAsync(Guid interviewId)
        {
            Interview? interview = await _interviewRepository.GetDetailAsync(interviewId);
            if (interview == null)
            {
                throw new KeyNotFoundException("Không tìm thấy buổi phỏng vấn.");
            }
            return interview;
        }

        // Kiểm tra thông tin phỏng vấn theo các ràng buộc CHECK trong DB.
        private static void ValidateInterview(Interview data)
        {
            if (string.IsNullOrWhiteSpace(data.Title))
            {
                throw new ArgumentException("Tiêu đề phỏng vấn không được để trống.");
            }
            if (data.Mode < 1 || data.Mode > 3)
            {
                throw new ArgumentException("Hình thức phỏng vấn không hợp lệ.");
            }
            if (data.Mode == InterviewModes.Online && string.IsNullOrWhiteSpace(data.MeetingUrl))
            {
                throw new ArgumentException("Phỏng vấn online cần có link họp.");
            }
            if (!string.IsNullOrWhiteSpace(data.MeetingUrl) &&
                (!Uri.TryCreate(data.MeetingUrl, UriKind.Absolute, out Uri? meetingUrl) ||
                 meetingUrl.Scheme is not ("http" or "https") || string.IsNullOrWhiteSpace(meetingUrl.Host)))
            {
                throw new ArgumentException("Link họp phải là một địa chỉ HTTP hoặc HTTPS hợp lệ.");
            }
            if (data.Mode == InterviewModes.Onsite && string.IsNullOrWhiteSpace(data.Location))
            {
                throw new ArgumentException("Phỏng vấn trực tiếp cần có địa điểm.");
            }
            if (data.DurationMinutes <= 0)
            {
                throw new ArgumentException("Thời lượng phỏng vấn phải lớn hơn 0.");
            }
        }

        // Kiểm tra danh sách khung giờ.
        private static void ValidateSlots(List<InterviewSlot> slots)
        {
            // Phải có ít nhất một khung giờ để sinh viên chọn.
            if (slots.Count == 0)
            {
                throw new ArgumentException("Cần đề xuất ít nhất một khung giờ.");
            }

            DateTime now = DateTime.UtcNow;
            HashSet<DateTime> startTimes = new HashSet<DateTime>();
            foreach (InterviewSlot slot in slots)
            {
                // Giờ kết thúc phải sau giờ bắt đầu.
                if (slot.EndAt <= slot.StartAt)
                {
                    throw new ArgumentException("Giờ kết thúc phải sau giờ bắt đầu.");
                }

                // Không đề xuất giờ trong quá khứ.
                if (slot.StartAt <= now)
                {
                    throw new ArgumentException("Không thể đề xuất khung giờ trong quá khứ.");
                }

                // Hai khung giờ không được trùng giờ bắt đầu (DB có UNIQUE InterviewId + StartAt).
                // HashSet.Add trả về false nếu giá trị đã có.
                bool isNewStartTime = startTimes.Add(slot.StartAt);
                if (!isNewStartTime)
                {
                    throw new ArgumentException("Có hai khung giờ trùng thời điểm bắt đầu.");
                }
            }
        }
    }
}