using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ thành viên công ty: nhà tuyển dụng xin vào công ty, chủ sở hữu duyệt / từ chối / mời ra,
    /// nhà tuyển dụng tự rời công ty, chuyển quyền chủ sở hữu.
    /// </summary>
    public interface ICompanyRecruiterService
    {
        // Lấy tư cách thành viên hiện tại của nhà tuyển dụng (đang chờ hoặc đang hoạt động). Null nếu chưa thuộc công ty nào.
        Task<CompanyRecruiter?> GetCurrentMembershipAsync(Guid employerProfileId);

        // Lấy các thành viên đang hoạt động của công ty.
        Task<List<CompanyRecruiter>> GetMembersAsync(Guid companyId);

        // Lấy các yêu cầu xin vào công ty đang chờ duyệt.
        Task<List<CompanyRecruiter>> GetPendingRequestsAsync(Guid companyId);

        // Nhà tuyển dụng gửi yêu cầu xin vào công ty.
        Task<CompanyRecruiter> RequestToJoinAsync(Guid companyId, Guid employerProfileId);

        // Chủ sở hữu duyệt yêu cầu xin vào.
        Task ApproveRequestAsync(Guid recruiterId, Guid ownerEmployerProfileId);

        // Chủ sở hữu từ chối yêu cầu xin vào.
        Task RejectRequestAsync(Guid recruiterId, Guid ownerEmployerProfileId);

        // Nhà tuyển dụng tự rời công ty (chủ sở hữu phải chuyển quyền trước).
        Task LeaveCompanyAsync(Guid employerProfileId);

        // Chủ sở hữu mời một thành viên ra khỏi công ty.
        Task RemoveMemberAsync(Guid recruiterId, Guid ownerEmployerProfileId);

        // Chủ sở hữu chuyển quyền sở hữu cho một thành viên đang hoạt động khác.
        Task TransferOwnershipAsync(Guid companyId, Guid ownerEmployerProfileId, Guid newOwnerEmployerProfileId);
    }
}
