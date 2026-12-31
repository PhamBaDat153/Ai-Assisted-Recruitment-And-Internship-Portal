using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IJobPostingService.
    /// </summary>
    public class JobPostingService : IJobPostingService
    {
        private readonly IJobPostingRepository _jobPostingRepository;
        private readonly IJobPostingTranslationRepository _translationRepository;
        private readonly IJobPostingSkillRepository _postingSkillRepository;
        private readonly IJobPostingReviewRepository _reviewRepository;
        private readonly ICompanyRepository _companyRepository;
        private readonly ICompanyRecruiterRepository _recruiterRepository;
        private readonly ISkillRepository _skillRepository;
        private readonly IRecruitmentTagRepository _tagRepository;
        private readonly IRecruitmentTagService _tagService;

        public JobPostingService(
            IJobPostingRepository jobPostingRepository,
            IJobPostingTranslationRepository translationRepository,
            IJobPostingSkillRepository postingSkillRepository,
            IJobPostingReviewRepository reviewRepository,
            ICompanyRepository companyRepository,
            ICompanyRecruiterRepository recruiterRepository,
            ISkillRepository skillRepository,
            IRecruitmentTagRepository tagRepository,
            IRecruitmentTagService tagService)
        {
            _tagRepository = tagRepository;
            _tagService = tagService;
            _jobPostingRepository = jobPostingRepository;
            _translationRepository = translationRepository;
            _postingSkillRepository = postingSkillRepository;
            _reviewRepository = reviewRepository;
            _companyRepository = companyRepository;
            _recruiterRepository = recruiterRepository;
            _skillRepository = skillRepository;
        }

        // Lấy tin đầy đủ.
        public async Task<JobPosting?> GetDetailAsync(Guid id)
        {
            JobPosting? posting = await _jobPostingRepository.GetDetailAsync(id);
            return posting;
        }

        // Tìm tin đang đăng.
        public async Task<List<JobPosting>> SearchAsync(
            string? keyword, Guid? industryId, int? provinceCode, byte? jobType, byte? workMode, int page, int pageSize,
            IReadOnlyCollection<Guid>? tagIds = null)
        {
            // Bước 1: chặn giá trị phân trang không hợp lệ.
            if (page < 1)
            {
                page = 1;
            }
            if (pageSize < 1 || pageSize > 100)
            {
                pageSize = 20;
            }

            // Bước 2: tính số dòng cần bỏ qua. Ví dụ trang 3, mỗi trang 20 tin -> bỏ qua 40 tin đầu.
            int skip = (page - 1) * pageSize;

            // Bước 3: gọi repository với ngày hôm nay để loại tin đã hết hạn.
            string? trimmedKeyword = TextHelper.TrimOrNull(keyword);
            List<JobPosting> postings = await _jobPostingRepository.SearchPublishedAsync(
                trimmedKeyword, industryId, provinceCode, jobType, workMode, Today(), skip, pageSize, tagIds);
            return postings;
        }


        // Tìm tin đang đăng có phân trang đầy đủ (kèm tổng số tin để dựng thanh phân trang).
        // Cách chạy: đưa số trang và cỡ trang về giá trị hợp lệ, cắt khoảng trắng từ khóa rồi giao cho repository tìm trong DB.
        public async Task<(List<JobPosting> Items, int TotalCount)> SearchPagedAsync(
            string? keyword,
            Guid? industryId,
            int? provinceCode,
            byte? jobType,
            byte? workMode,
            string? sortBy,
            int page,
            int pageSize,
            IReadOnlyCollection<Guid>? tagIds = null,
            CvMatchCriteria? cvMatch = null)
        {
            if (page < 1)
            {
                page = 1;
            }
            if (pageSize < 1 || pageSize > 50)
            {
                pageSize = 12;
            }

            string? trimmedKeyword = TextHelper.TrimOrNull(keyword);
            return await _jobPostingRepository.SearchPublishedPagedAsync( trimmedKeyword,  industryId,  provinceCode,
                jobType, workMode, sortBy, Today(),  page,  pageSize,  tagIds, cvMatch);
        }

        // Lấy tất cả tin của một công ty.
        public async Task<List<JobPosting>> GetByCompanyAsync(Guid companyId)
        {
            List<JobPosting> postings = await _jobPostingRepository.GetByCompanyAsync(companyId);
            return postings;
        }

        // Tìm tin cho trang quản trị.
        public Task<PagedResult<JobPosting>> SearchForAdminAsync(byte? status, string? keyword, int page, int pageSize) =>
            _jobPostingRepository.SearchForAdminAsync(status, keyword, page, pageSize);

        // Đếm tin theo trạng thái.
        public async Task<Dictionary<byte, int>> CountByStatusAsync()
        {
            Dictionary<byte, int> counts = await _jobPostingRepository.CountByStatusAsync();
            return counts;
        }

        // Lấy hàng đợi chờ kiểm duyệt.
        public Task<List<Guid>> GetPendingReviewIdsAsync() => _jobPostingRepository.GetPendingReviewIdsAsync();

        // Lấy lịch sử kiểm duyệt.
        public async Task<List<JobPostingReview>> GetReviewHistoryAsync(Guid jobPostingId)
        {
            List<JobPostingReview> reviews = await _reviewRepository.GetByJobPostingAsync(jobPostingId);
            return reviews;
        }

        // Tạo tin nháp.
        public async Task<JobPosting> CreateDraftAsync(JobPosting postingData, JobPostingTranslation vietnameseContent, Guid employerProfileId)
        {
            // Bước 1: nhà tuyển dụng phải đang là thành viên hoạt động của một công ty; tin thuộc về công ty đó.
            CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfileId);
            if (membership == null || membership.JoinStatus != RecruiterJoinStatuses.Active)
            {
                throw new InvalidOperationException("Bạn cần thuộc một công ty để đăng tin.");
            }

            // Bước 2: kiểm tra dữ liệu theo các ràng buộc của DB (loại việc, mức lương, số lượng, ...).
            ValidatePostingData(postingData);
            ValidateContent(vietnameseContent);

            // Bước 3: tạo tin ở trạng thái Nháp. Tự sinh Id để bảng nội dung tham chiếu được.
            JobPosting newPosting = new JobPosting();
            newPosting.Id = Guid.CreateVersion7();
            newPosting.CompanyId = membership.CompanyId;
            newPosting.CreatedByEmployerProfileId = employerProfileId;
            newPosting.Status = JobPostingStatuses.Draft;
            CopyEditableFields(postingData, newPosting);
            await _jobPostingRepository.AddAsync(newPosting);

            // Bước 4: thêm nội dung tiếng Việt.
            JobPostingTranslation vietnamese = new JobPostingTranslation();
            vietnamese.JobPostingId = newPosting.Id;
            vietnamese.LanguageCode = LanguageCodes.Vietnamese;
            CopyContent(vietnameseContent, vietnamese);
            await _translationRepository.AddAsync(vietnamese);

            // Bước 5: lưu cả 2 bảng trong một transaction.
            await _jobPostingRepository.SaveChangesAsync();
            return newPosting;
        }

        // Sửa thông tin chung của tin.
        public async Task UpdateAsync(Guid jobPostingId, JobPosting postingData, Guid employerProfileId)
        {
            // Bước 1: tìm tin, kiểm tra quyền và trạng thái cho phép sửa.
            JobPosting posting = await GetEditablePostingAsync(jobPostingId, employerProfileId);

            // Bước 2: kiểm tra dữ liệu mới.
            ValidatePostingData(postingData);

            // Bước 3: chép dữ liệu mới và lưu.
            CopyEditableFields(postingData, posting);
            posting.UpdatedAt = DateTime.UtcNow;
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Thêm hoặc sửa nội dung theo ngôn ngữ.
        public async Task SaveTranslationAsync(Guid jobPostingId, JobPostingTranslation content, Guid employerProfileId)
        {
            // Bước 1: chỉ hỗ trợ "vi" và "en".
            string languageCode = content.LanguageCode.Trim().ToLowerInvariant();
            if (languageCode != LanguageCodes.Vietnamese && languageCode != LanguageCodes.English)
            {
                throw new ArgumentException("Ngôn ngữ chỉ có thể là 'vi' hoặc 'en'.");
            }
            ValidateContent(content);

            // Bước 2: tìm tin, kiểm tra quyền và trạng thái.
            JobPosting posting = await GetEditablePostingAsync(jobPostingId, employerProfileId);

            // Bước 3: đã có nội dung ngôn ngữ này thì sửa, chưa có thì thêm mới.
            JobPostingTranslation? existing = await _translationRepository.GetAsync(jobPostingId, languageCode);
            if (existing != null)
            {
                CopyContent(content, existing);
            }
            else
            {
                JobPostingTranslation newTranslation = new JobPostingTranslation();
                newTranslation.JobPostingId = jobPostingId;
                newTranslation.LanguageCode = languageCode;
                CopyContent(content, newTranslation);
                await _translationRepository.AddAsync(newTranslation);
            }

            // Bước 4: ghi thời điểm sửa tin và lưu.
            posting.UpdatedAt = DateTime.UtcNow;
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Thêm hoặc sửa kỹ năng yêu cầu.
        public async Task SetSkillAsync(Guid jobPostingId, Guid skillId, bool isRequired, byte? minProficiencyLevel, Guid employerProfileId)
        {
            // Bước 1: mức thành thạo (nếu có) phải từ 1 đến 5.
            if (minProficiencyLevel != null && (minProficiencyLevel < 1 || minProficiencyLevel > 5))
            {
                throw new ArgumentException("Mức thành thạo phải từ 1 đến 5.");
            }

            // Bước 2: tìm tin, kiểm tra quyền và trạng thái.
            await GetEditablePostingAsync(jobPostingId, employerProfileId);

            // Bước 3: kỹ năng phải tồn tại và đang hoạt động.
            Skill? skill = await _skillRepository.GetByIdAsync(skillId);
            if (skill == null || !skill.IsActive)
            {
                throw new KeyNotFoundException("Không tìm thấy kỹ năng.");
            }

            // Bước 4: đã có thì sửa, chưa có thì thêm.
            JobPostingSkill? existing = await _postingSkillRepository.GetAsync(jobPostingId, skillId);
            if (existing != null)
            {
                existing.IsRequired = isRequired;
                existing.MinProficiencyLevel = minProficiencyLevel;
            }
            else
            {
                JobPostingSkill newPostingSkill = new JobPostingSkill();
                newPostingSkill.JobPostingId = jobPostingId;
                newPostingSkill.SkillId = skillId;
                newPostingSkill.IsRequired = isRequired;
                newPostingSkill.MinProficiencyLevel = minProficiencyLevel;
                await _postingSkillRepository.AddAsync(newPostingSkill);
            }

            await _postingSkillRepository.SaveChangesAsync();
        }

        // Gắn tag tuyển dụng cho tin (thay toàn bộ tag cũ, tối đa 5). Tin có tag chỉ nhận CV có tag trùng.
        public async Task SetTagsAsync(Guid jobPostingId, IEnumerable<Guid>? tagIds, Guid employerProfileId)
        {
            // Bước 1: tìm tin, kiểm tra quyền và trạng thái (giống sửa kỹ năng).
            await GetEditablePostingAsync(jobPostingId, employerProfileId);

            // Bước 2: kiểm tra tag rồi thay.
            List<Guid> validTagIds = await _tagService.ValidateSelectionAsync(tagIds);
            await _tagRepository.ReplaceJobPostingTagsAsync(jobPostingId, validTagIds);
            await _tagRepository.SaveChangesAsync();
        }

        // Bỏ kỹ năng khỏi tin.
        public async Task RemoveSkillAsync(Guid jobPostingId, Guid skillId, Guid employerProfileId)
        {
            await GetEditablePostingAsync(jobPostingId, employerProfileId);

            JobPostingSkill? postingSkill = await _postingSkillRepository.GetAsync(jobPostingId, skillId);
            if (postingSkill == null)
            {
                return;   // không có thì coi như đã bỏ
            }

            _postingSkillRepository.Remove(postingSkill);
            await _postingSkillRepository.SaveChangesAsync();
        }

        // Gửi tin đi kiểm duyệt.
        public async Task SubmitForReviewAsync(Guid jobPostingId, Guid employerProfileId)
        {
            // Bước 1: tìm tin, kiểm tra quyền và trạng thái (nháp hoặc bị từ chối).
            JobPosting posting = await GetEditablePostingAsync(jobPostingId, employerProfileId);

            // Bước 2: công ty phải đã được xác minh.
            Company? company = await _companyRepository.GetByIdAsync(posting.CompanyId);
            if (company == null || company.VerificationStatus != CompanyVerificationStatuses.Approved)
            {
                throw new InvalidOperationException("Công ty cần được xác minh trước khi đăng tin.");
            }

            // Bước 3: bắt buộc có nội dung tiếng Việt.
            JobPostingTranslation? vietnamese = await _translationRepository.GetAsync(jobPostingId, LanguageCodes.Vietnamese);
            if (vietnamese == null)
            {
                throw new InvalidOperationException("Tin tuyển dụng cần có nội dung tiếng Việt.");
            }

            // Bước 4: hạn nộp hồ sơ không được ở quá khứ.
            if (posting.ApplicationDeadline < Today())
            {
                throw new InvalidOperationException("Hạn nộp hồ sơ đã qua, vui lòng cập nhật.");
            }

            // Bước 5: chuyển sang chờ duyệt, ghi một dòng "Đã gửi" vào lịch sử kiểm duyệt.
            posting.Status = JobPostingStatuses.PendingReview;
            posting.UpdatedAt = DateTime.UtcNow;
            await AddReviewRecordAsync(jobPostingId, JobPostingReviewDecisions.Submitted, null, null);
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Duyệt tin.
        public async Task ApproveAsync(Guid jobPostingId, Guid adminUserId)
        {
            // Bước 1: chỉ duyệt được tin đang chờ.
            JobPosting posting = await GetPostingOrThrowAsync(jobPostingId);
            if (posting.Status != JobPostingStatuses.PendingReview)
            {
                throw new InvalidOperationException("Tin không ở trạng thái chờ duyệt.");
            }

            Company? company = await _companyRepository.GetByIdAsync(posting.CompanyId);
            if (company is null || company.VerificationStatus != CompanyVerificationStatuses.Approved)
                throw new InvalidOperationException("Cần xác minh công ty trước khi duyệt tin.");
            if (posting.ApplicationDeadline < Today())
                throw new InvalidOperationException("Hạn nộp hồ sơ đã qua. Nhà tuyển dụng cần cập nhật hạn nộp trước khi gửi lại tin.");

            // Bước 2: đăng tin, ghi thời điểm đăng và lịch sử kiểm duyệt.
            DateTime now = DateTime.UtcNow;
            posting.Status = JobPostingStatuses.Published;
            posting.PublishedAt = now;
            posting.UpdatedAt = now;
            await AddReviewRecordAsync(jobPostingId, JobPostingReviewDecisions.Approved, adminUserId, null);
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Từ chối tin.
        public async Task RejectAsync(Guid jobPostingId, Guid adminUserId, string reason)
        {
            // Bước 1: DB bắt buộc có lý do khi từ chối.
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            {
                throw new ArgumentException("Nhập lý do từ chối từ 1 đến 1.000 ký tự.");
            }

            // Bước 2: chỉ từ chối được tin đang chờ.
            JobPosting posting = await GetPostingOrThrowAsync(jobPostingId);
            if (posting.Status != JobPostingStatuses.PendingReview)
            {
                throw new InvalidOperationException("Tin không ở trạng thái chờ duyệt.");
            }

            // Bước 3: đổi trạng thái, ghi lịch sử, lưu.
            posting.Status = JobPostingStatuses.Rejected;
            posting.UpdatedAt = DateTime.UtcNow;
            await AddReviewRecordAsync(jobPostingId, JobPostingReviewDecisions.Rejected, adminUserId, reason.Trim());
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Nhà tuyển dụng đóng tin.
        public async Task CloseAsync(Guid jobPostingId, Guid employerProfileId)
        {
            // Bước 1: tìm tin và kiểm tra quyền.
            JobPosting posting = await GetPostingOrThrowAsync(jobPostingId);
            await EnsureCompanyMemberAsync(posting.CompanyId, employerProfileId);

            // Bước 2: chỉ đóng được tin đang đăng.
            if (posting.Status != JobPostingStatuses.Published)
            {
                throw new InvalidOperationException("Chỉ đóng được tin đang đăng.");
            }

            // Bước 3: đóng tin với lý do "đóng thủ công" (DB bắt buộc có lý do khi đóng).
            DateTime now = DateTime.UtcNow;
            posting.Status = JobPostingStatuses.Closed;
            posting.ClosedReason = JobPostingClosedReasons.Manual;
            posting.ClosedAt = now;
            posting.UpdatedAt = now;
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Đóng tự động các tin quá hạn.
        public async Task<int> CloseExpiredAsync()
        {
            // Bước 1: lấy các tin đang đăng đã quá hạn nộp.
            List<JobPosting> expiredPostings = await _jobPostingRepository.GetPublishedPastDeadlineAsync(Today());

            // Bước 2: chuyển từng tin sang "Hết hạn".
            DateTime now = DateTime.UtcNow;
            foreach (JobPosting posting in expiredPostings)
            {
                posting.Status = JobPostingStatuses.Expired;
                posting.ClosedReason = JobPostingClosedReasons.DeadlinePassed;
                posting.ClosedAt = now;
                posting.UpdatedAt = now;
            }

            // Bước 3: lưu một lần cho tất cả.
            await _jobPostingRepository.SaveChangesAsync();
            return expiredPostings.Count;
        }

        // Tăng lượt xem.
        public async Task IncreaseViewCountAsync(Guid jobPostingId)
        {
            JobPosting? posting = await _jobPostingRepository.GetByIdAsync(jobPostingId);
            if (posting == null)
            {
                return;
            }

            posting.ViewCount = posting.ViewCount + 1;
            await _jobPostingRepository.SaveChangesAsync();
        }

        // Xóa mềm tin.
        public async Task DeleteAsync(Guid jobPostingId, Guid employerProfileId)
        {
            JobPosting posting = await GetPostingOrThrowAsync(jobPostingId);
            await EnsureCompanyMemberAsync(posting.CompanyId, employerProfileId);

            posting.DeletedAt = DateTime.UtcNow;
            await _jobPostingRepository.SaveChangesAsync();
        }

        // ===== Các hàm phụ dùng nội bộ =====

        // Ngày hôm nay (theo giờ UTC) dạng DateOnly, để so với hạn nộp.
        private static DateOnly Today()
        {
            return DateOnly.FromDateTime(DateTime.UtcNow);
        }

        // Tìm tin; báo lỗi nếu không có.
        private async Task<JobPosting> GetPostingOrThrowAsync(Guid jobPostingId)
        {
            JobPosting? posting = await _jobPostingRepository.GetByIdAsync(jobPostingId);
            if (posting == null)
            {
                throw new KeyNotFoundException("Không tìm thấy tin tuyển dụng.");
            }
            return posting;
        }

        // Tìm tin và kiểm tra: người sửa thuộc công ty của tin, tin đang ở trạng thái được sửa (nháp / bị từ chối).
        private async Task<JobPosting> GetEditablePostingAsync(Guid jobPostingId, Guid employerProfileId)
        {
            JobPosting posting = await GetPostingOrThrowAsync(jobPostingId);
            await EnsureCompanyMemberAsync(posting.CompanyId, employerProfileId);

            bool isEditable = posting.Status == JobPostingStatuses.Draft || posting.Status == JobPostingStatuses.Rejected;
            if (!isEditable)
            {
                throw new InvalidOperationException("Chỉ sửa được tin đang là nháp hoặc bị từ chối.");
            }
            return posting;
        }

        // Kiểm tra nhà tuyển dụng đang là thành viên hoạt động của công ty; báo lỗi nếu không.
        private async Task EnsureCompanyMemberAsync(Guid companyId, Guid employerProfileId)
        {
            CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfileId);
            bool isActiveMember = membership != null
                && membership.CompanyId == companyId
                && membership.JoinStatus == RecruiterJoinStatuses.Active;
            if (!isActiveMember)
            {
                throw new UnauthorizedAccessException("Bạn không phải thành viên của công ty sở hữu tin này.");
            }
        }

        // Thêm một dòng vào lịch sử kiểm duyệt (chưa lưu).
        private async Task AddReviewRecordAsync(Guid jobPostingId, byte decision, Guid? adminUserId, string? reason)
        {
            JobPostingReview review = new JobPostingReview();
            review.JobPostingId = jobPostingId;
            review.Decision = decision;
            review.Reason = reason;
            if (adminUserId != null)
            {
                review.ReviewedByUserId = adminUserId;
                review.ReviewedAt = DateTime.UtcNow;
            }
            await _reviewRepository.AddAsync(review);
        }

        // Kiểm tra thông tin chung của tin theo các ràng buộc CHECK trong DB.
        // Kiểm tra lần lượt từng trường, sai thì ném ArgumentException để form hiện lỗi.
        private static void ValidatePostingData(JobPosting data)
        {
            if (data.JobType < 1 || data.JobType > 3)
            {
                throw new ArgumentException("Loại công việc không hợp lệ.");
            }
            if (data.WorkMode < 1 || data.WorkMode > 3)
            {
                throw new ArgumentException("Hình thức làm việc không hợp lệ.");
            }
            if (data.ExperienceLevel < 1 || data.ExperienceLevel > 4)
            {
                throw new ArgumentException("Cấp độ kinh nghiệm không hợp lệ.");
            }
            if (data.SalaryPeriod != null && (data.SalaryPeriod < 1 || data.SalaryPeriod > 3))
            {
                throw new ArgumentException("Kỳ trả lương không hợp lệ.");
            }
            if (data.SalaryMin != null && data.SalaryMin < 0)
            {
                throw new ArgumentException("Lương tối thiểu không được âm.");
            }
            if (data.SalaryMin != null && data.SalaryMax != null && data.SalaryMax < data.SalaryMin)
            {
                throw new ArgumentException("Lương tối đa phải lớn hơn hoặc bằng lương tối thiểu.");
            }
            if (!data.IsSalaryNegotiable && data.SalaryMin == null)
            {
                throw new ArgumentException("Vui lòng nhập mức lương hoặc chọn 'Thỏa thuận'.");
            }
            if (data.Headcount < 1)
            {
                throw new ArgumentException("Số lượng tuyển phải từ 1 trở lên.");
            }
            if (data.MinAiMatchScore != null && (data.MinAiMatchScore < 1 || data.MinAiMatchScore > 100))
            {
                throw new ArgumentException("Mức phù hợp AI tối thiểu phải từ 1 đến 100%.");
            }
        }

        // Kiểm tra nội dung tin không bỏ trống các phần bắt buộc.
        private static void ValidateContent(JobPostingTranslation content)
        {
            if (string.IsNullOrWhiteSpace(content.Title)
                || string.IsNullOrWhiteSpace(content.Description)
                || string.IsNullOrWhiteSpace(content.Requirements))
            {
                throw new ArgumentException("Tiêu đề, mô tả và yêu cầu không được để trống.");
            }
        }

        // Chép các trường nhà tuyển dụng được phép nhập / sửa.
        private static void CopyEditableFields(JobPosting source, JobPosting target)
        {
            target.IndustryId = source.IndustryId;
            target.JobType = source.JobType;
            target.WorkMode = source.WorkMode;
            target.ExperienceLevel = source.ExperienceLevel;
            target.SalaryMin = source.SalaryMin;
            target.SalaryMax = source.SalaryMax;
            target.SalaryPeriod = source.SalaryPeriod;
            target.IsSalaryNegotiable = source.IsSalaryNegotiable;
            target.Headcount = source.Headcount;
            target.DurationMonths = source.DurationMonths;
            target.MinAiMatchScore = source.MinAiMatchScore;
            target.ProvinceCode = source.ProvinceCode;
            target.WardCode = source.WardCode;
            target.StreetAddress = TextHelper.TrimOrNull(source.StreetAddress);
            target.ApplicationDeadline = source.ApplicationDeadline;
        }

        // Chép nội dung (tiêu đề, mô tả, yêu cầu, quyền lợi).
        private static void CopyContent(JobPostingTranslation source, JobPostingTranslation target)
        {
            target.Title = source.Title.Trim();
            target.Description = source.Description.Trim();
            target.Requirements = source.Requirements.Trim();
            target.Benefits = TextHelper.TrimOrNull(source.Benefits);
        }
    }
}
