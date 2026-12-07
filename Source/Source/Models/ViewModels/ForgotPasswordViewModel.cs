using System.ComponentModel.DataAnnotations;   // [Required], [EmailAddress], [Compare], ...

namespace Source.Models.ViewModels
{
    // Form Quên mật khẩu: chỉ cần email.
    public class ForgotPasswordViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";
    }
}
