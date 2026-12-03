using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng CompanyVerifications (lịch sử duyệt công ty, chỉ thêm, không sửa).
    /// </summary>
    public interface ICompanyVerificationRepository : IRepository<CompanyVerification>
    {
        // Lấy lịch sử duyệt của một công ty, mới nhất trước.
        Task<List<CompanyVerification>> GetByCompanyAsync(Guid companyId);
    }
}
