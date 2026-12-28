using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Utilities;

namespace Source.Models.ViewModels
{
    /// <summary>
    /// Dữ liệu hiển thị một thẻ việc làm trên trang danh sách công khai (/Jobs).
    /// </summary>
    public class PublicJobCardViewModel
    {
        public Guid Id { get; init; }
        public Guid CompanyId { get; init; }
        public string Title { get; init; } = string.Empty;
        public string CompanyName { get; init; } = string.Empty;
        public string CompanyInitials { get; init; } = "DN";
        public string? CompanyLogoUrl { get; init; }
        public string IndustryName { get; init; } = "—";
        public string ProvinceName { get; init; } = "—";
        public string JobTypeLabel { get; init; } = string.Empty;
        public string WorkModeLabel { get; init; } = string.Empty;
        public string SalaryDisplay { get; init; } = string.Empty;
        public DateOnly ApplicationDeadline { get; init; }
        public DateTime? PublishedAt { get; init; }
        public bool HasEnglishTranslation { get; init; }
        public List<string> HighlightSkills { get; init; } = new();
        public int ExtraSkillCount { get; init; }

        // Độ phù hợp với CV mặc định (chỉ có khi đang lọc theo CV; null nếu không).
        public CvMatchInfo? CvMatch { get; init; }

        private const int MaxVisibleSkills = 3;

        // Dựng thẻ từ tin đã nạp kèm công ty, ngành, tỉnh, nội dung và kỹ năng (SearchPagedAsync).
        public static PublicJobCardViewModel From(JobPosting posting, string lang, CvMatchInfo? cvMatch = null)
        {
            ResolvedJobPostingContent content = JobPostingLocalizationHelper.ResolveContent(posting, lang);
            string companyName = lang == LanguageCodes.English && !string.IsNullOrWhiteSpace(posting.Company?.NameEn)
                ? posting.Company.NameEn
                : (posting.Company?.NameVi ?? "Doanh nghiệp");

            List<string> orderedSkills = posting.JobPostingSkills
                .Where(js => js.Skill != null && js.Skill.IsActive)
                .OrderByDescending(js => js.IsRequired)
                .ThenBy(js => js.Skill.Name)
                .Select(js => js.Skill.Name)
                .ToList();

            return new PublicJobCardViewModel
            {
                Id = posting.Id,
                CompanyId = posting.CompanyId,
                Title = content.Title,
                CompanyName = companyName,
                CompanyInitials = PublicJobDetailViewModel.BuildInitials(posting.Company?.ShortName ?? companyName),
                CompanyLogoUrl = posting.Company?.LogoUrl,
                IndustryName = JobPostingLocalizationHelper.GetIndustryName(posting.Industry, lang),
                ProvinceName = posting.ProvinceCodeNavigation?.Name ?? "—",
                JobTypeLabel = JobPostingLocalizationHelper.GetJobTypeLabel(posting.JobType, lang),
                WorkModeLabel = JobPostingLocalizationHelper.GetWorkModeLabel(posting.WorkMode, lang),
                SalaryDisplay = JobPostingLocalizationHelper.FormatSalary(posting, lang),
                ApplicationDeadline = posting.ApplicationDeadline,
                PublishedAt = posting.PublishedAt,
                HasEnglishTranslation = content.HasEnglish,
                HighlightSkills = orderedSkills.Take(MaxVisibleSkills).ToList(),
                ExtraSkillCount = Math.Max(0, orderedSkills.Count - MaxVisibleSkills),
                CvMatch = cvMatch
            };
        }
    }

    /// <summary>
    /// Mức khớp giữa một tin và CV mặc định của sinh viên, dùng để hiện badge trên thẻ việc làm.
    /// </summary>
    public class CvMatchInfo
    {
        public int MatchedSkillCount { get; init; }
        public int TotalSkillCount { get; init; }
        public int MatchedRequiredCount { get; init; }
        public int RequiredSkillCount { get; init; }
        public int MatchedTagCount { get; init; }

        // Tên các kỹ năng khớp (bắt buộc trước) để hiện trong tooltip.
        public List<string> MatchedSkillNames { get; init; } = new();

        // Tính mức khớp của một tin với CV (trên dữ liệu đã nạp của thẻ tin).
        public static CvMatchInfo From(JobPosting posting, CvMatchProfile cvData)
        {
            List<JobPostingSkill> activeSkills = posting.JobPostingSkills
                .Where(js => js.Skill != null && js.Skill.IsActive)
                .ToList();
            List<JobPostingSkill> matched = activeSkills
                .Where(js => cvData.SkillIds.Contains(js.SkillId))
                .OrderByDescending(js => js.IsRequired)
                .ThenBy(js => js.Skill.Name)
                .ToList();

            return new CvMatchInfo
            {
                MatchedSkillCount = matched.Count,
                TotalSkillCount = activeSkills.Count,
                MatchedRequiredCount = matched.Count(js => js.IsRequired),
                RequiredSkillCount = activeSkills.Count(js => js.IsRequired),
                MatchedTagCount = posting.JobPostingTags.Count(link => cvData.TagIds.Contains(link.TagId)),
                MatchedSkillNames = matched.Select(js => js.Skill.Name).ToList()
            };
        }
    }

    /// <summary>
    /// ViewModel trang Danh sách & Tìm kiếm việc làm công khai (Task 48 & Task 50).
    /// </summary>
    public class PublicJobIndexViewModel
    {
        // Bộ lọc hiện tại
        public string? Keyword { get; init; }
        public Guid? IndustryId { get; init; }
        public int? ProvinceCode { get; init; }
        public byte? JobType { get; init; }
        public byte? WorkMode { get; init; }
        public Guid? TagId { get; init; }
        public string SortBy { get; init; } = "newest";
        public string Language { get; init; } = LanguageCodes.Vietnamese;

