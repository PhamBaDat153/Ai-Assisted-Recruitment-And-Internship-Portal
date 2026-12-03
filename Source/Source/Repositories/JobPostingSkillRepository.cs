using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IJobPostingSkillRepository.
    /// </summary>
    public class JobPostingSkillRepository : Repository<JobPostingSkill>, IJobPostingSkillRepository
    {
        public JobPostingSkillRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy một dòng kỹ năng của tin.
        public async Task<JobPostingSkill?> GetAsync(Guid jobPostingId, Guid skillId)
        {
            IQueryable<JobPostingSkill> query =
                from postingSkill in _dbSet
                where postingSkill.JobPostingId == jobPostingId && postingSkill.SkillId == skillId
                select postingSkill;

            JobPostingSkill? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy tất cả kỹ năng của một tin.
        public async Task<List<JobPostingSkill>> GetByJobPostingAsync(Guid jobPostingId)
        {
            // Kỹ năng bắt buộc xếp trước kỹ năng ưu tiên.
            IQueryable<JobPostingSkill> query =
                from postingSkill in _dbSet
                where postingSkill.JobPostingId == jobPostingId
                orderby postingSkill.IsRequired descending
                select postingSkill;

            List<JobPostingSkill> result = await query
                .Include(nameof(JobPostingSkill.Skill))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
