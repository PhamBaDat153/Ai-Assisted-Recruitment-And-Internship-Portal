using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Interviews (các vòng phỏng vấn của một hồ sơ).
    /// </summary>
    public interface IInterviewRepository : IRepository<Interview>
    {
        // Lấy các vòng phỏng vấn của một hồ sơ, theo thứ tự vòng, kèm các khung giờ.
        Task<List<Interview>> GetByApplicationAsync(Guid applicationId);

        Task<List<Interview>> GetByCompanyAsync(Guid companyId);

        // Lấy một vòng phỏng vấn kèm khung giờ, khung giờ đã chọn và hồ sơ ứng tuyển.
        Task<Interview?> GetDetailAsync(Guid id);

        // Lấy số vòng lớn nhất hiện có của hồ sơ. Trả về 0 nếu chưa có vòng nào.
        Task<byte> GetMaxRoundNumberAsync(Guid applicationId);
    }
}
