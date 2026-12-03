using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt ICVParsedSkillRepository.
    /// </summary>
    public class CVParsedSkillRepository : Repository<CVParsedSkill>, ICVParsedSkillRepository
    {
        public CVParsedSkillRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các kỹ năng trích xuất từ một CV.
        public async Task<List<CVParsedSkill>> GetByCVAsync(Guid cvId)
        {
            IQueryable<CVParsedSkill> query =
                from parsedSkill in _dbSet
                where parsedSkill.CVId == cvId
                orderby parsedSkill.Confidence descending
                select parsedSkill;

            // Có theo dõi (không AsNoTracking) để service có thể xóa các dòng này khi phân tích lại.
            List<CVParsedSkill> result = await query.Include(nameof(CVParsedSkill.Skill)).ToListAsync();
            return result;
        }
    }
}
