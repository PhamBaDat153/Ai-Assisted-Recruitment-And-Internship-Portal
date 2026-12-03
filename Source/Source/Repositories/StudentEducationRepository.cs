using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IStudentEducationRepository.
    /// </summary>
    public class StudentEducationRepository : Repository<StudentEducation>, IStudentEducationRepository
    {
        public StudentEducationRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy quá trình học tập của một sinh viên.
        public async Task<List<StudentEducation>> GetByStudentAsync(Guid studentProfileId)
        {
            IQueryable<StudentEducation> query =
                from education in _dbSet
                where education.StudentProfileId == studentProfileId
                orderby education.StartYear descending
                select education;

            List<StudentEducation> result = await query
                .Include(nameof(StudentEducation.University))
                .Include(nameof(StudentEducation.Major))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
