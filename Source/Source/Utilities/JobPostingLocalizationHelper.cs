using System.Globalization;
using Source.Constants;
using Source.Models.Entities;

namespace Source.Utilities
{
    /// <summary>
    /// Hằng số bổ sung khớp với ràng buộc CHECK của bảng dbo.JobPostings.
    /// </summary>
    public static class JobPostingOptionCodes
    {
        // ExperienceLevel: 1 Student, 2 Fresh graduate, 3 Junior, 4 Middle+
        public const byte ExpStudent = 1;
        public const byte ExpFreshGraduate = 2;
        public const byte ExpJunior = 3;
        public const byte ExpMiddlePlus = 4;

        // SalaryPeriod: 1 Month, 2 Hour, 3 Project
        public const byte SalaryPerMonth = 1;
        public const byte SalaryPerHour = 2;
        public const byte SalaryPerProject = 3;
    }

    /// <summary>
    /// Kết quả phân giải nội dung song ngữ cho một tin tuyển dụng (UC-04 & UC-15).
    /// </summary>
    public class ResolvedJobPostingContent
    {
        public string RequestedLanguage { get; init; } = LanguageCodes.Vietnamese;
        public string ActiveLanguage { get; init; } = LanguageCodes.Vietnamese;
        public bool HasVietnamese { get; init; }
        public bool HasEnglish { get; init; }
        public bool FellBackToVietnamese { get; init; }

        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string Requirements { get; init; } = string.Empty;
        public string? Benefits { get; init; }

