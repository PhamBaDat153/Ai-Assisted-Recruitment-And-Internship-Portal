using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ILandingPageService. Chỉ đọc dữ liệu.
    /// </summary>
    public class LandingPageService(
        AppDbContext db,
        IJobPostingService jobPostingService,
        IStudentProfileService studentProfileService,
        ICvMatchProfileService cvMatchProfileService) : ILandingPageService
    {
        private const int LatestJobCount = 6;
        private const int HighlightJobCount = 3;
        private const int CompanyCount = 4;
        private const int CompanyPageSize = 24;

        // Gom dữ liệu trang chủ: số liệu, tin mới, công ty đang tuyển và tin nổi bật.
        // Sinh viên có CV thì tin nổi bật là tin hợp CV, còn lại là tin sắp hết hạn.
        public async Task<LandingPageViewModel> GetAsync(Guid? studentUserId, bool isAuthenticated)
        {
            IQueryable<JobPosting> open = OpenJobs();

            (List<JobPosting> latest, int openCount) = await SearchAsync("newest", LatestJobCount);
            (LandingCvState cvState, List<PublicJobCardViewModel> highlights) = await LoadCvMatchesAsync(studentUserId, isAuthenticated);
            if (cvState != LandingCvState.Matched)
            {
                (List<JobPosting> closing, _) = await SearchAsync("deadline", HighlightJobCount);
                highlights = closing.Select(posting => PublicJobCardViewModel.From(posting, LanguageCodes.Vietnamese)).ToList();
            }

            return new LandingPageViewModel
            {
                OpenJobCount = openCount,
                VerifiedCompanyCount = await db.Companies.CountAsync(company =>
                    company.VerificationStatus == CompanyVerificationStatuses.Approved && company.DeletedAt == null),
                StudentCount = await db.StudentProfiles.CountAsync(profile => profile.User.DeletedAt == null),
                ApplicationCount = await db.Applications.CountAsync(),

                Topics = await GetTopicsAsync(),
                HasRemoteJobs = await open.AnyAsync(posting => posting.WorkMode == WorkModes.Remote),

                LatestJobs = latest.Select(posting => PublicJobCardViewModel.From(posting, LanguageCodes.Vietnamese)).ToList(),
                HiringCompanies = await LoadCompaniesAsync(open),

                HighlightJobs = highlights,
                HighlightsMatchCv = cvState == LandingCvState.Matched,
                CvState = cvState
            };
        }

        // Đếm số tin đang mở theo ngành và theo tỉnh, nhiều tin xếp trước.
        public async Task<LandingTopics> GetTopicsAsync()
        {
            var industries = await OpenJobs()
                .GroupBy(posting => new { posting.IndustryId, posting.Industry.NameVi })
                .Select(group => new { group.Key.IndustryId, group.Key.NameVi, Count = group.Count() })
                .OrderByDescending(row => row.Count)
                .ThenBy(row => row.NameVi)
                .ToListAsync();
            var provinces = await OpenJobs()
                .GroupBy(posting => new { posting.ProvinceCode, posting.ProvinceCodeNavigation.Name })
                .Select(group => new { group.Key.ProvinceCode, group.Key.Name, Count = group.Count() })
                .OrderByDescending(row => row.Count)
                .ThenBy(row => row.Name)
                .ToListAsync();
            return new LandingTopics(
                industries.Select(row => new LandingIndustryItem(row.IndustryId, row.NameVi, row.Count)).ToList(),
                provinces.Select(row => new LandingProvinceItem(row.ProvinceCode, row.Name, row.Count)).ToList());
        }

        // Danh sách tin đang mở cho sitemap.xml.
        public Task<List<OpenJobLink>> GetOpenJobLinksAsync() =>
            OpenJobs()
                .OrderByDescending(posting => posting.PublishedAt)
                .Select(posting => new OpenJobLink(posting.Id, posting.PublishedAt ?? posting.CreatedAt))
                .ToListAsync();

        // Danh bạ công ty đã xác minh, phân trang; công ty nhiều tin đang mở xếp trước.
        public async Task<CompanyDirectoryViewModel> GetCompanyDirectoryAsync(int page)
        {
            IQueryable<JobPosting> open = OpenJobs();
            IQueryable<Company> verified = db.Companies.AsNoTracking().Where(company =>
                company.VerificationStatus == CompanyVerificationStatuses.Approved && company.DeletedAt == null);

            int total = await verified.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)CompanyPageSize));
            page = Math.Clamp(page, 1, totalPages);

            var rows = await verified
                .Select(company => new
                {
                    company.Id,
                    company.NameVi,
                    company.ShortName,
                    company.LogoUrl,
                    Industry = company.Industry.NameVi,
                    Province = company.ProvinceCodeNavigation.Name,
                    OpenJobs = open.Count(posting => posting.CompanyId == company.Id)
                })
                .OrderByDescending(row => row.OpenJobs)
                .ThenBy(row => row.NameVi)
                .ThenBy(row => row.Id)
                .Skip((page - 1) * CompanyPageSize)
                .Take(CompanyPageSize)
                .ToListAsync();

            return new CompanyDirectoryViewModel(
                rows.Select(row => new CompanyDirectoryItem(
                    row.NameVi,
                    PublicJobDetailViewModel.BuildInitials(row.ShortName ?? row.NameVi),
                    row.LogoUrl,
                    row.Industry,
                    row.Province,
                    row.OpenJobs)).ToList(),
                total, page, totalPages);
        }

        // Cùng điều kiện và cùng mốc ngày với trang tìm việc, để số tin ở các trang luôn khớp nhau.
        private IQueryable<JobPosting> OpenJobs()
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
            return db.JobPostings.AsNoTracking().Where(posting =>
                posting.Status == JobPostingStatuses.Published
                && posting.DeletedAt == null
                && posting.ApplicationDeadline >= today
                && posting.Company.DeletedAt == null);
        }

        // Gọi tắt tìm kiếm tin: không lọc, chỉ chọn cách sắp xếp và số lượng.
        private Task<(List<JobPosting> Items, int TotalCount)> SearchAsync(string sortBy, int size, CvMatchCriteria? cvMatch = null) =>
            jobPostingService.SearchPagedAsync(null, null, null, null, null, sortBy, 1, size, null, cvMatch);

        // Tin khớp CV mặc định, dùng đúng bộ lọc "Phù hợp với CV mặc định" của trang tìm việc.
        // Cách chạy: xác định người xem đang ở tình huống nào (khách, chưa có CV, CV chưa có dữ liệu...) rồi mới tìm tin phù hợp.
        private async Task<(LandingCvState State, List<PublicJobCardViewModel> Jobs)> LoadCvMatchesAsync(Guid? studentUserId, bool isAuthenticated)
        {
            List<PublicJobCardViewModel> none = new();
            if (studentUserId is not { } userId)
            {
                return (isAuthenticated ? LandingCvState.NotStudent : LandingCvState.Guest, none);
            }

            StudentProfile? profile = await studentProfileService.GetByUserIdAsync(userId);
            CvMatchProfile? cv = profile == null ? null : await cvMatchProfileService.BuildAsync(profile);
            if (cv == null)
            {
                return (LandingCvState.NoCv, none);
            }
            if (!cv.HasMatchingData)
            {
                return (LandingCvState.NoCvData, none);
            }

            (List<JobPosting> matched, _) = await SearchAsync("match", HighlightJobCount, cv.ToCriteria(useRegion: true, useExperience: true));
            return matched.Count == 0
                ? (LandingCvState.NoMatch, none)
                : (LandingCvState.Matched, matched
                    .Select(posting => PublicJobCardViewModel.From(posting, LanguageCodes.Vietnamese, CvMatchInfo.From(posting, cv)))
                    .ToList());
        }

        // Các công ty có nhiều tin đang mở nhất.
        private async Task<List<LandingCompanyItem>> LoadCompaniesAsync(IQueryable<JobPosting> open)
        {
            var rows = await open
                .GroupBy(posting => posting.CompanyId)
                .Select(group => new { CompanyId = group.Key, Count = group.Count() })
                .Join(db.Companies, row => row.CompanyId, company => company.Id, (row, company) => new
                {
                    company.NameVi,
                    company.ShortName,
                    company.LogoUrl,
                    Industry = company.Industry.NameVi,
                    row.Count
                })
                .OrderByDescending(row => row.Count)
                .ThenBy(row => row.NameVi)
                .Take(CompanyCount)
                .ToListAsync();
            return rows.Select(row => new LandingCompanyItem(
                row.NameVi,
                PublicJobDetailViewModel.BuildInitials(row.ShortName ?? row.NameVi),
                row.LogoUrl,
                row.Industry,
                row.Count)).ToList();
        }
    }
}
