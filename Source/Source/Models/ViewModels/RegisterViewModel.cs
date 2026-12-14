using System.ComponentModel.DataAnnotations;   // [Required], [EmailAddress], [Compare], ...
using Source.Models.Validation;                // [MustBeTrue]

namespace Source.Models.ViewModels
{
    // Dữ liệu form Đăng ký.
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
        [StringLength(150, ErrorMessage = "Họ và tên tối đa 150 ký tự.")]   // khớp độ dài cột FullName trong hồ sơ
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ, ví dụ đúng: ten@student.uef.edu.vn.")]
        [StringLength(256, ErrorMessage = "Email tối đa 256 ký tự.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có từ 8 đến 100 ký tự.")]   // kiểm tra sớm ở trình duyệt
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp.")]      // phải giống Password
        [Display(Name = "Nhập lại mật khẩu")]
        public string ConfirmPassword { get; set; } = "";

        // "Student" hoặc "Employer". KHÔNG bao giờ cho chọn "Admin";
        // controller kiểm tra lại vì giá trị này có thể bị sửa bằng DevTools.
        [Required(ErrorMessage = "Vui lòng chọn bạn là sinh viên hay doanh nghiệp.")]
        public string AccountType { get; set; } = "Student";

        // Checkbox bắt buộc tick: chỉ chấp nhận giá trị true.
        [MustBeTrue(ErrorMessage = "Bạn cần đồng ý với điều khoản và chính sách bảo mật để tạo tài khoản.")]   // không dùng [Range] cho bool: lỗi phía trình duyệt
        public bool AcceptTerms { get; set; }
    }
}
