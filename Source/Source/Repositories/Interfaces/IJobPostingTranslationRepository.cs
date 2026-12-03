using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng JobPostingTranslations (nội dung tin theo ngôn ngữ).
    /// Khóa chính gồm 2 cột: JobPostingId + LanguageCode.
    /// </summary>
    public interface IJobPostingTranslationRepository : IRepository<JobPostingTranslation>
    {
        // Lấy nội dung của một tin theo một ngôn ngữ ("vi" hoặc "en").
        Task<JobPostingTranslation?> GetAsync(Guid jobPostingId, string languageCode);

        // Lấy nội dung của một tin theo mọi ngôn ngữ.
        Task<List<JobPostingTranslation>> GetByJobPostingAsync(Guid jobPostingId);
    }
}
