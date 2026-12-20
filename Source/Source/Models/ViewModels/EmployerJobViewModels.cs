using System.ComponentModel.DataAnnotations;
using Source.Constants;
using Source.Models.Entities;
using Source.Utilities;

namespace Source.Models.ViewModels
{
    public class EmployerJobIndexViewModel
    {
        public string CompanyName { get; set; } = string.Empty;
        public byte? StatusFilter { get; set; }
        public string? Keyword { get; set; }

        public int TotalCount { get; set; }
        public int PublishedCount { get; set; }
        public int PendingReviewCount { get; set; }
        public int DraftOrRejectedCount { get; set; }
        public int ClosedOrExpiredCount { get; set; }

        public List<EmployerJobListItemViewModel> Items { get; set; } = new();
    }

    public class EmployerJobListItemViewModel
    {
        public Guid Id { get; set; }
        public string TitleVi { get; set; } = string.Empty;
        public string? TitleEn { get; set; }
        public bool HasEnglish => !string.IsNullOrWhiteSpace(TitleEn);

        public string IndustryName { get; set; } = "—";
        public string ProvinceName { get; set; } = "—";
        public byte JobType { get; set; }
        public byte WorkMode { get; set; }
        public byte Status { get; set; }

        public string SalaryDisplay { get; set; } = string.Empty;
        public short Headcount { get; set; }
        public int ViewCount { get; set; }
        public DateOnly ApplicationDeadline { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }

        public bool CanEdit => Status == JobPostingStatuses.Draft || Status == JobPostingStatuses.Rejected;
        public bool CanSubmitForReview => Status == JobPostingStatuses.Draft || Status == JobPostingStatuses.Rejected;
        public bool CanClose => Status == JobPostingStatuses.Published;
    }

    public class EmployerJobSkillInputModel
    {
        public Guid SkillId { get; set; }
        public string SkillName { get; set; } = string.Empty;
        public bool IsRequired { get; set; } = true;
        public byte? MinProficiencyLevel { get; set; }
    }

    public class EmployerJobFormViewModel
    {
        public Guid? Id { get; set; }
        public bool IsEdit => Id.HasValue;
        public byte CurrentStatus { get; set; } = JobPostingStatuses.Draft;
        public string? LatestRejectionReason { get; set; }
        public bool HasExistingEnglish { get; set; }

        /// <summary>
        /// "draft" (Lưu nháp) hoặc "submit" (Lưu và gửi Admin kiểm duyệt).
        /// </summary>
        public string SubmitAction { get; set; } = "draft";

        // ===== Thông tin chung =====
        [Required(ErrorMessage = "Vui lòng chọn lĩnh vực / ngành nghề.")]
        public Guid IndustryId { get; set; }

        [Range(1, 3, ErrorMessage = "Vui lòng chọn loại hình công việc hợp lệ.")]
        public byte JobType { get; set; } = JobTypes.Internship;

        [Range(1, 3, ErrorMessage = "Vui lòng chọn hình thức làm việc hợp lệ.")]
        public byte WorkMode { get; set; } = WorkModes.OnSite;

        [Range(1, 4, ErrorMessage = "Vui lòng chọn cấp độ kinh nghiệm hợp lệ.")]
        public byte ExperienceLevel { get; set; } = JobPostingOptionCodes.ExpStudent;

        public bool IsSalaryNegotiable { get; set; }

        [Range(0, 999999999999, ErrorMessage = "Mức lương tối thiểu không hợp lệ.")]
        public decimal? SalaryMin { get; set; }

        [Range(0, 999999999999, ErrorMessage = "Mức lương tối đa không hợp lệ.")]
        public decimal? SalaryMax { get; set; }

        public byte? SalaryPeriod { get; set; } = JobPostingOptionCodes.SalaryPerMonth;

        [Range(1, 1000, ErrorMessage = "Số lượng tuyển phải từ 1 trở lên.")]
        public short Headcount { get; set; } = 1;

        [Range(1, 60, ErrorMessage = "Thời gian thực tập / thử việc phải từ 1 đến 60 tháng.")]
        public byte? DurationMonths { get; set; }

        // Mức phù hợp AI tối thiểu (%) để sinh viên được nộp hồ sơ; bỏ trống = không yêu cầu.
        [Range(1, 100, ErrorMessage = "Mức phù hợp tối thiểu phải từ 1 đến 100%.")]
        public byte? MinAiMatchScore { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn Tỉnh / Thành phố làm việc.")]
        public int ProvinceCode { get; set; }

        public int? WardCode { get; set; }

        [StringLength(255, ErrorMessage = "Địa chỉ chi tiết không được vượt quá 255 ký tự.")]
        public string? StreetAddress { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn hạn nộp hồ sơ.")]
        public DateOnly ApplicationDeadline { get; set; }

        // ===== Nội dung Tiếng Việt (Bắt buộc) =====
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề tiếng Việt.")]
        [StringLength(200, ErrorMessage = "Tiêu đề tiếng Việt không vượt quá 200 ký tự.")]
        public string ViTitle { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mô tả công việc (tiếng Việt).")]
        public string ViDescription { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập yêu cầu ứng viên (tiếng Việt).")]
        public string ViRequirements { get; set; } = string.Empty;

        public string? ViBenefits { get; set; }

        // ===== Nội dung Tiếng Anh (Tùy chọn) =====
        [StringLength(200, ErrorMessage = "Tiêu đề tiếng Anh không vượt quá 200 ký tự.")]
        public string? EnTitle { get; set; }

        public string? EnDescription { get; set; }

        public string? EnRequirements { get; set; }

        public string? EnBenefits { get; set; }

        // ===== Kỹ năng & Tag tuyển dụng =====
        public List<EmployerJobSkillInputModel> Skills { get; set; } = new();

        public List<Guid> SelectedTagIds { get; set; } = new();

        // ===== Dữ liệu danh mục nạp cho Form =====
        public List<Industry> Industries { get; set; } = new();
        public List<Province> Provinces { get; set; } = new();
        public List<Ward> Wards { get; set; } = new();
        public List<RecruitmentTag> AvailableTags { get; set; } = new();
    }

    public class EmployerJobDetailViewModel
    {
        public JobPosting Posting { get; set; } = null!;
        public ResolvedJobPostingContent Content { get; set; } = null!;
        public List<RecruitmentTag> Tags { get; set; } = new();
        public List<JobPostingReview> ReviewHistory { get; set; } = new();

        public bool CanEdit => Posting.Status == JobPostingStatuses.Draft || Posting.Status == JobPostingStatuses.Rejected;
        public bool CanSubmitForReview => Posting.Status == JobPostingStatuses.Draft || Posting.Status == JobPostingStatuses.Rejected;
        public bool CanClose => Posting.Status == JobPostingStatuses.Published;
    }
}