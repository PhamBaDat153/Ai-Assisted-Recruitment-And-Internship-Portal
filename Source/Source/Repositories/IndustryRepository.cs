using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IIndustryRepository.
    /// Kế thừa Repository&lt;Industry&gt; để dùng lại các hàm chung,
    /// chỉ viết thêm các truy vấn riêng của bảng Industries.
    /// </summary>
    public class IndustryRepository : Repository<Industry>, IIndustryRepository
    {
        // Hàm khởi tạo: chuyển AppDbContext lên lớp cha Repository<Industry>.
        public IndustryRepository(AppDbContext context) : base(context)
        {
        }

        // Tìm ngành theo mã (Code).
        public async Task<Industry?> GetByCodeAsync(string code)
        {
            // Bước 1: viết câu truy vấn (tương đương SQL: SELECT * FROM Industries WHERE Code = @code).
            IQueryable<Industry> query =
                from industry in _dbSet
                where industry.Code == code
                select industry;

            // Bước 2: chạy truy vấn, lấy bản ghi đầu tiên hoặc null nếu không có.
            Industry? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy danh sách các ngành đang hoạt động.
        public async Task<List<Industry>> GetActiveAsync()
        {
            // Bước 1: viết câu truy vấn
            // (tương đương SQL: SELECT * FROM Industries WHERE IsActive = 1 ORDER BY NameVi).
            IQueryable<Industry> query =
                from industry in _dbSet
                where industry.IsActive
                orderby industry.NameVi
                select industry;

            // Bước 2: AsNoTracking vì chỉ để hiển thị, không sửa; ToListAsync để chạy truy vấn.
            List<Industry> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
