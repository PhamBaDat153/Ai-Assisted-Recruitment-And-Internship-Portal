using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IStudentSkillRepository.
    /// </summary>
    public class StudentSkillRepository : Repository<StudentSkill>, IStudentSkillRepository
    {
        public StudentSkillRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy một kỹ năng của sinh viên.
        public async Task<StudentSkill?> GetAsync(Guid studentProfileId, Guid skillId)
        {
            IQueryable<StudentSkill> query =
                from studentSkill in _dbSet
                where studentSkill.StudentProfileId == studentProfileId && studentSkill.SkillId == skillId
                select studentSkill;

            StudentSkill? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy tất cả kỹ năng của một sinh viên.
        public async Task<List<StudentSkill>> GetByStudentAsync(Guid studentProfileId)
        {
            // Kỹ năng thành thạo nhất xếp trước.
            IQueryable<StudentSkill> query =
                from studentSkill in _dbSet
                where studentSkill.StudentProfileId == studentProfileId
                orderby studentSkill.ProficiencyLevel descending
                select studentSkill;

            List<StudentSkill> result = await query
                .Include(nameof(StudentSkill.Skill))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
