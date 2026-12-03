using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IUserConsentRepository.
    /// </summary>
    public class UserConsentRepository : Repository<UserConsent>, IUserConsentRepository
    {
        public UserConsentRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy toàn bộ lịch sử đồng ý của người dùng.
        public async Task<List<UserConsent>> GetByUserAsync(Guid userId)
        {
            IQueryable<UserConsent> query =
                from consent in _dbSet
                where consent.UserId == userId
                orderby consent.GrantedAt descending
                select consent;

            List<UserConsent> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy bản ghi mới nhất cho một mục đích.
        public async Task<UserConsent?> GetLatestAsync(Guid userId, byte purpose)
        {
            IQueryable<UserConsent> query =
                from consent in _dbSet
                where consent.UserId == userId && consent.Purpose == purpose
                orderby consent.GrantedAt descending
                select consent;

            UserConsent? result = await query.AsNoTracking().FirstOrDefaultAsync();
            return result;
        }
    }
}
