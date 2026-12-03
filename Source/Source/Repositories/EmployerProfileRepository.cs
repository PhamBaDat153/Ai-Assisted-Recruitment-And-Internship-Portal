using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IEmployerProfileRepository.
    /// </summary>
    public class EmployerProfileRepository : Repository<EmployerProfile>, IEmployerProfileRepository
    {
        public EmployerProfileRepository(AppDbContext context) : base(context)
        {
        }

        // Ghi đè hàm chung: hồ sơ đã xóa mềm được coi như không tồn tại.
        public override async Task<EmployerProfile?> GetByIdAsync(object id)
        {
            EmployerProfile? profile = await _dbSet.FindAsync(id);
            if (profile != null && profile.DeletedAt != null)
            {
                return null;
            }
            return profile;
        }

        // Ghi đè hàm chung: chỉ lấy hồ sơ chưa bị xóa.
        public override async Task<List<EmployerProfile>> GetAllAsync()
        {
            IQueryable<EmployerProfile> query =
                from profile in _dbSet
                where profile.DeletedAt == null
                orderby profile.FullName
                select profile;

            List<EmployerProfile> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy hồ sơ theo tài khoản đăng nhập.
        public async Task<EmployerProfile?> GetByUserIdAsync(Guid userId)
        {
            IQueryable<EmployerProfile> query =
                from profile in _dbSet
                where profile.UserId == userId && profile.DeletedAt == null
                select profile;

            EmployerProfile? result = await query.FirstOrDefaultAsync();
            return result;
        }
    }
}
