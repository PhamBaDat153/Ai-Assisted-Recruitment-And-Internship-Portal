using Source.Constants;
using Source.Models.Entities;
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

        public bool HasActiveFilters =>
            !string.IsNullOrWhiteSpace(Keyword)
            || IndustryId.HasValue
            || ProvinceCode.HasValue
            || JobType.HasValue
            || WorkMode.HasValue
            || TagId.HasValue;

        public bool IsEnglish => string.Equals(Language, LanguageCodes.English, StringComparison.OrdinalIgnoreCase);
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