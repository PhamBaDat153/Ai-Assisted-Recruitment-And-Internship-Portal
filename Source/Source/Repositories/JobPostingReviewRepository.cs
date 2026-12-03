using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IJobPostingReviewRepository.
    /// </summary>
    public class JobPostingReviewRepository : Repository<JobPostingReview>, IJobPostingReviewRepository
    {
        public JobPostingReviewRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy lịch sử kiểm duyệt của một tin.
        public async Task<List<JobPostingReview>> GetByJobPostingAsync(Guid jobPostingId)
        {
            IQueryable<JobPostingReview> query =
                from review in _dbSet
                where review.JobPostingId == jobPostingId
                orderby review.SubmittedAt descending
                select review;

            List<JobPostingReview> result = await query
                .Include(nameof(JobPostingReview.ReviewedByUser))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
