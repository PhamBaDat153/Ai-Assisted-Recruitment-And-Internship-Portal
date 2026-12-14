using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IMatchingResultRepository.
    /// </summary>
    public class MatchingResultRepository : Repository<MatchingResult>, IMatchingResultRepository
    {
        public MatchingResultRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy kết quả mới nhất của một cặp CV - tin.
        public async Task<MatchingResult?> GetLatestAsync(Guid cvId, Guid jobPostingId)
        {
            IQueryable<MatchingResult> query =
                from result in _dbSet
                where result.CVId == cvId && result.JobPostingId == jobPostingId && result.IsLatest
                select result;

            // Có theo dõi để service có thể tắt cờ IsLatest khi lưu kết quả mới.
            MatchingResult? latest = await query.FirstOrDefaultAsync();
            return latest;
        }

        // Lấy kết quả mới nhất của các CV cho một tin.
        public async Task<List<MatchingResult>> GetLatestByJobPostingAsync(Guid jobPostingId, int take)
        {
            IQueryable<MatchingResult> query =
                from result in _dbSet
                where result.JobPostingId == jobPostingId
                   && result.IsLatest
                   && result.CV.StudentProfile.DeletedAt == null
                   && result.CV.StudentProfile.IsOpenToWork
                orderby result.Score descending
                select result;

            List<MatchingResult> results = await query
                .Take(take)
                .Include(nameof(MatchingResult.CV) + "." + nameof(CV.StudentProfile))
                .AsNoTracking()
                .ToListAsync();
            return results;
        }

        // Lấy kết quả mới nhất của một CV với các tin.
        public async Task<List<MatchingResult>> GetLatestByCVAsync(Guid cvId, int take)
        {
            IQueryable<MatchingResult> query =
                from result in _dbSet
                where result.CVId == cvId && result.IsLatest
                orderby result.Score descending
                select result;

            List<MatchingResult> results = await query
                .Take(take)
                .Include(nameof(MatchingResult.JobPosting) + "." + nameof(JobPosting.Company))
                .Include(nameof(MatchingResult.JobPosting) + "." + nameof(JobPosting.JobPostingTranslations))
                .AsNoTracking()
                .ToListAsync();
            return results;
        }

        // Lấy một kết quả kèm giải thích theo kỹ năng.
        public async Task<MatchingResult?> GetDetailAsync(Guid id)
        {
            IQueryable<MatchingResult> query =
                from result in _dbSet
                where result.Id == id
                select result;

            MatchingResult? detail = await query
                .Include(nameof(MatchingResult.MatchingResultSkills) + "." + nameof(MatchingResultSkill.Skill))
                .AsNoTracking()
                .FirstOrDefaultAsync();
            return detail;
        }
    }
}
