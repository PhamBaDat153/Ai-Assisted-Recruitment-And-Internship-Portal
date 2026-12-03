using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IMajorRepository.
    /// </summary>
    public class MajorRepository : Repository<Major>, IMajorRepository
    {
        public MajorRepository(AppDbContext context) : base(context)
        {
        }

        // Tìm theo mã (Code).
        public async Task<Major?> GetByCodeAsync(string code)
        {
            // SQL tương đương: SELECT TOP 1 * FROM Majors WHERE Code = @code
            IQueryable<Major> query =
                from major in _dbSet
                where major.Code == code
                select major;

            Major? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy danh sách đang hoạt động.
        public async Task<List<Major>> GetActiveAsync()
        {
            // SQL tương đương: SELECT * FROM Majors WHERE IsActive = 1 ORDER BY NameVi
            IQueryable<Major> query =
                from major in _dbSet
                where major.IsActive
                orderby major.NameVi
                select major;

            List<Major> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Tìm theo từ khóa trong tên.
        public async Task<List<Major>> SearchAsync(string keyword, int take)
        {
            // Bước 1: lọc theo từ khóa (Contains được dịch sang LIKE '%keyword%').
            IQueryable<Major> query =
                from major in _dbSet
                where major.IsActive
                   && (major.NameVi.Contains(keyword) || (major.NameEn != null && major.NameEn.Contains(keyword)))
                orderby major.NameVi
                select major;

            // Bước 2: chỉ lấy tối đa "take" bản ghi (dùng cho ô gợi ý tìm kiếm).
            List<Major> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }
    }
}
