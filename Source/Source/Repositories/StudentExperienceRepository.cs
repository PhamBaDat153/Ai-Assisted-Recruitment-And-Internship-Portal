using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IStudentExperienceRepository.
    /// </summary>
    public class StudentExperienceRepository : Repository<StudentExperience>, IStudentExperienceRepository
    {
        public StudentExperienceRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy kinh nghiệm của một sinh viên.
        public async Task<List<StudentExperience>> GetByStudentAsync(Guid studentProfileId)
        {
            IQueryable<StudentExperience> query =
                from experience in _dbSet
                where experience.StudentProfileId == studentProfileId
                orderby experience.StartDate descending
                select experience;

            List<StudentExperience> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
