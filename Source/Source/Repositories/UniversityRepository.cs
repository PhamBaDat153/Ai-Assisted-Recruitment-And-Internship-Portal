using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IUniversityRepository.
    /// </summary>
    public class UniversityRepository : Repository<University>, IUniversityRepository
    {
        public UniversityRepository(AppDbContext context) : base(context)
        {
        }

        // Tìm theo mã (Code).
        public async Task<University?> GetByCodeAsync(string code)
        {
            // SQL tương đương: SELECT TOP 1 * FROM Universities WHERE Code = @code
            IQueryable<University> query =
                from university in _dbSet
                where university.Code == code
                select university;

            University? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy danh sách đang hoạt động.
        public async Task<List<University>> GetActiveAsync()
        {
            // SQL tương đương: SELECT * FROM Universities WHERE IsActive = 1 ORDER BY NameVi
            IQueryable<University> query =
                from university in _dbSet
                where university.IsActive
                orderby university.NameVi
                select university;

            List<University> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Tìm theo từ khóa trong tên.
        public async Task<List<University>> SearchAsync(string keyword, int take)
        {
            // Bước 1: lọc theo từ khóa (Contains được dịch sang LIKE '%keyword%').
            IQueryable<University> query =
                from university in _dbSet
                where university.IsActive
                   && (university.NameVi.Contains(keyword) || (university.NameEn != null && university.NameEn.Contains(keyword)))
                orderby university.NameVi
                select university;

            // Bước 2: chỉ lấy tối đa "take" bản ghi (dùng cho ô gợi ý tìm kiếm).
            List<University> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }
    }
}
