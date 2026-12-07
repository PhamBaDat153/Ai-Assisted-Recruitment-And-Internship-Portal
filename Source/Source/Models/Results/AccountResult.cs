namespace Source.Models.Results
{
    /// <summary>
    /// Kết quả IAccountService trả về cho controller.
    /// Controller chỉ đọc kết quả này để chọn: hiện lại form kèm lỗi, hay chuyển sang trang khác.
    /// </summary>
    public class AccountResult
    {
        // true = nghiệp vụ thành công.
        public bool Succeeded { get; private set; }

        // Các lỗi để hiển thị lên form (câu tiếng Việt cho người dùng đọc, không chứa chi tiết hệ thống).
        public List<string> Errors { get; private set; } = new List<string>();

        // Đường dẫn nội bộ cần chuyển tới khi thành công. null = controller tự chọn trang kế tiếp.
        public string? RedirectUrl { get; private set; }

        // Thông báo phụ hiển thị ở trang kế tiếp (ví dụ: tài khoản đã tạo nhưng chưa gửi được email).
        public string? Message { get; set; }

        // Họ tên lấy từ Google, dùng để điền sẵn ở trang chọn vai trò.
        public string? PrefillName { get; set; }

        // Loại tài khoản đã chọn ở trang Đăng ký trước khi bấm "Đăng ký bằng Google", để chọn sẵn.
        public string? PrefillAccountType { get; set; }

        // Tạo kết quả thành công.
        public static AccountResult Success(string? redirectUrl = null)
        {
            AccountResult result = new AccountResult();
            result.Succeeded = true;
            result.RedirectUrl = redirectUrl;
            return result;
        }

        // Tạo kết quả thất bại với một lỗi.
        public static AccountResult Fail(string error)
        {
            AccountResult result = new AccountResult();
            result.Succeeded = false;
            result.Errors.Add(error);
            return result;
        }

        // Tạo kết quả thất bại với nhiều lỗi (ví dụ các lỗi mật khẩu yếu của Identity).
        public static AccountResult Fail(IEnumerable<string> errors)
        {
            AccountResult result = new AccountResult();
            result.Succeeded = false;
            result.Errors.AddRange(errors);
            return result;
        }
    }
}
