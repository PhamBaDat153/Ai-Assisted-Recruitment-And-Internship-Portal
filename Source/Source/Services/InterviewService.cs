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

        // Lấy mọi vòng phỏng vấn của công ty cho trang Lịch phỏng vấn.
        public Task<List<Interview>> GetByCompanyAsync(Guid companyId) => _interviewRepository.GetByCompanyAsync(companyId);

        // Lấy một vòng phỏng vấn.
        public async Task<Interview?> GetDetailAsync(Guid interviewId)
        {
            Interview? interview = await _interviewRepository.GetDetailAsync(interviewId);
            return interview;
        }

        // Tạo vòng phỏng vấn.
        public async Task<Interview> CreateAsync(Guid applicationId, Interview interviewData, List<InterviewSlot> slots, Guid employerProfileId)
        {
            // Bước 1: hồ sơ phải tồn tại.
            Application? application = await _applicationRepository.GetByIdAsync(applicationId);
            if (application == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }
            EnsureInterviewStep(application);

            // Bước 2: kiểm tra thông tin phỏng vấn và các khung giờ.
            ValidateInterview(interviewData);
            ValidateSlots(slots);

            // Bước 3: số vòng = vòng lớn nhất hiện có + 1.
            byte maxRound = await _interviewRepository.GetMaxRoundNumberAsync(applicationId);
            List<Interview> rounds = await _interviewRepository.GetByApplicationAsync(applicationId);
            if (!RecruitmentFlow.CanInvite(RecruitmentFlow.GetStage(application.CurrentStatusId, rounds, DateTime.UtcNow)))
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

            // Ghi lại cả dòng hồ sơ để RowVersion của nó đổi: nếu hồ sơ vừa sang bước khác hoặc vừa dừng thì báo lỗi,
            // không để lại vòng phỏng vấn trên hồ sơ đã kết thúc.
            _applicationRepository.Update(application);
            await _interviewRepository.SaveChangesAsync();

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
            EnsureInterviewStep(interview.Application);
            if (interview.Status != InterviewStatuses.SlotsOffered)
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

        // Đổi lịch. Cách chạy: kiểm tra bước, phiên bản và chưa diễn ra -> bỏ giờ đã chọn -> thay khung giờ
        // -> đưa vòng về "Chờ chọn giờ" -> báo sinh viên chọn lại.
        public async Task RescheduleAsync(Guid interviewId, Interview interviewData, List<InterviewSlot> slots, string? version)
        {
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            ValidateVersion(interview, version);
            EnsureInterviewStep(interview.Application);
            EnsureUpcoming(interview);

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
            EnsureInterviewStep(interview.Application);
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
        public async Task RecordResultAsync(Guid interviewId, byte outcome, string? feedback, string? reason, Guid employerUserId, string? version)
        {
            // Bước 1: kết quả phải là Đạt hoặc Không đạt; Không đạt cần lý do gửi ứng viên.
            if (outcome is not (InterviewOutcomes.Pass or InterviewOutcomes.Fail))
            {
                throw new ArgumentException("Kết quả phỏng vấn không hợp lệ.");
            }
            if (outcome == InterviewOutcomes.Fail && string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Hãy ghi lý do gửi ứng viên khi kết quả là Không đạt.");
            }

            // Bước 2: chỉ ghi kết quả cho buổi đã lên lịch và đã tới giờ.
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            ValidateVersion(interview, version);
            EnsureCanRecordResult(interview);

            // Bước 3: lưu kết quả.
            interview.Status = InterviewStatuses.Completed;
            interview.Outcome = outcome;
            interview.Feedback = TextHelper.TrimOrNull(feedback);
            interview.UpdatedAt = DateTime.UtcNow;

            // Không đạt: dừng hồ sơ ngay. Các repository dùng cùng DbContext nên kết quả và trạng thái hồ sơ
            // được lưu trong một lần; sinh viên chỉ nhận một thông báo (kèm lý do).
            if (outcome == InterviewOutcomes.Fail)
            {
                await _applicationService.RejectAsync(interview.ApplicationId, ApplicationStatusIds.Interviewing, employerUserId, reason);
                return;
            }

            await _interviewRepository.SaveChangesAsync();

            await NotifyStudentSafeAsync(
                interview.Application,
                interview.Id,
                NotificationTypes.InterviewCompleted,
                "Bạn đã đạt vòng phỏng vấn",
                jobTitle => $"Bạn đã đạt vòng {interview.RoundNumber} cho vị trí \"{jobTitle}\". Nhà tuyển dụng sẽ gửi lời mời nhận việc hoặc mời thêm vòng tiếp theo.");
        }

        // Ghi nhận vắng mặt.
        public async Task MarkNoShowAsync(Guid interviewId, string? feedback, string? version)
        {
            Interview interview = await GetInterviewOrThrowAsync(interviewId);
            ValidateVersion(interview, version);
            EnsureCanRecordResult(interview);

            interview.Status = InterviewStatuses.NoShow;
            interview.Feedback = TextHelper.TrimOrNull(feedback);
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

        // Tạo thông báo cho sinh viên; lỗi chỉ ghi log để không làm hỏng thao tác phỏng vấn.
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

        // Báo cho mọi nhà tuyển dụng đang hoạt động của công ty rằng ứng viên đã chọn giờ; lỗi chỉ ghi log.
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

        // Lấy tiêu đề tiếng Việt của tin để đưa vào thông báo.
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

        // ===== Các hàm phụ dùng nội bộ =====

        private static void ValidateVersion(Interview interview, string? version)
        {
            if (version != Convert.ToBase64String(interview.RowVersion))
            {
                throw new InvalidOperationException("Lịch phỏng vấn đã thay đổi. Vui lòng xem lại các khung giờ mới.");
            }
        }

        // Mọi thao tác phỏng vấn chỉ có trong bước Phỏng vấn của quy trình.
        private static void EnsureInterviewStep(Application application)
        {
            if (!application.IsInterviewing)
            {
                throw new InvalidOperationException(RecruitmentFlow.IsOpen(application.CurrentStatusId)
                    ? $"Hồ sơ đang ở bước {RecruitmentFlow.StepName(application.CurrentStatusId)}. Lịch phỏng vấn chỉ thao tác được ở bước Phỏng vấn."
                    : "Hồ sơ đã kết thúc, không thể thay đổi lịch phỏng vấn.");
            }
        }

        // Chỉ ghi kết quả khi hồ sơ ở bước Phỏng vấn, vòng đã chốt giờ và đã tới giờ bắt đầu.
        private static void EnsureCanRecordResult(Interview interview)
        {
            EnsureInterviewStep(interview.Application);
            if (interview.Status != InterviewStatuses.Scheduled)
            {
                throw new InvalidOperationException("Chỉ ghi kết quả cho buổi phỏng vấn đã chốt giờ.");
            }
            if (!RecruitmentFlow.HasStarted(interview, DateTime.UtcNow))
            {
                throw new InvalidOperationException("Buổi phỏng vấn chưa bắt đầu, chưa thể ghi kết quả.");
            }
        }

        // Chỉ đổi / hủy được vòng còn hiệu lực và chưa tới giờ.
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
        // Sai điều kiện nào thì ném ArgumentException với câu báo lỗi tương ứng.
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