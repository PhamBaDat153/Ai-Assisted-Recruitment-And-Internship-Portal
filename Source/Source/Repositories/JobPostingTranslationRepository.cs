using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IJobPostingTranslationRepository.
    /// </summary>
    public class JobPostingTranslationRepository : Repository<JobPostingTranslation>, IJobPostingTranslationRepository
    {
        public JobPostingTranslationRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy nội dung theo một ngôn ngữ.
        public async Task<JobPostingTranslation?> GetAsync(Guid jobPostingId, string languageCode)
        {
            IQueryable<JobPostingTranslation> query =
                from translation in _dbSet
                where translation.JobPostingId == jobPostingId && translation.LanguageCode == languageCode
                select translation;

            JobPostingTranslation? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy nội dung theo mọi ngôn ngữ.
        public async Task<List<JobPostingTranslation>> GetByJobPostingAsync(Guid jobPostingId)
        {
            IQueryable<JobPostingTranslation> query =
                from translation in _dbSet
                where translation.JobPostingId == jobPostingId
                select translation;

            List<JobPostingTranslation> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
