using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ICompanyRecruiterService.
    /// </summary>
    public class CompanyRecruiterService : ICompanyRecruiterService
    {
        private readonly ICompanyRecruiterRepository _recruiterRepository;
        private readonly ICompanyRepository _companyRepository;

        public CompanyRecruiterService(ICompanyRecruiterRepository recruiterRepository, ICompanyRepository companyRepository)
        {
            _recruiterRepository = recruiterRepository;
            _companyRepository = companyRepository;
        }

        // Lấy tư cách thành viên hiện tại.
        public async Task<CompanyRecruiter?> GetCurrentMembershipAsync(Guid employerProfileId)
        {
            CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfileId);
            return membership;
        }

        // Lấy các thành viên đang hoạt động.
        public async Task<List<CompanyRecruiter>> GetMembersAsync(Guid companyId)
        {
            List<CompanyRecruiter> members = await _recruiterRepository.GetByCompanyAsync(companyId, RecruiterJoinStatuses.Active);
            return members;
        }

        // Lấy các yêu cầu đang chờ.
        public async Task<List<CompanyRecruiter>> GetPendingRequestsAsync(Guid companyId)
        {
            List<CompanyRecruiter> requests = await _recruiterRepository.GetByCompanyAsync(companyId, RecruiterJoinStatuses.Requested);
            return requests;
        }

        // Gửi yêu cầu xin vào công ty.
        public async Task<CompanyRecruiter> RequestToJoinAsync(Guid companyId, Guid employerProfileId)
        {
            // Bước 1: công ty phải tồn tại.
            Company? company = await _companyRepository.GetByIdAsync(companyId);
            if (company == null)
            {
                throw new KeyNotFoundException("Không tìm thấy công ty.");
            }

            // Bước 2: nhà tuyển dụng chưa thuộc / chưa xin vào công ty nào khác.
            CompanyRecruiter? currentMembership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfileId);
            if (currentMembership != null)
            {
                throw new InvalidOperationException("Bạn đang thuộc (hoặc đang xin vào) một công ty khác.");
            }

            // Bước 3: tạo yêu cầu ở trạng thái "Đã gửi yêu cầu". RequestedAt do DB tự gán.
            CompanyRecruiter request = new CompanyRecruiter();
            request.CompanyId = companyId;
            request.EmployerProfileId = employerProfileId;
            request.IsOwner = false;
            request.JoinStatus = RecruiterJoinStatuses.Requested;

            await _recruiterRepository.AddAsync(request);
            await _recruiterRepository.SaveChangesAsync();
            return request;
        }

        // Duyệt yêu cầu xin vào.
        public async Task ApproveRequestAsync(Guid recruiterId, Guid ownerEmployerProfileId)
        {
            // Bước 1: yêu cầu phải tồn tại và đang chờ.
            CompanyRecruiter request = await GetRecruiterOrThrowAsync(recruiterId);
            if (request.JoinStatus != RecruiterJoinStatuses.Requested)
            {
                throw new InvalidOperationException("Yêu cầu này không còn ở trạng thái chờ duyệt.");
            }

            // Bước 2: người duyệt phải là chủ sở hữu công ty.
            await EnsureOwnerAsync(request.CompanyId, ownerEmployerProfileId);

            // Bước 3: chuyển sang đang hoạt động, ghi người duyệt và ngày bắt đầu.
            request.JoinStatus = RecruiterJoinStatuses.Active;
            request.ApprovedByEmployerProfileId = ownerEmployerProfileId;
            request.StartedAt = DateTime.UtcNow;
            await _recruiterRepository.SaveChangesAsync();
        }

        // Từ chối yêu cầu xin vào.
        public async Task RejectRequestAsync(Guid recruiterId, Guid ownerEmployerProfileId)
        {
            CompanyRecruiter request = await GetRecruiterOrThrowAsync(recruiterId);
            if (request.JoinStatus != RecruiterJoinStatuses.Requested)
            {
                throw new InvalidOperationException("Yêu cầu này không còn ở trạng thái chờ duyệt.");
            }

            await EnsureOwnerAsync(request.CompanyId, ownerEmployerProfileId);

            request.JoinStatus = RecruiterJoinStatuses.Rejected;
            request.EndedAt = DateTime.UtcNow;
            await _recruiterRepository.SaveChangesAsync();
        }

        // Tự rời công ty.
        public async Task LeaveCompanyAsync(Guid employerProfileId)
        {
            // Bước 1: phải đang là thành viên hoạt động của một công ty.
            CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfileId);
            if (membership == null || membership.JoinStatus != RecruiterJoinStatuses.Active)
            {
                throw new InvalidOperationException("Bạn không thuộc công ty nào.");
            }

            // Bước 2: chủ sở hữu không được tự rời, vì công ty sẽ không còn ai quản lý.
            if (membership.IsOwner)
            {
                throw new InvalidOperationException("Chủ sở hữu cần chuyển quyền cho người khác trước khi rời công ty.");
            }

            // Bước 3: đánh dấu đã rời và ngày kết thúc.
            membership.JoinStatus = RecruiterJoinStatuses.Left;
            membership.EndedAt = DateTime.UtcNow;
            await _recruiterRepository.SaveChangesAsync();
        }

        // Mời thành viên ra khỏi công ty.
        public async Task RemoveMemberAsync(Guid recruiterId, Guid ownerEmployerProfileId)
        {
            // Bước 1: thành viên phải đang hoạt động.
            CompanyRecruiter member = await GetRecruiterOrThrowAsync(recruiterId);
            if (member.JoinStatus != RecruiterJoinStatuses.Active)
            {
                throw new InvalidOperationException("Người này không còn là thành viên của công ty.");
            }

            // Bước 2: chỉ chủ sở hữu mới được mời ra, và không tự mời chính mình.
            await EnsureOwnerAsync(member.CompanyId, ownerEmployerProfileId);
            if (member.IsOwner)
            {
                throw new InvalidOperationException("Không thể mời chủ sở hữu ra khỏi công ty.");
            }

            // Bước 3: đánh dấu đã bị mời ra.
            member.JoinStatus = RecruiterJoinStatuses.Removed;
            member.EndedAt = DateTime.UtcNow;
            await _recruiterRepository.SaveChangesAsync();
        }

        // Chuyển quyền chủ sở hữu.
        public async Task TransferOwnershipAsync(Guid companyId, Guid ownerEmployerProfileId, Guid newOwnerEmployerProfileId)
        {
            // Bước 1: người chuyển phải là chủ sở hữu hiện tại.
            CompanyRecruiter currentOwner = await EnsureOwnerAsync(companyId, ownerEmployerProfileId);

            // Bước 2: người nhận phải là thành viên đang hoạt động của cùng công ty.
            CompanyRecruiter? newOwner = await _recruiterRepository.GetCurrentByEmployerAsync(newOwnerEmployerProfileId);
            bool isValidNewOwner = newOwner != null
                && newOwner.CompanyId == companyId
                && newOwner.JoinStatus == RecruiterJoinStatuses.Active;
            if (newOwner == null || !isValidNewOwner)
            {
                throw new InvalidOperationException("Người nhận phải là thành viên đang hoạt động của công ty.");
            }

            // Bước 3: bỏ quyền của chủ cũ và LƯU NGAY.
            // DB chỉ cho phép một chủ sở hữu tại một thời điểm, nên phải lưu bước này trước khi gán chủ mới.
            currentOwner.IsOwner = false;
            await _recruiterRepository.SaveChangesAsync();

            // Bước 4: gán quyền cho chủ mới rồi lưu.
            newOwner.IsOwner = true;
            await _recruiterRepository.SaveChangesAsync();
        }

        // ===== Các hàm phụ dùng nội bộ =====

        // Tìm dòng thành viên; báo lỗi nếu không có.
        private async Task<CompanyRecruiter> GetRecruiterOrThrowAsync(Guid recruiterId)
        {
            CompanyRecruiter? recruiter = await _recruiterRepository.GetByIdAsync(recruiterId);
            if (recruiter == null)
            {
                throw new KeyNotFoundException("Không tìm thấy thành viên.");
            }
            return recruiter;
        }

        // Kiểm tra người thực hiện có phải chủ sở hữu công ty không; trả về dòng chủ sở hữu, báo lỗi nếu không phải.
        private async Task<CompanyRecruiter> EnsureOwnerAsync(Guid companyId, Guid employerProfileId)
        {
            CompanyRecruiter? owner = await _recruiterRepository.GetActiveOwnerAsync(companyId);
            if (owner == null || owner.EmployerProfileId != employerProfileId)
            {
                throw new UnauthorizedAccessException("Chỉ chủ sở hữu công ty mới được thực hiện thao tác này.");
            }
            return owner;
        }
    }
}
