using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IRecruitmentTagRepository.
    /// </summary>
    public class RecruitmentTagRepository : Repository<RecruitmentTag>, IRecruitmentTagRepository
    {
        public RecruitmentTagRepository(AppDbContext context) : base(context)
        {
        }

        // Lấy các tag đang dùng theo thứ tự hiển thị.
        public async Task<List<RecruitmentTag>> GetActiveAsync()
        {
            // SQL: SELECT * FROM RecruitmentTags WHERE IsActive = 1 ORDER BY SortOrder, NameVi
            IQueryable<RecruitmentTag> query =
                from tag in _dbSet
                where tag.IsActive
                orderby tag.SortOrder, tag.NameVi
                select tag;

            return await query.AsNoTracking().ToListAsync();
        }

        // Lấy các tag theo danh sách Id.
        public async Task<List<RecruitmentTag>> GetByIdsAsync(IReadOnlyCollection<Guid> ids)
        {
            if (ids.Count == 0)
            {
                return [];
            }

            IQueryable<RecruitmentTag> query =
                from tag in _dbSet
                where ids.Contains(tag.Id)
                select tag;

            return await query.AsNoTracking().ToListAsync();
        }

        // Lấy tag gắn với một CV qua bảng nối CVTags.
        public async Task<List<RecruitmentTag>> GetByCVAsync(Guid cvId)
        {
            // SQL: SELECT t.* FROM CVTags ct JOIN RecruitmentTags t ON t.Id = ct.TagId WHERE ct.CVId = @cvId
            IQueryable<RecruitmentTag> query =
                from link in _context.CVTags
                where link.CVId == cvId
                orderby link.Tag.SortOrder
                select link.Tag;

            return await query.AsNoTracking().ToListAsync();
        }

        // Lấy tag gắn với một tin qua bảng nối JobPostingTags.
        public async Task<List<RecruitmentTag>> GetByJobPostingAsync(Guid jobPostingId)
        {
            IQueryable<RecruitmentTag> query =
                from link in _context.JobPostingTags
                where link.JobPostingId == jobPostingId
                orderby link.Tag.SortOrder
                select link.Tag;

            return await query.AsNoTracking().ToListAsync();
        }

        // Lấy tag của nhiều CV trong một truy vấn rồi nhóm theo CV.
        public async Task<Dictionary<Guid, List<RecruitmentTag>>> GetByCVsAsync(IReadOnlyCollection<Guid> cvIds)
        {
            if (cvIds.Count == 0)
            {
                return [];
            }

            var rows = await (
                from link in _context.CVTags
                where cvIds.Contains(link.CVId)
                orderby link.Tag.SortOrder
                select new { link.CVId, link.Tag }).AsNoTracking().ToListAsync();

            return rows
                .GroupBy(row => row.CVId)
                .ToDictionary(group => group.Key, group => group.Select(row => row.Tag).ToList());
        }

        // Thay bộ tag của CV. Chỉ đánh dấu thay đổi, nơi gọi phải SaveChangesAsync.
        public async Task ReplaceCVTagsAsync(Guid cvId, IReadOnlyCollection<Guid> tagIds)
        {
            List<CVTag> current = await _context.CVTags.Where(link => link.CVId == cvId).ToListAsync();

            // Bỏ tag không còn chọn, thêm tag mới chọn; tag giữ nguyên thì không đụng tới
            _context.CVTags.RemoveRange(current.Where(link => !tagIds.Contains(link.TagId)));
            foreach (Guid tagId in tagIds.Where(id => current.All(link => link.TagId != id)))
            {
                await _context.CVTags.AddAsync(new CVTag { CVId = cvId, TagId = tagId });
            }
        }

        // Thay bộ tag của tin: gỡ tag bỏ chọn, thêm tag mới. Nơi gọi phải SaveChangesAsync.
        public async Task ReplaceJobPostingTagsAsync(Guid jobPostingId, IReadOnlyCollection<Guid> tagIds)
        {
            List<JobPostingTag> current = await _context.JobPostingTags.Where(link => link.JobPostingId == jobPostingId).ToListAsync();

            _context.JobPostingTags.RemoveRange(current.Where(link => !tagIds.Contains(link.TagId)));
            foreach (Guid tagId in tagIds.Where(id => current.All(link => link.TagId != id)))
            {
                await _context.JobPostingTags.AddAsync(new JobPostingTag { JobPostingId = jobPostingId, TagId = tagId });
            }
        }

        // Luật tag khi nộp hồ sơ: tin có tag thì CV phải có ít nhất một tag trùng.
        public async Task<bool> CVMatchesJobPostingAsync(Guid cvId, Guid jobPostingId)
        {
            // Tin chưa gắn tag: nhận mọi CV
            bool postingHasTags = await _context.JobPostingTags.AnyAsync(link => link.JobPostingId == jobPostingId);
            if (!postingHasTags)
            {
                return true;
            }

            // SQL: EXISTS (SELECT 1 FROM JobPostingTags j JOIN CVTags c ON c.TagId = j.TagId
            //              WHERE j.JobPostingId = @jobPostingId AND c.CVId = @cvId)
            return await (
                from postingTag in _context.JobPostingTags
                join cvTag in _context.CVTags on postingTag.TagId equals cvTag.TagId
                where postingTag.JobPostingId == jobPostingId && cvTag.CVId == cvId
                select cvTag).AnyAsync();
        }
    }
}