        // Lọc "Phù hợp với CV mặc định"
        public bool MatchCv { get; init; }

        // true khi người xem là sinh viên đã đăng nhập (mới hiện công tắc lọc theo CV).
        public bool IsStudent { get; init; }

        // Tiêu chí suy ra từ CV mặc định của sinh viên; null nếu chưa có CV nào.
        public Source.Models.Search.CvMatchProfile? CvProfile { get; init; }

        // Các tiêu chí phụ đang bật khi lọc theo CV.
        public bool CvUseRegion { get; init; }
        public bool CvUseExperience { get; init; }

        // Phân trang
        public int CurrentPage { get; init; } = 1;
        public int PageSize { get; init; } = 12;
        public int TotalCount { get; init; }
        public int TotalPages => TotalCount <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

        // Dữ liệu hiển thị & dropdown bộ lọc
        public List<PublicJobCardViewModel> Jobs { get; init; } = new();
        public List<Industry> Industries { get; init; } = new();
        public List<Province> Provinces { get; init; } = new();
        public List<RecruitmentTag> Tags { get; init; } = new();

        // Ngành và tỉnh đang có tin, hiện dưới danh sách khi chưa lọc; null thì không hiện.
        public LandingTopics? Topics { get; init; }

        public bool HasActiveFilters =>
            !string.IsNullOrWhiteSpace(Keyword)
            || IndustryId.HasValue
            || ProvinceCode.HasValue
            || JobType.HasValue
            || WorkMode.HasValue
            || TagId.HasValue
            || MatchCv;

        public bool IsEnglish => string.Equals(Language, LanguageCodes.English, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Dữ liệu khối AI so sánh CV với tin trên trang chi tiết việc làm.
    /// </summary>
    public class JobCvMatchViewModel
    {
        public bool IsAuthenticated { get; init; }
        public bool IsStudent { get; init; }
        public bool AllowAIProcessing { get; init; }

        // Các CV của sinh viên (để chọn CV so sánh) và CV đang chọn.
        public List<CV> Cvs { get; init; } = new();
        public CV? SelectedCv { get; init; }

        // Kết quả so sánh mới nhất của CV đang chọn với tin; null nếu chưa so sánh.
        public Source.Services.Interfaces.CvJobMatchSnapshot? Latest { get; init; }

        // Tin hoặc CV đã thay đổi sau lần so sánh gần nhất.
        public bool IsStale { get; init; }

        // Mức phù hợp AI tối thiểu nhà tuyển dụng đặt (null = không yêu cầu) và trạng thái từng CV so với mức đó.
        public byte? MinAiMatchScore { get; init; }
        public Dictionary<Guid, Source.Services.CvApplyGate> ApplyGates { get; init; } = new();

        public Source.Services.CvApplyGate? GateFor(Guid cvId) => ApplyGates.TryGetValue(cvId, out var gate) ? gate : null;

        // Luật tag: CV có ít nhất một tag trùng với tin (tin chưa gắn tag thì mọi CV đều đạt). Khóa là CVId.
        public Dictionary<Guid, bool> TagMatches { get; init; } = new();

        public bool TagMatchesFor(Guid cvId) => !TagMatches.TryGetValue(cvId, out bool ok) || ok;

        public bool CanAnalyze => IsStudent && AllowAIProcessing && !string.IsNullOrWhiteSpace(SelectedCv?.ParsedText);

        // Nhãn và màu theo thang điểm 0-100.
        public static (string Label, string Css) Rate(int score) => score switch
        {
            >= 80 => ("Rất phù hợp", "is-high"),
            >= 60 => ("Phù hợp", "is-good"),
            >= 40 => ("Phù hợp một phần", "is-mid"),
            _ => ("Chưa phù hợp", "is-low")
        };
    }

    /// <summary>
    /// ViewModel trang Chi tiết việc làm công khai (Task 49 & Task 46).
    /// </summary>
    public class PublicJobDetailViewModel
    {
        public JobPosting Posting { get; init; } = null!;
        public Company Company { get; init; } = null!;
        public ResolvedJobPostingContent Content { get; init; } = null!;
        public List<RecruitmentTag> Tags { get; init; } = new();

        public bool IsOpenForApplications { get; init; }
        public string? ClosedBannerMessage { get; init; }

        public string CompanyInitials { get; init; } = "DN";
        public string CompanyDisplayName { get; init; } = string.Empty;
        public string CompanyIndustryName { get; init; } = "—";
        public string? CompanySizeLabel { get; init; }
        public string CompanyAddressDisplay { get; init; } = "—";
        public string JobAddressDisplay { get; init; } = "—";

        // Khối "Mức độ phù hợp với CV" (AI so sánh CV với tin).
        public JobCvMatchViewModel CvMatch { get; init; } = new();
        public Guid? ApplicationId { get; init; }

        public static string BuildInitials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "DN";
            }

            string[] parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                return parts[0].Length >= 2
                    ? parts[0][..2].ToUpperInvariant()
                    : parts[0].ToUpperInvariant();
            }

            return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
        }

        public static string? GetCompanySizeLabel(byte size, string lang)
        {
            bool isEn = JobPostingLocalizationHelper.NormalizeLanguage(lang) == LanguageCodes.English;
            return size switch
            {
                1 => isEn ? "Under 50 employees" : "Dưới 50 nhân viên",
                2 => isEn ? "50 – 199 employees" : "50 – 199 nhân viên",
                3 => isEn ? "200 – 499 employees" : "200 – 499 nhân viên",
                4 => isEn ? "500 – 999 employees" : "500 – 999 nhân viên",
                5 => isEn ? "1,000+ employees" : "Trên 1.000 nhân viên",
                _ => null
            };
        }
    }
}
