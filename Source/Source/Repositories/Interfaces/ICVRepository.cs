using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng CVs (các phiên bản CV sinh viên tải lên). Có xóa mềm (DeletedAt).
    /// </summary>
    public interface ICVRepository : IRepository<CV>
    {
        // Lấy các CV chưa xóa của một sinh viên, mới nhất trước.
        Task<List<CV>> GetByStudentAsync(Guid studentProfileId);

        // Lấy CV mặc định của sinh viên. DB đảm bảo mỗi sinh viên có tối đa một CV mặc định.
        Task<CV?> GetDefaultAsync(Guid studentProfileId);

        // Tìm CV của sinh viên có cùng mã băm tệp (phát hiện tải lên trùng tệp).
        Task<CV?> GetByFileHashAsync(Guid studentProfileId, string fileHashSha256);

        // CV đã được dùng trong hồ sơ ứng tuyển nào chưa (nếu có thì không cho thay tệp).
        Task<bool> IsUsedInApplicationsAsync(Guid cvId);

        // Lấy các CV đang chờ AI phân tích, cũ nhất trước.
        Task<List<CV>> GetPendingParseAsync(int take);

        // Lọc CV mặc định của sinh viên đang tìm việc, có ít nhất một tag trong danh sách.
        Task<List<CV>> GetOpenToWorkDefaultsByTagsAsync(IReadOnlyCollection<Guid> tagIds, int take);
    }
}
