using System.ComponentModel.DataAnnotations;
using Source.Models.Entities;
using Source.Models.Validation;

namespace Source.Models.ViewModels;

public sealed class StudentProfilePageViewModel
{
    public StudentProfileEditInputModel Input { get; set; } = new();
    public List<Province> Provinces { get; set; } = [];
    public List<Ward> Wards { get; set; } = [];

    // Dữ liệu chỉ để hiển thị trang tổng quan hồ sơ
    public StudentProfile Profile { get; set; } = null!;
    public string? Email { get; set; }
    public string? ProvinceName { get; set; }
    public List<StudentEducation> Educations { get; set; } = [];
    public List<StudentExperience> Experiences { get; set; } = [];
    public List<StudentSkill> Skills { get; set; } = [];
    public List<CV> CVs { get; set; } = [];

    // Mở sẵn hộp thoại "Sửa thông tin" khi form vừa gửi bị lỗi
    public bool OpenEditor { get; set; }
}

public sealed class StudentProfileEditInputModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(150, ErrorMessage = "Họ và tên tối đa 150 ký tự.")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Họ tối đa 50 ký tự.")]
    [Display(Name = "Họ")]
    public string? FamilyName { get; set; }

    [StringLength(50, ErrorMessage = "Tên tối đa 50 ký tự.")]
    [Display(Name = "Tên")]
    public string? GivenName { get; set; }

    [NotFutureDate]
    [Display(Name = "Ngày sinh")]
    public DateOnly? DateOfBirth { get; set; }

    [Range(1, 3, ErrorMessage = "Vui lòng chọn giới tính hợp lệ.")]
    [Display(Name = "Giới tính")]
    public byte? Gender { get; set; }

    [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    [VietnamPhoneNumber]
    [Display(Name = "Số điện thoại")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Tỉnh/Thành phố")]
    public int? ProvinceCode { get; set; }

    [Display(Name = "Phường/Xã")]
    public int? WardCode { get; set; }

    [StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    [Display(Name = "Địa chỉ")]
    public string? StreetAddress { get; set; }

    [StringLength(200, ErrorMessage = "Tiêu đề hồ sơ tối đa 200 ký tự.")]
    [Display(Name = "Tiêu đề hồ sơ")]
    public string? Headline { get; set; }

    [StringLength(2000, ErrorMessage = "Giới thiệu bản thân tối đa 2.000 ký tự.")]
    [Display(Name = "Giới thiệu bản thân")]
    public string? Summary { get; set; }

    [StringLength(500, ErrorMessage = "Đường dẫn ảnh tối đa 500 ký tự.")]
    [Url(ErrorMessage = "Đường dẫn ảnh đại diện không hợp lệ.")]
    [Display(Name = "Đường dẫn ảnh đại diện")]
    public string? AvatarUrl { get; set; }
}
