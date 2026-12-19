using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt ISkillRepository.
    /// </summary>
    public class SkillRepository : Repository<Skill>, ISkillRepository
    {
        public SkillRepository(AppDbContext context) : base(context)
        {
        }

        // Tìm kỹ năng theo tên đã chuẩn hóa.
        public async Task<Skill?> GetByNormalizedNameAsync(string normalizedName)
        {
            // SQL tương đương: SELECT TOP 1 * FROM Skills WHERE NormalizedName = @normalizedName
            IQueryable<Skill> query =
                from skill in _dbSet
                where skill.NormalizedName == normalizedName
                select skill;

            Skill? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy toàn bộ kỹ năng đang hoạt động.
        public async Task<List<Skill>> GetActiveAsync()
        {
            IQueryable<Skill> query =
                from skill in _dbSet
                where skill.IsActive
                select skill;

            List<Skill> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Tìm kỹ năng theo từ khóa.
        public async Task<List<Skill>> SearchAsync(string normalizedKeyword, int take)
        {
            // Chỉ lấy kỹ năng đang hoạt động và đã duyệt; so sánh trên cột NormalizedName (đã viết hoa).
            IQueryable<Skill> query =
                from skill in _dbSet
                where skill.IsActive && skill.IsApproved && skill.NormalizedName.Contains(normalizedKeyword)
                orderby skill.Name
                select skill;

            List<Skill> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy các kỹ năng chờ duyệt.
        public async Task<List<Skill>> GetPendingApprovalAsync()
        {
            // SQL tương đương: SELECT * FROM Skills WHERE IsApproved = 0 AND IsActive = 1 ORDER BY CreatedAt
            IQueryable<Skill> query =
                from skill in _dbSet
                where !skill.IsApproved && skill.IsActive
                orderby skill.CreatedAt
                select skill;

            List<Skill> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