        public bool IsEnglishActive => string.Equals(ActiveLanguage, LanguageCodes.English, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Bộ tiện ích hiển thị song ngữ VI/EN và định dạng thông tin tin tuyển dụng.
    /// Dùng chung cho cả Nhà tuyển dụng (UC-15) và trang công khai cho Sinh viên (UC-04).
    /// </summary>
    public static class JobPostingLocalizationHelper
    {
        private static readonly CultureInfo ViCulture = new("vi-VN");

        public static string NormalizeLanguage(string? languageCode)
        {
            return string.Equals(languageCode?.Trim(), LanguageCodes.English, StringComparison.OrdinalIgnoreCase)
                ? LanguageCodes.English
                : LanguageCodes.Vietnamese;
        }

        /// <summary>
        /// Lấy nội dung tin theo ngôn ngữ yêu cầu ("vi" hoặc "en").
        /// Tiếng Việt luôn là bản bắt buộc; nếu yêu cầu "en" nhưng tin chưa có bản dịch tiếng Anh sẽ tự động lùi về tiếng Việt.
        /// </summary>
        public static ResolvedJobPostingContent ResolveContent(JobPosting posting, string? requestedLanguage = null)
        {
            string normalizedRequested = NormalizeLanguage(requestedLanguage);

            JobPostingTranslation? vi = posting.JobPostingTranslations.FirstOrDefault(t =>
                string.Equals(t.LanguageCode, LanguageCodes.Vietnamese, StringComparison.OrdinalIgnoreCase));

            JobPostingTranslation? en = posting.JobPostingTranslations.FirstOrDefault(t =>
                string.Equals(t.LanguageCode, LanguageCodes.English, StringComparison.OrdinalIgnoreCase));

            bool useEnglish = normalizedRequested == LanguageCodes.English && en != null;
            JobPostingTranslation? selected = useEnglish ? en : (vi ?? en);

            return new ResolvedJobPostingContent
            {
                RequestedLanguage = normalizedRequested,
                ActiveLanguage = useEnglish ? LanguageCodes.English : LanguageCodes.Vietnamese,
                HasVietnamese = vi != null,
                HasEnglish = en != null,
                FellBackToVietnamese = normalizedRequested == LanguageCodes.English && en == null,
                Title = selected?.Title ?? "(Chưa có tiêu đề)",
                Description = selected?.Description ?? string.Empty,
                Requirements = selected?.Requirements ?? string.Empty,
                Benefits = selected?.Benefits
            };
        }

        public static string GetJobTypeLabel(byte jobType, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return jobType switch
            {
                JobTypes.Internship => isEn ? "Internship" : "Thực tập",
                JobTypes.FullTime => isEn ? "Full-time" : "Toàn thời gian",
                JobTypes.PartTime => isEn ? "Part-time" : "Bán thời gian",
                _ => isEn ? "Other" : "Khác"
            };
        }

        public static string GetWorkModeLabel(byte workMode, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return workMode switch
            {
                WorkModes.OnSite => isEn ? "On-site" : "Tại văn phòng",
                WorkModes.Remote => isEn ? "Remote" : "Làm việc từ xa",
                WorkModes.Hybrid => isEn ? "Hybrid" : "Linh hoạt (Hybrid)",
                _ => isEn ? "Other" : "Khác"
            };
        }

        public static string GetExperienceLevelLabel(byte experienceLevel, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return experienceLevel switch
            {
                JobPostingOptionCodes.ExpStudent => isEn ? "Student" : "Sinh viên",
                JobPostingOptionCodes.ExpFreshGraduate => isEn ? "Fresh graduate" : "Mới tốt nghiệp",
                JobPostingOptionCodes.ExpJunior => isEn ? "Junior" : "Junior (1–2 năm)",
                JobPostingOptionCodes.ExpMiddlePlus => isEn ? "Middle+" : "Middle trở lên",
                _ => isEn ? "Not specified" : "Chưa xác định"
            };
        }

        public static string GetSalaryPeriodLabel(byte? salaryPeriod, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return salaryPeriod switch
            {
                JobPostingOptionCodes.SalaryPerMonth => isEn ? "month" : "tháng",
                JobPostingOptionCodes.SalaryPerHour => isEn ? "hour" : "giờ",
                JobPostingOptionCodes.SalaryPerProject => isEn ? "project" : "dự án",
                _ => isEn ? "month" : "tháng"
            };
        }

        public static string FormatSalary(JobPosting posting, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            if (posting.IsSalaryNegotiable || (!posting.SalaryMin.HasValue && !posting.SalaryMax.HasValue))
            {
                return isEn ? "Negotiable" : "Thỏa thuận";
            }

            string period = GetSalaryPeriodLabel(posting.SalaryPeriod, lang);
            string FormatAmount(decimal amount) => amount.ToString("#,##0", ViCulture);

            if (posting.SalaryMin.HasValue && posting.SalaryMax.HasValue)
            {
                if (posting.SalaryMin.Value == posting.SalaryMax.Value)
                {
                    return $"{FormatAmount(posting.SalaryMin.Value)} VND / {period}";
                }
                return $"{FormatAmount(posting.SalaryMin.Value)} – {FormatAmount(posting.SalaryMax.Value)} VND / {period}";
            }

            if (posting.SalaryMin.HasValue)
            {
                return isEn
                    ? $"From {FormatAmount(posting.SalaryMin.Value)} VND / {period}"
                    : $"Từ {FormatAmount(posting.SalaryMin.Value)} VND / {period}";
            }

            return isEn
                ? $"Up to {FormatAmount(posting.SalaryMax!.Value)} VND / {period}"
                : $"Lên đến {FormatAmount(posting.SalaryMax!.Value)} VND / {period}";
        }

        public static (string Label, string BadgeClass) GetStatusMeta(byte status)
        {
            return status switch
            {
                JobPostingStatuses.Draft => ("Bản nháp", "text-bg-secondary"),
                JobPostingStatuses.PendingReview => ("Chờ duyệt", "text-bg-warning"),
                JobPostingStatuses.Published => ("Đang đăng", "text-bg-success"),
                JobPostingStatuses.Rejected => ("Bị từ chối", "text-bg-danger"),
                JobPostingStatuses.Closed => ("Đã đóng", "text-bg-dark"),
                JobPostingStatuses.Expired => ("Hết hạn", "text-bg-secondary"),
                _ => ("Không xác định", "text-bg-light")
            };
        }

        public static string GetClosedReasonLabel(byte? closedReason, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return closedReason switch
            {
                JobPostingClosedReasons.Manual => isEn ? "Closed by employer" : "Nhà tuyển dụng tự đóng",
                JobPostingClosedReasons.DeadlinePassed => isEn ? "Application deadline passed" : "Đã quá hạn nộp hồ sơ",
                JobPostingClosedReasons.CompanySuspended => isEn ? "Company suspended" : "Công ty đang bị đình chỉ",
                _ => isEn ? "Closed" : "Đã ngừng tuyển"
            };
        }

        public static (string Label, string BadgeClass) GetReviewDecisionMeta(byte decision)
        {
            return decision switch
            {
                JobPostingReviewDecisions.Submitted => ("Đã gửi duyệt", "text-bg-info"),
                JobPostingReviewDecisions.Approved => ("Đã phê duyệt", "text-bg-success"),
                JobPostingReviewDecisions.Rejected => ("Bị từ chối", "text-bg-danger"),
                _ => ("Khác", "text-bg-secondary")
            };
        }

        public static string GetProficiencyLabel(byte? level, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return level switch
            {
                1 => isEn ? "Lv.1 – Basic" : "Mức 1 – Cơ bản",
                2 => isEn ? "Lv.2 – Elementary" : "Mức 2 – Làm quen",
                3 => isEn ? "Lv.3 – Intermediate" : "Mức 3 – Thành thạo",
                4 => isEn ? "Lv.4 – Advanced" : "Mức 4 – Nâng cao",
                5 => isEn ? "Lv.5 – Expert" : "Mức 5 – Chuyên gia",
                _ => isEn ? "Any level" : "Không yêu cầu mức"
            };
        }

        public static string GetIndustryName(Industry? industry, string lang = LanguageCodes.Vietnamese)
        {
            if (industry == null)
            {
                return "—";
            }

            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return isEn && !string.IsNullOrWhiteSpace(industry.NameEn) ? industry.NameEn : industry.NameVi;
        }

        public static string GetTagName(RecruitmentTag tag, string lang = LanguageCodes.Vietnamese)
        {
            bool isEn = NormalizeLanguage(lang) == LanguageCodes.English;
            return isEn && !string.IsNullOrWhiteSpace(tag.NameEn) ? tag.NameEn : tag.NameVi;
        }
    }
}