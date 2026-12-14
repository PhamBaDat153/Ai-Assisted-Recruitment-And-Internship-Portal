using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt ICVRepository.
    /// </summary>
    public class CVRepository : Repository<CV>, ICVRepository
    {
        public CVRepository(AppDbContext context) : base(context)
        {
        }

        // Ghi đè hàm chung: CV đã xóa mềm được coi như không tồn tại.
        public override async Task<CV?> GetByIdAsync(object id)
        {
            CV? cv = await _dbSet.FindAsync(id);
            if (cv != null && cv.DeletedAt != null)
            {
                return null;
            }
            return cv;
        }

        // Ghi đè hàm chung: chỉ lấy CV chưa bị xóa.
        public override async Task<List<CV>> GetAllAsync()
        {
            IQueryable<CV> query =
                from cv in _dbSet
                where cv.DeletedAt == null
                orderby cv.CreatedAt descending
                select cv;

            List<CV> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy các CV của một sinh viên.
        public async Task<List<CV>> GetByStudentAsync(Guid studentProfileId)
        {
            IQueryable<CV> query =
                from cv in _dbSet
                where cv.StudentProfileId == studentProfileId && cv.DeletedAt == null
                orderby cv.CreatedAt descending
                select cv;

            List<CV> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy CV mặc định của sinh viên.
        public async Task<CV?> GetDefaultAsync(Guid studentProfileId)
        {
            IQueryable<CV> query =
                from cv in _dbSet
                where cv.StudentProfileId == studentProfileId && cv.IsDefault && cv.DeletedAt == null
                select cv;

            CV? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Tìm CV trùng tệp.
        public async Task<CV?> GetByFileHashAsync(Guid studentProfileId, string fileHashSha256)
        {
            IQueryable<CV> query =
                from cv in _dbSet
                where cv.StudentProfileId == studentProfileId
                   && cv.FileHashSha256 == fileHashSha256
                   && cv.DeletedAt == null
                select cv;

            CV? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy các CV chờ phân tích.
        public async Task<List<CV>> GetPendingParseAsync(int take)
        {
            IQueryable<CV> query =
                from cv in _dbSet
                where cv.ParseStatus == CVParseStatuses.Pending
                   && cv.DeletedAt == null
                   && cv.StudentProfile.AllowAIProcessing
                orderby cv.CreatedAt
                select cv;

            List<CV> result = await query.Take(take).AsNoTracking().ToListAsync();
            return result;
        }
    }
}
