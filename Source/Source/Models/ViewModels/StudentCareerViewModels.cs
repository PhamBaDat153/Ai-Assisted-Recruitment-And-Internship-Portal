using System.ComponentModel.DataAnnotations;
using Source.Models.Entities;
using Source.Utilities;

namespace Source.Models.ViewModels;

public sealed class StudentCareerPageViewModel
{
    public StudentExperienceEditInputModel ExperienceInput { get; set; } = new();
    public StudentSkillInputModel SkillInput { get; set; } = new();
    public string? SelectedSkillName { get; set; }
    public List<StudentExperience> Experiences { get; set; } = [];
    public List<StudentSkill> Skills { get; set; } = [];
}

public sealed class StudentExperienceEditInputModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Range(1, 4, ErrorMessage = "Vui lòng chọn loại kinh nghiệm hợp lệ.")]
    [Display(Name = "Loại kinh nghiệm")]
    public byte ExperienceType { get; set; } = 1;

    [Required(ErrorMessage = "Vui lòng nhập vị trí hoặc tên dự án.")]
    [StringLength(200, ErrorMessage = "Vị trí hoặc tên dự án tối đa 200 ký tự.")]
    [Display(Name = "Vị trí / Tên dự án")]
    public string Title { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Tên công ty/tổ chức tối đa 200 ký tự.")]
    [Display(Name = "Công ty / Tổ chức")]
    public string? Organization { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày bắt đầu")]
    public DateOnly? StartDate { get; set; } = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));

    [DataType(DataType.Date)]
    [Display(Name = "Ngày kết thúc")]
    public DateOnly? EndDate { get; set; }

    [StringLength(2000, ErrorMessage = "Mô tả tối đa 2.000 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        DateOnly today = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));
        if (StartDate is not DateOnly startDate)
        {
            yield return new ValidationResult("Vui lòng chọn ngày bắt đầu.", [nameof(StartDate)]);
            yield break;
        }
        if (startDate < new DateOnly(1900, 1, 1))
        {
            yield return new ValidationResult("Ngày bắt đầu không hợp lệ.", [nameof(StartDate)]);
        }
        if (startDate > today)
        {
            yield return new ValidationResult("Ngày bắt đầu không được ở tương lai.", [nameof(StartDate)]);
        }

        if (EndDate is DateOnly endDate)
        {
            if (endDate < startDate)
            {
                yield return new ValidationResult("Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.", [nameof(EndDate)]);
            }
            if (endDate < new DateOnly(1900, 1, 1))
            {
                yield return new ValidationResult("Ngày kết thúc không hợp lệ.", [nameof(EndDate)]);
            }
            if (endDate > today)
            {
                yield return new ValidationResult("Ngày kết thúc không được ở tương lai.", [nameof(EndDate)]);
            }
        }
    }
}

public sealed class StudentSkillInputModel
{
    [Required(ErrorMessage = "Vui lòng chọn kỹ năng từ danh sách gợi ý.")]
    [Display(Name = "Kỹ năng")]
    public Guid? SkillId { get; set; }

    [Range(1, 5, ErrorMessage = "Mức thành thạo phải từ 1 đến 5.")]
    [Display(Name = "Mức thành thạo")]
    public byte ProficiencyLevel { get; set; } = 3;

    [Range(typeof(decimal), "0", "99.9", ErrorMessage = "Số năm kinh nghiệm phải từ 0 đến 99,9.")]
    [Display(Name = "Số năm kinh nghiệm")]
    public decimal? YearsOfExperience { get; set; }
}
