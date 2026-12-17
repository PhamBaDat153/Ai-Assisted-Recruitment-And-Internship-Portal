using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ICompanyService.
    ///
    /// Lưu ý: mọi repository dùng chung một AppDbContext trong cùng một request,
    /// nên gọi SaveChangesAsync ở bất kỳ repository nào cũng lưu TẤT CẢ thay đổi trong một transaction.
    /// </summary>
    public class CompanyService : ICompanyService
    {
        private readonly ICompanyRepository _companyRepository;
        private readonly ICompanyVerificationRepository _verificationRepository;
        private readonly ICompanyRecruiterRepository _recruiterRepository;
        private readonly IEmployerProfileRepository _employerProfileRepository;
        private readonly IJobPostingRepository _jobPostingRepository;

        public CompanyService(
            ICompanyRepository companyRepository,
            ICompanyVerificationRepository verificationRepository,
            ICompanyRecruiterRepository recruiterRepository,
            IEmployerProfileRepository employerProfileRepository,
            IJobPostingRepository jobPostingRepository)
        {
            _companyRepository = companyRepository;
            _verificationRepository = verificationRepository;
            _recruiterRepository = recruiterRepository;
            _employerProfileRepository = employerProfileRepository;
            _jobPostingRepository = jobPostingRepository;
        }

        // Lấy công ty kèm dữ liệu liên quan.
        public async Task<Company?> GetDetailAsync(Guid id)
        {
            Company? company = await _companyRepository.GetDetailAsync(id);
            return company;
        }

        // Lấy các công ty do một tài khoản đăng ký.
        public async Task<List<Company>> GetByCreatorAsync(Guid userId)
        {
            List<Company> companies = await _companyRepository.GetByCreatorAsync(userId);
            return companies;
        }

        // Đăng ký công ty mới.
        public async Task<Company> RegisterAsync(Company companyData, Guid employerUserId)
        {
            // Bước 1: tài khoản phải có hồ sơ nhà tuyển dụng.
            EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(employerUserId);
            if (employerProfile == null)
            {
                throw new InvalidOperationException("Bạn cần tạo hồ sơ nhà tuyển dụng trước khi đăng ký công ty.");
            }

            // Bước 2: mỗi nhà tuyển dụng chỉ thuộc một công ty tại một thời điểm.
            CompanyRecruiter? currentMembership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfile.Id);
            if (currentMembership != null)
            {
                throw new InvalidOperationException("Bạn đang thuộc (hoặc đang xin vào) một công ty khác.");
            }

            // Bước 3: mã số thuế không được trùng (cột UNIQUE).
            string taxId = companyData.TaxIdentificationNumber.Trim().Replace(" ", "");
            Company? sameTaxIdCompany = await _companyRepository.GetByTaxIdAsync(taxId);
            if (sameTaxIdCompany != null)
            {
                throw new InvalidOperationException("Mã số thuế đã được đăng ký.");
            }

            // Bước 4: tạo công ty. Tự sinh Id trước để các bảng con bên dưới tham chiếu được.
            DateTime now = DateTime.UtcNow;
            Company newCompany = new Company();
            newCompany.Id = Guid.CreateVersion7();
            newCompany.TaxIdentificationNumber = taxId;
            newCompany.CreatedByUserId = employerUserId;
            newCompany.VerificationStatus = CompanyVerificationStatuses.Pending;
            CopyEditableFields(companyData, newCompany);
            await _companyRepository.AddAsync(newCompany);

            // Bước 5: ghi một dòng "Đã gửi duyệt" vào lịch sử xác minh.
            CompanyVerification submission = new CompanyVerification();
            submission.CompanyId = newCompany.Id;
            submission.Decision = CompanyVerificationDecisions.Submitted;
            await _verificationRepository.AddAsync(submission);

            // Bước 6: người đăng ký trở thành chủ sở hữu đang hoạt động của công ty.
            CompanyRecruiter owner = new CompanyRecruiter();
            owner.CompanyId = newCompany.Id;
            owner.EmployerProfileId = employerProfile.Id;
            owner.IsOwner = true;
            owner.JoinStatus = RecruiterJoinStatuses.Active;
            owner.StartedAt = now;
            await _recruiterRepository.AddAsync(owner);

            // Bước 7: lưu cả 3 bảng trong cùng một transaction.
            await _companyRepository.SaveChangesAsync();
            return newCompany;
        }

        // Cập nhật thông tin công ty.
        public async Task UpdateAsync(Guid companyId, Company companyData, Guid actingEmployerProfileId)
        {
            // Bước 1: tìm công ty.
            Company? company = await _companyRepository.GetByIdAsync(companyId);
            if (company == null)
            {
                throw new KeyNotFoundException("Không tìm thấy công ty.");
            }

            // Bước 2: chỉ thành viên đang hoạt động của công ty mới được sửa.
            await EnsureActiveMemberAsync(companyId, actingEmployerProfileId);

            // Bước 3: chép các trường được phép sửa, ghi thời điểm cập nhật, rồi lưu.
            CopyEditableFields(companyData, company);
            company.UpdatedAt = DateTime.UtcNow;
            await _companyRepository.SaveChangesAsync();
        }

        // Xóa mềm công ty.
        public async Task DeleteAsync(Guid companyId)
        {
            Company company = await GetCompanyOrThrowAsync(companyId);
            company.DeletedAt = DateTime.UtcNow;
            await _companyRepository.SaveChangesAsync();
        }

        // Gửi lại yêu cầu xác minh.
        public async Task ResubmitAsync(Guid companyId, string? documentUrl)
        {
            // Bước 1: chỉ công ty bị từ chối mới được gửi lại.
            Company company = await GetCompanyOrThrowAsync(companyId);
            if (company.VerificationStatus != CompanyVerificationStatuses.Rejected)
            {
                throw new InvalidOperationException("Chỉ công ty bị từ chối mới được gửi lại yêu cầu xác minh.");
            }

            // Bước 2: chuyển về chờ duyệt và ghi lịch sử.
            company.VerificationStatus = CompanyVerificationStatuses.Pending;
            await AddVerificationRecordAsync(companyId, CompanyVerificationDecisions.Submitted, null, null, documentUrl);
            await _companyRepository.SaveChangesAsync();
        }

        // Lấy hàng đợi chờ xác minh.
        public async Task<List<Company>> GetPendingVerificationAsync()
        {
            List<Company> companies = await _companyRepository.GetByVerificationStatusAsync(CompanyVerificationStatuses.Pending);
            return companies;
        }

        // Tìm công ty cho trang quản trị.
        public async Task<List<Company>> SearchForAdminAsync(byte? verificationStatus, string? keyword, int take = 200)
        {
            List<Company> companies = await _companyRepository.SearchAsync(verificationStatus, keyword, take);
            return companies;
        }

        // Đếm công ty theo trạng thái xác minh.
        public async Task<Dictionary<byte, int>> CountByVerificationStatusAsync()
        {
            Dictionary<byte, int> counts = await _companyRepository.CountByVerificationStatusAsync();
            return counts;
        }

        // Lấy lịch sử xác minh.
        public async Task<List<CompanyVerification>> GetVerificationHistoryAsync(Guid companyId)
        {
            List<CompanyVerification> history = await _verificationRepository.GetByCompanyAsync(companyId);
            return history;
        }

        // Duyệt công ty.
        public async Task ApproveAsync(Guid companyId, Guid adminUserId)
        {
            // Bước 1: chỉ duyệt được công ty đang chờ.
            Company company = await GetCompanyOrThrowAsync(companyId);
            if (company.VerificationStatus != CompanyVerificationStatuses.Pending)
            {
                throw new InvalidOperationException("Công ty không ở trạng thái chờ duyệt.");
            }

            // Bước 2: đổi trạng thái, ghi lịch sử, lưu.
            company.VerificationStatus = CompanyVerificationStatuses.Approved;
            await AddVerificationRecordAsync(companyId, CompanyVerificationDecisions.Approved, adminUserId, null, null);
            await _companyRepository.SaveChangesAsync();
        }

        // Từ chối công ty.
        public async Task RejectAsync(Guid companyId, Guid adminUserId, string reason)
        {
            // Bước 1: DB bắt buộc có lý do khi từ chối.
            string checkedReason = RequireReason(reason);

            // Bước 2: chỉ từ chối được công ty đang chờ.
            Company company = await GetCompanyOrThrowAsync(companyId);
            if (company.VerificationStatus != CompanyVerificationStatuses.Pending)
            {
                throw new InvalidOperationException("Công ty không ở trạng thái chờ duyệt.");
            }

            // Bước 3: đổi trạng thái, ghi lịch sử, lưu.
            company.VerificationStatus = CompanyVerificationStatuses.Rejected;
            await AddVerificationRecordAsync(companyId, CompanyVerificationDecisions.Rejected, adminUserId, checkedReason, null);
            await _companyRepository.SaveChangesAsync();
        }

        // Đình chỉ công ty.
        public async Task SuspendAsync(Guid companyId, Guid adminUserId, string reason)
        {
            // Bước 1: DB bắt buộc có lý do khi đình chỉ.
            string checkedReason = RequireReason(reason);

            // Bước 2: chỉ đình chỉ được công ty đã duyệt.
            Company company = await GetCompanyOrThrowAsync(companyId);
            if (company.VerificationStatus != CompanyVerificationStatuses.Approved)
            {
                throw new InvalidOperationException("Chỉ đình chỉ được công ty đã được duyệt.");
            }

            // Bước 3: đổi trạng thái và ghi lịch sử.
            company.VerificationStatus = CompanyVerificationStatuses.Suspended;
            await AddVerificationRecordAsync(companyId, CompanyVerificationDecisions.Suspended, adminUserId, checkedReason, null);

            // Bước 4: đóng mọi tin đang đăng của công ty, lý do "công ty bị đình chỉ".
            DateTime now = DateTime.UtcNow;
            List<JobPosting> publishedPostings = await _jobPostingRepository.GetPublishedByCompanyAsync(companyId);
            foreach (JobPosting posting in publishedPostings)
            {
                posting.Status = JobPostingStatuses.Closed;
                posting.ClosedReason = JobPostingClosedReasons.CompanySuspended;
                posting.ClosedAt = now;
                posting.UpdatedAt = now;
            }

            // Bước 5: lưu tất cả trong một transaction.
            await _companyRepository.SaveChangesAsync();
        }

        // Khôi phục công ty.
        public async Task ReinstateAsync(Guid companyId, Guid adminUserId)
        {
            // Bước 1: chỉ khôi phục được công ty đang bị đình chỉ.
            Company company = await GetCompanyOrThrowAsync(companyId);
            if (company.VerificationStatus != CompanyVerificationStatuses.Suspended)
            {
                throw new InvalidOperationException("Công ty không ở trạng thái bị đình chỉ.");
            }

            // Bước 2: đưa về trạng thái đã duyệt, ghi lịch sử, lưu.
            // Các tin đã bị đóng không tự mở lại; nhà tuyển dụng cần đăng lại.
            company.VerificationStatus = CompanyVerificationStatuses.Approved;
            await AddVerificationRecordAsync(companyId, CompanyVerificationDecisions.Reinstated, adminUserId, null, null);
            await _companyRepository.SaveChangesAsync();
        }

        // ===== Các hàm phụ dùng nội bộ =====

        // Tìm công ty; báo lỗi nếu không có.
        private async Task<Company> GetCompanyOrThrowAsync(Guid companyId)
        {
            Company? company = await _companyRepository.GetByIdAsync(companyId);
            if (company == null)
            {
                throw new KeyNotFoundException("Không tìm thấy công ty.");
            }
            return company;
        }

        // Kiểm tra nhà tuyển dụng có đang là thành viên hoạt động của công ty không; báo lỗi nếu không.
        private async Task EnsureActiveMemberAsync(Guid companyId, Guid employerProfileId)
        {
            CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfileId);
            bool isActiveMember = membership != null
                && membership.CompanyId == companyId
                && membership.JoinStatus == RecruiterJoinStatuses.Active;
            if (!isActiveMember)
            {
                throw new UnauthorizedAccessException("Bạn không phải thành viên của công ty này.");
            }
        }

        // Thêm một dòng vào lịch sử xác minh (chưa lưu, chỉ đánh dấu thêm).
        private async Task AddVerificationRecordAsync(Guid companyId, byte decision, Guid? adminUserId, string? reason, string? documentUrl)
        {
            CompanyVerification record = new CompanyVerification();
            record.CompanyId = companyId;
            record.Decision = decision;
            record.Reason = reason;
            record.DocumentUrl = TextHelper.TrimOrNull(documentUrl);

            // Dòng do quản trị viên quyết định thì ghi lại ai duyệt và lúc nào.
            if (adminUserId != null)
            {
                record.ReviewedByUserId = adminUserId;
                record.ReviewedAt = DateTime.UtcNow;
            }

            await _verificationRepository.AddAsync(record);
        }

        // Kiểm tra lý do không được để trống; trả về lý do đã bỏ khoảng trắng thừa.
        private static string RequireReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Vui lòng nhập lý do.");
            }
            return reason.Trim();
        }

        // Chép các trường người dùng được phép nhập / sửa từ "source" sang "target".
        private static void CopyEditableFields(Company source, Company target)
        {
            target.NameVi = source.NameVi.Trim();
            target.NameEn = TextHelper.TrimOrNull(source.NameEn);
            target.ShortName = TextHelper.TrimOrNull(source.ShortName);
            target.IndustryId = source.IndustryId;
            target.CompanySize = source.CompanySize;
            target.Email = source.Email.Trim().ToLowerInvariant();
            target.PhoneNumber = PhoneNumberHelper.Normalize(source.PhoneNumber);
            target.Website = TextHelper.TrimOrNull(source.Website);
            target.LogoUrl = TextHelper.TrimOrNull(source.LogoUrl);
            target.Description = TextHelper.TrimOrNull(source.Description);
            target.ProvinceCode = source.ProvinceCode;
            target.WardCode = source.WardCode;
            target.StreetAddress = TextHelper.TrimOrNull(source.StreetAddress);
        }
    }
}
