using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IMatchingResultSkillRepository.
    /// </summary>
    public class MatchingResultSkillRepository : Repository<MatchingResultSkill>, IMatchingResultSkillRepository
    {
        public MatchingResultSkillRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy giải thích theo kỹ năng của một kết quả.
        public async Task<List<MatchingResultSkill>> GetByMatchingResultAsync(Guid matchingResultId)
        {
            // Sắp theo loại: khớp (1), thiếu (2), dư (3).
            IQueryable<MatchingResultSkill> query =
                from resultSkill in _dbSet
                where resultSkill.MatchingResultId == matchingResultId
                orderby resultSkill.MatchType
                select resultSkill;

            List<MatchingResultSkill> result = await query
                .Include(nameof(MatchingResultSkill.Skill))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
