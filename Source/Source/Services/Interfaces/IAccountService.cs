using Microsoft.AspNetCore.Authentication;
using Source.Models.Results;
using Source.Models.ViewModels;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ tài khoản: đăng nhập, đăng ký, xác nhận email, đặt lại mật khẩu,
    /// đăng nhập Google, chọn vai trò, đăng xuất.
    /// AccountController chỉ kiểm tra dữ liệu form, gọi các hàm ở đây rồi hiển thị kết quả.
    /// Các hàm ném exception khi gặp lỗi không lường trước (mất kết nối DB...); controller bắt và ghi log.
    /// </summary>
    public interface IAccountService
    {
        // Người dùng hiện tại đã đăng nhập -> đường dẫn trang chủ theo vai trò; chưa đăng nhập -> null.
        Task<string?> GetSignedInHomeUrlAsync();

        // Đăng nhập bằng email + mật khẩu. Thành công: RedirectUrl là trang cần chuyển tới.
        Task<AccountResult> LoginAsync(LoginViewModel model);

        // Chuẩn hóa loại tài khoản lấy từ URL (?type=). Giá trị lạ đều quy về Student.
        string NormalizeAccountType(string? type);

        // Tạo tài khoản + vai trò + hồ sơ + đồng ý điều khoản (một transaction), rồi gửi email xác nhận.
        Task<AccountResult> RegisterAsync(RegisterViewModel model);

        // Xác nhận email từ link trong email. true = đã xác nhận.
        Task<bool> ConfirmEmailAsync(Guid userId, string? code);

        // Gửi link đặt lại mật khẩu nếu email có thật và đã xác nhận (không báo cho người gọi biết có hay không).
        Task SendPasswordResetLinkAsync(string email);

        // Đặt mật khẩu mới bằng token trong link.
        Task<AccountResult> ResetPasswordAsync(ResetPasswordViewModel model);

        // Chuẩn bị chuyển sang trang đăng nhập của nhà cung cấp ngoài (Google).
        // accountType: loại tài khoản chọn ở trang Đăng ký (null khi bấm từ trang Đăng nhập).
        // null = nhà cung cấp chưa được cấu hình.
        Task<AuthenticationProperties?> PrepareExternalLoginAsync(string provider, string? returnUrl, string? accountType);

        // Xử lý kết quả Google trả về rồi đăng nhập:
        // đã liên kết -> vào luôn; có tài khoản cùng email (đăng ký thủ công) -> tự liên kết;
        // chưa có tài khoản -> tạo mới và chuyển sang trang chọn vai trò.
        Task<AccountResult> HandleExternalLoginAsync(string? returnUrl, string? remoteError, string? accountType);

        // Trang chọn vai trò: null = được phép chọn; khác null = đường dẫn cần chuyển đi
        // (chưa đăng nhập -> trang Đăng nhập; đã có vai trò -> trang chủ theo vai trò).
        Task<string?> GetChooseRoleRedirectUrlAsync();

        // Lưu vai trò + hồ sơ + đồng ý điều khoản cho tài khoản Google mới, rồi ghi lại cookie.
        Task<AccountResult> ChooseRoleAsync(ChooseRoleViewModel model);

        // Đăng xuất (xóa cookie đăng nhập).
        Task LogoutAsync();

        // Thông báo giải thích ở trang "Không có quyền". null = không có gì thêm.
        string? GetAccessDeniedMessage(string? returnUrl);
    }
}
