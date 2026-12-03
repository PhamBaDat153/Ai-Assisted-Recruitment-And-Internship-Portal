using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng CompanyRecruiters (nhà tuyển dụng thuộc công ty nào, lịch sử tham gia / rời đi).
    /// </summary>
    public interface ICompanyRecruiterRepository : IRepository<CompanyRecruiter>
    {
        // Lấy tư cách thành viên hiện tại của một nhà tuyển dụng (đang chờ duyệt hoặc đang hoạt động).
        // DB đảm bảo mỗi nhà tuyển dụng chỉ có tối đa một dòng như vậy.
        Task<CompanyRecruiter?> GetCurrentByEmployerAsync(Guid employerProfileId);

        // Lấy chủ sở hữu đang hoạt động của công ty.
        Task<CompanyRecruiter?> GetActiveOwnerAsync(Guid companyId);

        // Lấy thành viên của công ty theo trạng thái (ví dụ: đang hoạt động, đang chờ duyệt).
        Task<List<CompanyRecruiter>> GetByCompanyAsync(Guid companyId, byte joinStatus);
    }
}
