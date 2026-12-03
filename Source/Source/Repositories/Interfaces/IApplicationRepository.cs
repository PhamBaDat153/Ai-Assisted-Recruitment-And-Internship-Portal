using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Applications (hồ sơ ứng tuyển).
    /// </summary>
    public interface IApplicationRepository : IRepository<Application>
    {
        // Tìm hồ sơ của một sinh viên cho một tin (mỗi sinh viên chỉ ứng tuyển 1 lần mỗi tin).
        Task<Application?> GetByStudentAndPostingAsync(Guid studentProfileId, Guid jobPostingId);

        // Lấy các hồ sơ một sinh viên đã nộp, kèm tin tuyển dụng và trạng thái.
        Task<List<Application>> GetByStudentAsync(Guid studentProfileId);

        // Lấy các hồ sơ nộp vào một tin. statusId = null nghĩa là lấy mọi trạng thái.
        Task<List<Application>> GetByJobPostingAsync(Guid jobPostingId, byte? statusId);

        // Lấy hồ sơ kèm sinh viên, CV, tin tuyển dụng, trạng thái.
        Task<Application?> GetDetailAsync(Guid id);
    }
}
