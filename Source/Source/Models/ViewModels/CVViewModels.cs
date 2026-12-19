using Microsoft.AspNetCore.Http;
using Source.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace Source.Models.ViewModels
{
    public class CVIndexViewModel
    {
        public StudentProfile StudentProfile { get; set; } = null!;
        public List<CV> CVs { get; set; } = new();
        public List<StudentSkill> ProfileSkills { get; set; } = new();
        public CVUploadInputModel UploadForm { get; set; } = new();

        // Tag tuyển dụng: danh mục để chọn và tag đang gắn của từng CV (khóa là CVId)
        public List<RecruitmentTag> AvailableTags { get; set; } = new();
        public Dictionary<Guid, List<RecruitmentTag>> CVTags { get; set; } = new();
    }

    public class CVUploadInputModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề gợi nhớ cho CV.")]
        [StringLength(150, ErrorMessage = "Tiêu đề CV tối đa 150 ký tự.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngôn ngữ của CV.")]
        public string LanguageCode { get; set; } = "vi";

        [Required(ErrorMessage = "Vui lòng chọn tệp CV (.pdf hoặc .docx).")]
        public IFormFile? CvFile { get; set; }

        // Tag tuyển dụng của CV: CV chỉ nộp được vào tin có tag trùng
        public List<Guid> TagIds { get; set; } = new();
    }

    // Trang sửa CV: đổi tiêu đề, ngôn ngữ và (nếu CV chưa dùng để ứng tuyển) thay tệp.
    public class CVEditViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề gợi nhớ cho CV.")]
        [StringLength(150, ErrorMessage = "Tiêu đề CV tối đa 150 ký tự.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngôn ngữ của CV.")]
        public string LanguageCode { get; set; } = "vi";

        // Tệp mới (không bắt buộc). Để trống nếu chỉ đổi tiêu đề / ngôn ngữ.
        public IFormFile? NewFile { get; set; }

        // ===== Chỉ để hiển thị =====
        public string CurrentFileName { get; set; } = string.Empty;
        public string CurrentFileUrl { get; set; } = string.Empty;
        public int CurrentFileSizeBytes { get; set; }

        // false khi CV đã dùng để ứng tuyển: nhà tuyển dụng phải xem đúng tệp đã nộp.
        public bool CanReplaceFile { get; set; }
    }

    // Trang kết quả phân tích CV bằng AI.
    public class CVAiAnalysisViewModel
    {
        public CV CV { get; set; } = null!;

        // null khi CV chưa được phân tích bằng AI.
        public Source.Models.AI.CvAiAnalysis? Analysis { get; set; }

        public DateTime? AnalyzedAt { get; set; }
        public string? ModelVersion { get; set; }

        // CV có chữ để gửi phân tích không.
        public bool HasText => !string.IsNullOrWhiteSpace(CV.ParsedText);

        // Sinh viên đã cho phép AI xử lý hồ sơ chưa.
        public bool AllowAIProcessing { get; set; }
    }

    public class CVReviewSkillsViewModel
    {
        public CV CV { get; set; } = null!;
        public List<ParsedSkillItemViewModel> ParsedSkills { get; set; } = new();
        public List<StudentSkill> ExistingProfileSkills { get; set; } = new();
    }

    public class ParsedSkillItemViewModel
    {
        public Guid SkillId { get; set; }
        public string SkillName { get; set; } = string.Empty;
        public decimal Confidence { get; set; }
        public string? EvidenceText { get; set; }
        public bool IsSelected { get; set; } = true;
        public byte ProficiencyLevel { get; set; } = 3;
        public decimal? YearsOfExperience { get; set; }
        public bool AlreadyInProfile { get; set; }
    }

    public class ManualSkillInputModel
    {
        public string? SkillName { get; set; }
        public byte Category { get; set; } = 1;
        public byte ProficiencyLevel { get; set; } = 3;
        public decimal? YearsOfExperience { get; set; }
    }

    public class CVConfirmSkillsViewModel
    {
        public Guid CVId { get; set; }
        public List<ParsedSkillItemViewModel> ParsedSkills { get; set; } = new();
        public List<ManualSkillInputModel> ManualSkills { get; set; } = new();
    }
}