using System.ComponentModel.DataAnnotations;   // [Required], [EmailAddress], [Compare], ...
using Source.Models.Validation;                // [MustBeTrue]

namespace Source.Models.ViewModels
{
    // Dữ liệu form Đăng ký.
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(150)]                                        // khớp độ dài cột FullName trong hồ sơ
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu từ 8 ký tự")]   // kiểm tra sớm ở trình duyệt
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp")]      // phải giống Password
        public string ConfirmPassword { get; set; } = "";

        // "Student" hoặc "Employer". KHÔNG bao giờ cho chọn "Admin";
        // controller kiểm tra lại vì giá trị này có thể bị sửa bằng DevTools.
        [Required(ErrorMessage = "Vui lòng chọn loại tài khoản")]
        public string AccountType { get; set; } = "Student";

        // Checkbox bắt buộc tick: chỉ chấp nhận giá trị true.
        [MustBeTrue(ErrorMessage = "Bạn cần đồng ý điều khoản")]   // không dùng [Range] cho bool: lỗi phía trình duyệt
        public bool AcceptTerms { get; set; }
    }
}
