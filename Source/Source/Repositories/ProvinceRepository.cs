using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IProvinceRepository.
    /// </summary>
    public class ProvinceRepository : Repository<Province>, IProvinceRepository
    {
        public ProvinceRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các tỉnh / thành phố còn sử dụng.
        public async Task<List<Province>> GetActiveAsync()
        {
            // SQL tương đương: SELECT * FROM Provinces WHERE IsActive = 1 ORDER BY Name
            IQueryable<Province> query =
                from province in _dbSet
                where province.IsActive
                orderby province.Name
                select province;

            List<Province> result = await query.AsNoTracking().ToListAsync();
            return result;
        }
    }
}
