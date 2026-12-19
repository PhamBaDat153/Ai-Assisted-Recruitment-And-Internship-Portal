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

        // Lọc CV theo tag: CV mặc định, chưa xóa, của sinh viên đang tìm việc, có ít nhất một tag trong danh sách.
        public async Task<List<CV>> GetOpenToWorkDefaultsByTagsAsync(IReadOnlyCollection<Guid> tagIds, int take)
        {
            // SQL: SELECT TOP (@take) cv.* FROM CVs cv JOIN StudentProfiles sp ON sp.Id = cv.StudentProfileId
            //      WHERE cv.IsDefault = 1 AND cv.DeletedAt IS NULL AND sp.IsOpenToWork = 1 AND sp.DeletedAt IS NULL
            //        AND EXISTS (SELECT 1 FROM CVTags t WHERE t.CVId = cv.Id AND t.TagId IN (@tagIds))
            IQueryable<CV> query =
                from cv in _dbSet
                where cv.IsDefault && cv.DeletedAt == null
                   && cv.StudentProfile.IsOpenToWork && cv.StudentProfile.DeletedAt == null
                   && cv.CVTags.Any(link => tagIds.Contains(link.TagId))
                orderby cv.CreatedAt descending
                select cv;

            List<CV> result = await query
                .Include(cv => cv.StudentProfile)
                .Include(cv => cv.CVTags).ThenInclude(link => link.Tag)
                .Take(take)
                .AsNoTracking()
                .ToListAsync();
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

        // CV đã được dùng trong hồ sơ ứng tuyển nào chưa.
        public async Task<bool> IsUsedInApplicationsAsync(Guid cvId)
        {
            bool used = await _context.Applications.AnyAsync(application => application.CVId == cvId);
            return used;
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
