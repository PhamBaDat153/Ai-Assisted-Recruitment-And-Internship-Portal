using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt ICompanyVerificationRepository.
    /// </summary>
    public class CompanyVerificationRepository : Repository<CompanyVerification>, ICompanyVerificationRepository
    {
        public CompanyVerificationRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy lịch sử duyệt của một công ty.
        public async Task<List<CompanyVerification>> GetByCompanyAsync(Guid companyId)
        {
            IQueryable<CompanyVerification> query =
                from verification in _dbSet
                where verification.CompanyId == companyId
                orderby verification.SubmittedAt descending
                select verification;

            // Nạp thêm người duyệt để hiển thị tên quản trị viên.
            List<CompanyVerification> result = await query
                .Include(nameof(CompanyVerification.ReviewedByUser))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
