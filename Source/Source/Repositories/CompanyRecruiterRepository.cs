using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt ICompanyRecruiterRepository.
    /// </summary>
    public class CompanyRecruiterRepository : Repository<CompanyRecruiter>, ICompanyRecruiterRepository
    {
        public CompanyRecruiterRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy tư cách thành viên hiện tại của nhà tuyển dụng.
        public async Task<CompanyRecruiter?> GetCurrentByEmployerAsync(Guid employerProfileId)
        {
            // "Hiện tại" = JoinStatus là Requested (0) hoặc Active (1).
            IQueryable<CompanyRecruiter> query =
                from recruiter in _dbSet
                where recruiter.EmployerProfileId == employerProfileId
                   && (recruiter.JoinStatus == RecruiterJoinStatuses.Requested
                       || recruiter.JoinStatus == RecruiterJoinStatuses.Active)
                select recruiter;

            CompanyRecruiter? result = await query.Include(nameof(CompanyRecruiter.Company)).FirstOrDefaultAsync();
            return result;
        }

        // Lấy chủ sở hữu đang hoạt động của công ty.
        public async Task<CompanyRecruiter?> GetActiveOwnerAsync(Guid companyId)
        {
            IQueryable<CompanyRecruiter> query =
                from recruiter in _dbSet
                where recruiter.CompanyId == companyId
                   && recruiter.IsOwner
                   && recruiter.JoinStatus == RecruiterJoinStatuses.Active
                select recruiter;

            CompanyRecruiter? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy thành viên của công ty theo trạng thái.
        public async Task<List<CompanyRecruiter>> GetByCompanyAsync(Guid companyId, byte joinStatus)
        {
            IQueryable<CompanyRecruiter> query =
                from recruiter in _dbSet
                where recruiter.CompanyId == companyId && recruiter.JoinStatus == joinStatus
                orderby recruiter.RequestedAt
                select recruiter;

            // Nạp hồ sơ nhà tuyển dụng để hiển thị họ tên, chức danh.
            List<CompanyRecruiter> result = await query
                .Include(nameof(CompanyRecruiter.EmployerProfile))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }
    }
}
