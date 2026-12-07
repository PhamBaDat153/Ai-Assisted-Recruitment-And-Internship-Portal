using System.ComponentModel.DataAnnotations;   // [Required], [StringLength], [Range], ...
using Source.Models.Validation;                // [MustBeTrue]

namespace Source.Models.ViewModels
{
    // Form "Chọn vai trò" cho tài khoản vừa tạo bằng Google.
    public class ChooseRoleViewModel
    {
        // Điền sẵn từ tên tài khoản Google; người dùng sửa được.
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(150)]                                        // khớp độ dài cột FullName trong hồ sơ
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = "";

        // "Student" hoặc "Employer"; controller kiểm tra lại, không bao giờ nhận "Admin".
        [Required(ErrorMessage = "Vui lòng chọn loại tài khoản")]
        public string AccountType { get; set; } = "Student";

        // Người dùng Google chưa đi qua form Đăng ký nên phải đồng ý điều khoản ở đây.
        [MustBeTrue(ErrorMessage = "Bạn cần đồng ý điều khoản")]   // không dùng [Range] cho bool: lỗi phía trình duyệt
        public bool AcceptTerms { get; set; }
    }
}
