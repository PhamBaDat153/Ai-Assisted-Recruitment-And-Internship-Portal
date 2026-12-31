using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IStudentProfileRepository.
    /// </summary>
    public class StudentProfileRepository : Repository<StudentProfile>, IStudentProfileRepository
    {
        public StudentProfileRepository(AppDbContext context) : base(context)
        {
        }

        // Ghi đè hàm chung: hồ sơ đã xóa mềm được coi như không tồn tại.
        public override async Task<StudentProfile?> GetByIdAsync(object id)
        {
            StudentProfile? profile = await _dbSet.FindAsync(id);
            if (profile != null && profile.DeletedAt != null)
            {
                return null;
            }
            return profile;
        }

        // Ghi đè hàm chung: chỉ lấy hồ sơ chưa bị xóa.
        public override async Task<List<StudentProfile>> GetAllAsync()
        {
            IQueryable<StudentProfile> query =
                from profile in _dbSet
                where profile.DeletedAt == null
                orderby profile.FullName
                select profile;

            List<StudentProfile> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy hồ sơ theo tài khoản đăng nhập.
        public async Task<StudentProfile?> GetByUserIdAsync(Guid userId)
        {
            IQueryable<StudentProfile> query =
                from profile in _dbSet
                where profile.UserId == userId && profile.DeletedAt == null
                select profile;

            StudentProfile? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy hồ sơ đầy đủ.
        public async Task<StudentProfile?> GetDetailAsync(Guid id)
        {
            IQueryable<StudentProfile> query =
                from profile in _dbSet
                where profile.Id == id && profile.DeletedAt == null
                select profile;

            // Nạp các bảng con; "StudentEducations.University" = nạp học vấn rồi nạp tiếp tên trường.
            StudentProfile? result = await query
                .Include(nameof(StudentProfile.ProvinceCodeNavigation))
                .Include(nameof(StudentProfile.WardCodeNavigation))
                .Include(nameof(StudentProfile.StudentEducations) + "." + nameof(StudentEducation.University))
                .Include(nameof(StudentProfile.StudentEducations) + "." + nameof(StudentEducation.Major))
                .Include(nameof(StudentProfile.StudentExperiences))
                .Include(nameof(StudentProfile.StudentSkills) + "." + nameof(StudentSkill.Skill))
                .AsSplitQuery()   // tách thành nhiều câu SQL nhỏ, tránh một câu JOIN quá lớn
                .FirstOrDefaultAsync();
            return result;
        }

        // Lấy email của nhiều tài khoản một lần, chỉ đọc cột Email.
        public async Task<Dictionary<Guid, string?>> GetEmailsByUserIdsAsync(IEnumerable<Guid> userIds)
        {
            Guid[] ids = userIds.Distinct().ToArray();
            if (ids.Length == 0)
            {
                return [];
            }

            return await _context.Users
                .AsNoTracking()
                .Where(user => ids.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.Email);
        }
    }
}
