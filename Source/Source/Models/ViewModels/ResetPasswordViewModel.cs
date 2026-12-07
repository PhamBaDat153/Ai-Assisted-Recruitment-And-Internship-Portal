using System.ComponentModel.DataAnnotations;   // [Required], [EmailAddress], [Compare], ...

namespace Source.Models.ViewModels
{
    // Form Đặt lại mật khẩu (mở từ link trong email).
    public class ResetPasswordViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";                    // ô ẩn, lấy từ link

        [Required]
        public string Token { get; set; } = "";                    // ô ẩn, token đặt lại mật khẩu (đã mã hóa URL)

        [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu từ 8 ký tự"), DataType(DataType.Password)]
        public string Password { get; set; } = "";                 // mật khẩu mới

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string ConfirmPassword { get; set; } = "";
    }
}
