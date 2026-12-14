using System.ComponentModel.DataAnnotations;
using Source.Models.Entities;
using Source.Utilities;

namespace Source.Models.ViewModels;

public sealed class StudentEducationPageViewModel
{
    public StudentEducationEditInputModel Input { get; set; } = new();
    public List<StudentEducation> Educations { get; set; } = [];
    public List<University> Universities { get; set; } = [];
    public List<Major> Majors { get; set; } = [];
}

public sealed class StudentEducationEditInputModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn trường.")]
    [Display(Name = "Trường")]
    public Guid? UniversityId { get; set; }

    [Display(Name = "Chuyên ngành")]
    public Guid? MajorId { get; set; }

    [Range(1, 4, ErrorMessage = "Vui lòng chọn bậc học hợp lệ.")]
    [Display(Name = "Bậc học")]
    public byte Degree { get; set; } = 2;

    [Range(1900, 2100, ErrorMessage = "Năm bắt đầu không hợp lệ.")]
    [Display(Name = "Năm bắt đầu")]
    public short StartYear { get; set; } = (short)DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow)).Year;

    [Range(1900, 2100, ErrorMessage = "Năm tốt nghiệp không hợp lệ.")]
    [Display(Name = "Năm tốt nghiệp dự kiến")]
    public short? ExpectedGraduationYear { get; set; }

    [Range(typeof(decimal), "0", "10", ErrorMessage = "GPA phải từ 0 đến 10.")]
    [Display(Name = "GPA")]
    public decimal? GPA { get; set; }

    [Display(Name = "Thang điểm GPA")]
    public decimal? GPAScale { get; set; }

    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1.000 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        int currentYear = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow)).Year;
        if (StartYear < 1900 || StartYear > currentYear)
        {
            yield return new ValidationResult(
                $"Năm bắt đầu phải từ 1900 đến {currentYear}.",
                [nameof(StartYear)]);
        }

        if (ExpectedGraduationYear is short graduationYear)
        {
            if (graduationYear < StartYear)
            {
                yield return new ValidationResult(
                    "Năm tốt nghiệp dự kiến phải bằng hoặc sau năm bắt đầu.",
                    [nameof(ExpectedGraduationYear)]);
            }
            if (graduationYear > currentYear + 10)
            {
                yield return new ValidationResult(
                    $"Năm tốt nghiệp dự kiến không được vượt quá {currentYear + 10}.",
                    [nameof(ExpectedGraduationYear)]);
            }
        }

        if (GPAScale is decimal scale && scale != 4m && scale != 10m)
        {
            yield return new ValidationResult(
                "Thang điểm GPA chỉ có thể là 4 hoặc 10.",
                [nameof(GPAScale)]);
        }

        if (GPA is decimal gpa)
        {
            if (GPAScale is null)
            {
                yield return new ValidationResult("Vui lòng chọn thang điểm GPA.", [nameof(GPAScale)]);
            }
            else if (gpa > GPAScale.Value)
            {
                yield return new ValidationResult("GPA không được vượt quá thang điểm đã chọn.", [nameof(GPA)]);
            }
        }
    }
}
