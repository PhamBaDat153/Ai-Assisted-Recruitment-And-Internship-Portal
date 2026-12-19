using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IJobPostingRepository.
    /// </summary>
    public class JobPostingRepository : Repository<JobPosting>, IJobPostingRepository
    {
        public JobPostingRepository(AppDbContext context) : base(context)
        {
        }

        // Ghi đè hàm chung: tin đã xóa mềm được coi như không tồn tại.
        public override async Task<JobPosting?> GetByIdAsync(object id)
        {
            JobPosting? posting = await _dbSet.FindAsync(id);
            if (posting != null && posting.DeletedAt != null)
            {
                return null;
            }
            return posting;
        }

        // Ghi đè hàm chung: chỉ lấy tin chưa bị xóa.
        public override async Task<List<JobPosting>> GetAllAsync()
        {
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.DeletedAt == null
                orderby posting.CreatedAt descending
                select posting;

            List<JobPosting> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy tin kèm toàn bộ dữ liệu liên quan để hiển thị trang chi tiết.
        public async Task<JobPosting?> GetDetailAsync(Guid id)
        {
            // Bước 1: lọc theo Id và chưa bị xóa.
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.Id == id && posting.DeletedAt == null
                select posting;

            // Bước 2: nạp các bảng liên quan.
            // "JobPostingSkills.Skill" nghĩa là nạp danh sách kỹ năng của tin, và với mỗi dòng nạp tiếp bảng Skill.
            JobPosting? result = await query
                .Include(nameof(JobPosting.Company))
                .Include(nameof(JobPosting.Industry))
                .Include(nameof(JobPosting.ProvinceCodeNavigation))
                .Include(nameof(JobPosting.WardCodeNavigation))
                .Include(nameof(JobPosting.JobPostingTranslations))
                .Include(nameof(JobPosting.JobPostingSkills) + "." + nameof(JobPostingSkill.Skill))
                .Include(nameof(JobPosting.CreatedByEmployerProfile) + "." + nameof(EmployerProfile.User))
                .FirstOrDefaultAsync();
            return result;
        }

        // Tìm tin cho trang quản trị (không gồm tin nháp vì tin nháp chưa gửi duyệt).
        public async Task<List<JobPosting>> SearchForAdminAsync(byte? status, string? keyword, int take)
        {
            // Bước 1: chỉ lấy tin chưa xóa và không phải nháp.
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.DeletedAt == null && posting.Status != JobPostingStatuses.Draft
                select posting;

            // Bước 2: lọc theo trạng thái nếu có chọn.
            if (status != null)
            {
                query = query.Where(posting => posting.Status == status.Value);
            }

            // Bước 3: lọc theo từ khóa trên tiêu đề (mọi ngôn ngữ) hoặc tên công ty.
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string text = keyword.Trim();
                query = query.Where(posting =>
                    posting.JobPostingTranslations.Any(translation => translation.Title.Contains(text))
                    || posting.Company.NameVi.Contains(text)
                    || (posting.Company.ShortName != null && posting.Company.ShortName.Contains(text)));
            }

            // Bước 4: hàng đợi chờ duyệt xếp tin gửi sớm nhất trước; các trạng thái khác mới nhất trước.
            query = status == JobPostingStatuses.PendingReview
                ? query.OrderBy(posting => posting.UpdatedAt ?? posting.CreatedAt)
                : query.OrderByDescending(posting => posting.UpdatedAt ?? posting.CreatedAt);

            List<JobPosting> result = await query
                .Take(take)
                .Include(nameof(JobPosting.Company))
                .Include(nameof(JobPosting.Industry))
                .Include(nameof(JobPosting.ProvinceCodeNavigation))
                .Include(nameof(JobPosting.JobPostingTranslations))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Đếm tin theo trạng thái (bỏ qua tin đã xóa).
        public async Task<Dictionary<byte, int>> CountByStatusAsync()
        {
            var query =
                from posting in _dbSet
                where posting.DeletedAt == null
                group posting by posting.Status into statusGroup
                select new { Status = statusGroup.Key, Total = statusGroup.Count() };

            Dictionary<byte, int> result = await query.ToDictionaryAsync(row => row.Status, row => row.Total);
            return result;
        }

        // Lấy tất cả tin của một công ty.
        public async Task<List<JobPosting>> GetByCompanyAsync(Guid companyId)
        {
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.CompanyId == companyId && posting.DeletedAt == null
                orderby posting.CreatedAt descending
                select posting;

            List<JobPosting> result = await query
                .Include(nameof(JobPosting.JobPostingTranslations))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Lấy các tin theo trạng thái.
        public async Task<List<JobPosting>> GetByStatusAsync(byte status)
        {
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.Status == status && posting.DeletedAt == null
                orderby posting.UpdatedAt
                select posting;

            List<JobPosting> result = await query
                .Include(nameof(JobPosting.Company))
                .Include(nameof(JobPosting.JobPostingTranslations))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Tìm tin đang đăng theo bộ lọc.
        public async Task<List<JobPosting>> SearchPublishedAsync(
            string? keyword, Guid? industryId, int? provinceCode, byte? jobType, byte? workMode,
            DateOnly today, int skip, int take, IReadOnlyCollection<Guid>? tagIds = null)
        {
            // Bước 1: điều kiện bắt buộc: đang đăng, chưa xóa, còn hạn nộp.
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.Status == JobPostingStatuses.Published
                   && posting.DeletedAt == null
                   && posting.ApplicationDeadline >= today
                select posting;

            // Bước 2: thêm từng điều kiện lọc nếu người dùng có chọn.
            // Truy vấn chưa chạy, mỗi lần gán lại chỉ là nối thêm điều kiện WHERE.
            if (industryId != null)
            {
                query = from posting in query where posting.IndustryId == industryId.Value select posting;
            }
            if (provinceCode != null)
            {
                query = from posting in query where posting.ProvinceCode == provinceCode.Value select posting;
            }
            if (jobType != null)
            {
                query = from posting in query where posting.JobType == jobType.Value select posting;
            }
            if (workMode != null)
            {
                query = from posting in query where posting.WorkMode == workMode.Value select posting;
            }
            if (tagIds != null && tagIds.Count > 0)
            {
                // Tin có ít nhất một tag được chọn (SQL: EXISTS (SELECT 1 FROM JobPostingTags WHERE ... TagId IN (...)))
                query = from posting in query where posting.JobPostingTags.Any(link => tagIds.Contains(link.TagId)) select posting;
            }

            // Bước 3: lọc theo từ khóa trong tiêu đề (tiêu đề nằm ở bảng JobPostingTranslations).
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                // Danh sách Id các tin có tiêu đề chứa từ khóa (SQL: SELECT JobPostingId FROM JobPostingTranslations WHERE Title LIKE ...).
                IQueryable<Guid> matchingIds =
                    from translation in _context.JobPostingTranslations
                    where translation.Title.Contains(keyword)
                    select translation.JobPostingId;

                // Giữ lại các tin có Id nằm trong danh sách trên (SQL: WHERE Id IN (...)).
                query = from posting in query where matchingIds.Contains(posting.Id) select posting;
            }

            // Bước 4: sắp xếp mới đăng trước, rồi phân trang.
            query = from posting in query orderby posting.PublishedAt descending select posting;

            List<JobPosting> result = await query
                .Skip(skip)
                .Take(take)
                .Include(nameof(JobPosting.Company))
                .Include(nameof(JobPosting.ProvinceCodeNavigation))
                .Include(nameof(JobPosting.JobPostingTranslations))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }


        // Tìm tin công khai có tổng số bản ghi, tìm theo tiêu đề / kỹ năng / tên công ty và sắp xếp.
        public async Task<(List<JobPosting> Items, int TotalCount)> SearchPublishedPagedAsync(
            string? keyword,
            Guid? industryId,
            int? provinceCode,
            byte? jobType,
            byte? workMode,
            string? sortBy,
            DateOnly today,
            int page,
            int pageSize,
            IReadOnlyCollection<Guid>? tagIds = null,
            CvMatchCriteria? cvMatch = null)
        {
            // Chế độ "phù hợp với CV": bật khi truyền điều kiện của CV.
            bool matchMode = cvMatch != null;
            Guid[] cvSkillIds = cvMatch?.SkillIds.ToArray() ?? Array.Empty<Guid>();
            Guid[] cvTagIds = cvMatch?.TagIds.ToArray() ?? Array.Empty<Guid>();
            if (matchMode && cvSkillIds.Length == 0 && cvTagIds.Length == 0)
            {
                // CV chưa có kỹ năng hay tag nào thì không có tin nào được coi là phù hợp.
                return (new List<JobPosting>(), 0);
            }

            // Bước 1: điều kiện công khai (đang đăng, chưa xóa mềm, còn hạn nộp, công ty đang hoạt động).
            IQueryable<JobPosting> query = _dbSet
                .AsNoTracking()
                .Where(posting => posting.Status == JobPostingStatuses.Published
                    && posting.DeletedAt == null
                    && posting.ApplicationDeadline >= today
                    && posting.Company.DeletedAt == null);

            // Bước 2: lọc đa tiêu chí.
            if (industryId.HasValue)
            {
                query = query.Where(p => p.IndustryId == industryId.Value);
            }
            if (provinceCode.HasValue)
            {
                query = query.Where(p => p.ProvinceCode == provinceCode.Value);
            }
            if (jobType.HasValue)
            {
                query = query.Where(p => p.JobType == jobType.Value);
            }
            if (workMode.HasValue)
            {
                query = query.Where(p => p.WorkMode == workMode.Value);
            }
            if (tagIds != null && tagIds.Count > 0)
            {
                query = query.Where(p => p.JobPostingTags.Any(link => tagIds.Contains(link.TagId)));
            }

            // Phù hợp với CV: tin có ít nhất một kỹ năng (đang hoạt động) trùng với CV, hoặc một tag trùng với tag của CV.
            if (cvMatch != null)
            {
                query = query.Where(p =>
                    p.JobPostingSkills.Any(js => js.Skill.IsActive && cvSkillIds.Contains(js.SkillId))
                    || p.JobPostingTags.Any(link => cvTagIds.Contains(link.TagId)));

                // Khu vực: cùng tỉnh với sinh viên, hoặc tin làm từ xa (không cần có mặt ở tỉnh nào).
                if (cvMatch.ProvinceCode.HasValue)
                {
                    int cvProvince = cvMatch.ProvinceCode.Value;
                    query = query.Where(p => p.ProvinceCode == cvProvince || p.WorkMode == WorkModes.Remote);
                }

                // Không yêu cầu kinh nghiệm cao hơn mức sinh viên đáp ứng được.
                if (cvMatch.MaxExperienceLevel.HasValue)
                {
                    byte maxLevel = cvMatch.MaxExperienceLevel.Value;
                    query = query.Where(p => p.ExperienceLevel <= maxLevel);
                }
            }

            // Bước 3: tìm kiếm từ khóa theo tiêu đề (VI/EN), tên kỹ năng hoặc tên công ty.
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim();
                query = query.Where(p =>
                    p.JobPostingTranslations.Any(t => t.Title.Contains(kw))
                    || p.JobPostingSkills.Any(js => js.Skill.IsActive && js.Skill.Name.Contains(kw))
                    || p.Company.NameVi.Contains(kw)
                    || (p.Company.NameEn != null && p.Company.NameEn.Contains(kw))
                    || (p.Company.ShortName != null && p.Company.ShortName.Contains(kw)));
            }

            // Bước 4: đếm tổng số kết quả trước khi phân trang.
            int totalCount = await query.CountAsync();
            if (totalCount == 0)
            {
                return (new List<JobPosting>(), 0);
            }

            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            int safePage = Math.Clamp(page, 1, Math.Max(1, totalPages));
            int skip = (safePage - 1) * pageSize;

            // Bước 5: sắp xếp theo lựa chọn của người dùng.
            string normalizedSort = (sortBy ?? "newest").Trim().ToLowerInvariant();
            IOrderedQueryable<JobPosting> orderedQuery = normalizedSort switch
            {
                // Phù hợp nhất (chỉ khi đang lọc theo CV): khớp nhiều kỹ năng BẮT BUỘC trước,
                // rồi tổng số kỹ năng khớp, rồi số tag khớp, cuối cùng là tin mới nhất.
                "match" when matchMode => query
                    .OrderByDescending(p => p.JobPostingSkills.Count(js => js.IsRequired && js.Skill.IsActive && cvSkillIds.Contains(js.SkillId)))
                    .ThenByDescending(p => p.JobPostingSkills.Count(js => js.Skill.IsActive && cvSkillIds.Contains(js.SkillId)))
                    .ThenByDescending(p => p.JobPostingTags.Count(link => cvTagIds.Contains(link.TagId)))
                    .ThenByDescending(p => p.PublishedAt ?? p.CreatedAt),

                "deadline" => query
                    .OrderBy(p => p.ApplicationDeadline)
                    .ThenByDescending(p => p.PublishedAt ?? p.CreatedAt),

                "salary" => query
                    .OrderBy(p => (p.IsSalaryNegotiable || (p.SalaryMin == null && p.SalaryMax == null)) ? 1 : 0)
                    .ThenByDescending(p => p.SalaryMax ?? p.SalaryMin ?? 0m)
                    .ThenByDescending(p => p.PublishedAt ?? p.CreatedAt),

                _ => query
                    .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
                    .ThenByDescending(p => p.CreatedAt)
            };

            // Bước 6: phân trang và nạp dữ liệu hiển thị thẻ tin (dùng SplitQuery tránh nhân bản dòng).
            List<JobPosting> items = await orderedQuery
                .Skip(skip)
                .Take(pageSize)
                .Include(p => p.Company)
                .Include(p => p.Industry)
                .Include(p => p.ProvinceCodeNavigation)
                .Include(p => p.JobPostingTranslations)
                .Include(p => p.JobPostingSkills)
                    .ThenInclude(js => js.Skill)
                .Include(p => p.JobPostingTags)
                .AsSplitQuery()
                .ToListAsync();

            return (items, totalCount);
        }



        // Lấy các tin đang đăng của một công ty.
        public async Task<List<JobPosting>> GetPublishedByCompanyAsync(Guid companyId)
        {
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.CompanyId == companyId
                   && posting.Status == JobPostingStatuses.Published
                   && posting.DeletedAt == null
                select posting;

            // Không dùng AsNoTracking vì service sẽ sửa trạng thái các tin này.
            List<JobPosting> result = await query.ToListAsync();
            return result;
        }

        // Lấy các tin đang đăng nhưng đã quá hạn nộp.
        public async Task<List<JobPosting>> GetPublishedPastDeadlineAsync(DateOnly today)
        {
            IQueryable<JobPosting> query =
                from posting in _dbSet
                where posting.Status == JobPostingStatuses.Published
                   && posting.DeletedAt == null
                   && posting.ApplicationDeadline < today
                select posting;

            // Không dùng AsNoTracking vì service sẽ sửa trạng thái các tin này.
            List<JobPosting> result = await query.ToListAsync();
            return result;
        }
    }
}
