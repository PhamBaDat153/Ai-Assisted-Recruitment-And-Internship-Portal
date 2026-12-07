using System.ComponentModel.DataAnnotations;   // [Required], [EmailAddress], [Compare], ...

namespace Source.Models.ViewModels
{
    // Dữ liệu form Đăng nhập. Chỉ chứa đúng các ô trên form -> người dùng không thể
    // gửi thêm field lạ (vd. EmailConfirmed=true) vì ViewModel không có field đó.
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]         // bỏ trống -> báo lỗi
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]       // sai định dạng -> báo lỗi
        [Display(Name = "Email")]                                  // chữ hiện ở <label asp-for>
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]                              // <input asp-for> sinh type="password"
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = "";

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool RememberMe { get; set; }                       // true -> cookie còn sau khi tắt trình duyệt

        public string? ReturnUrl { get; set; }                     // trang cần quay lại sau khi đăng nhập
    }
}
