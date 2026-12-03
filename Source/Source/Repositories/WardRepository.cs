using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IWardRepository.
    /// </summary>
    public class WardRepository : Repository<Ward>, IWardRepository
    {
        public WardRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các phường / xã còn sử dụng của một tỉnh.
        public async Task<List<Ward>> GetActiveByProvinceAsync(int provinceCode)
        {
            // SQL tương đương: SELECT * FROM Wards WHERE ProvinceCode = @provinceCode AND IsActive = 1 ORDER BY Name
            IQueryable<Ward> query =
                from ward in _dbSet
                where ward.ProvinceCode == provinceCode && ward.IsActive
                orderby ward.Name
                select ward;

            List<Ward> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
