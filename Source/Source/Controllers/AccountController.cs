using Microsoft.AspNetCore.Authentication;      // AuthenticationProperties
using Microsoft.AspNetCore.Authorization;       // [AllowAnonymous]
using Microsoft.AspNetCore.Mvc;                 // Controller, IActionResult
using Source.Models.Results;                    // AccountResult
using Source.Models.ViewModels;                 // LoginViewModel, RegisterViewModel, ...
using Source.Services.Interfaces;               // IAccountService

namespace Source.Controllers;

// Controller chỉ làm 3 việc: nhận request, gọi IAccountService, chọn View / chuyển hướng theo kết quả.
// Mọi nghiệp vụ (kiểm tra mật khẩu, tạo tài khoản, gửi email, Google...) nằm trong AccountService.
//
// Ai cũng vào được controller này (kể cả khi bật fallback policy bắt đăng nhập mọi trang),
// nếu không thì trang đăng nhập cũng đòi đăng nhập -> vòng lặp chuyển hướng.
[AllowAnonymous]
public class AccountController(
    IAccountService accountService,
    ILogger<AccountController> logger) : Controller
{
    // Thông báo chung khi gặp lỗi không lường trước. Không đưa ex.Message ra giao diện:
    // nó có thể lộ chi tiết hệ thống (tên bảng, chuỗi kết nối...). Chi tiết đã nằm trong log.
    private const string GenericError = "Đã có lỗi xảy ra. Vui lòng thử lại sau.";

    // =====================================================================
    // ĐĂNG NHẬP
    // =====================================================================
    // Mở trang đăng nhập: đã đăng nhập thì chuyển về trang theo vai trò, chưa thì hiện form kèm returnUrl để quay lại trang cũ.
    [HttpGet]   // GET /Account/Login?returnUrl=...
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        try
        {
            // Đã đăng nhập rồi thì không hiện form nữa, đưa thẳng về trang theo vai trò.
            string? homeUrl = await accountService.GetSignedInHomeUrlAsync();
            if (homeUrl != null) return LocalRedirect(homeUrl);

            // Truyền returnUrl vào ViewModel để form gửi lại nó (ô hidden).
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang đăng nhập");
            // Vẫn hiện form (không chuyển hướng về chính trang này -> tránh vòng lặp).
            ModelState.AddModelError(string.Empty, GenericError);
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }
    }

    // Nhận form đăng nhập: kiểm tra dữ liệu -> AccountService kiểm tra mật khẩu và ghi cookie -> chuyển tới trang đích.
    // Sai thì hiện lại form kèm lỗi.
    [HttpPost]  // antiforgery được kiểm tra tự động (AutoValidateAntiforgeryToken trong Program.cs)
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        try
        {
            // Sai DataAnnotations (thiếu email, sai định dạng...) -> hiện lại form kèm lỗi.
            if (!ModelState.IsValid) return View(model);

            AccountResult result = await accountService.LoginAsync(model);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }
            // LocalRedirect: chỉ chuyển tới đường dẫn nội bộ, lỡ có URL ngoài thì ném lỗi thay vì chuyển đi.
            return LocalRedirect(result.RedirectUrl!);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi đăng nhập {Email}", model.Email);
            ModelState.AddModelError(string.Empty, GenericError);
            return View(model);
        }
    }

    // =====================================================================
    // ĐĂNG KÝ
    // =====================================================================
    // Mở form đăng ký; type trên URL dùng để chọn sẵn loại tài khoản.
    [HttpGet]   // /Account/Register?type=Employer -> chọn sẵn "Doanh nghiệp"
    public IActionResult Register(string? type = null)
    {
        try
        {
            return View(new RegisterViewModel { AccountType = accountService.NormalizeAccountType(type) });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang đăng ký");
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // Nhận form đăng ký: kiểm tra dữ liệu -> AccountService tạo tài khoản và xếp email xác nhận -> chuyển tới trang nhắc kiểm tra hộp thư.
    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        try
        {
            if (!ModelState.IsValid) return View(model);

            AccountResult result = await accountService.RegisterAsync(model);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }

            // Ví dụ: tài khoản đã tạo nhưng chưa gửi được email xác nhận.
            if (result.Message != null) TempData["Error"] = result.Message;
            // Không đăng nhập luôn (chưa xác nhận email); chuyển tới trang "kiểm tra hộp thư".
            return RedirectToAction(nameof(RegisterConfirmation), new { email = model.Email });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi đăng ký {Email}", model.Email);
            ModelState.AddModelError(string.Empty, GenericError);
            return View(model);
        }
    }

    // Chỉ hiện thông báo đã gửi email xác nhận tới địa chỉ vừa đăng ký.
    [HttpGet]   // Trang "Chúng tôi đã gửi email tới ..."
    public IActionResult RegisterConfirmation(string email)
    {
        try
        {
            return View(model: email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang xác nhận đăng ký");
            return RedirectToAction(nameof(Login));
        }
    }

    // =====================================================================
    // XÁC NHẬN EMAIL
    // =====================================================================
    // Lấy userId và code từ link trong email, nhờ AccountService xác nhận rồi hiện kết quả thành công / thất bại.
    [HttpGet]   // Người dùng bấm link trong email -> vào đây
    public async Task<IActionResult> ConfirmEmail(Guid userId, string code)
    {
        try
        {
            // View nhận bool: true = "Đã xác nhận, mời đăng nhập"; false = "Liên kết không hợp lệ hoặc đã hết hạn".
            bool confirmed = await accountService.ConfirmEmailAsync(userId, code);
            return View(confirmed);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi xác nhận email cho {UserId}", userId);
            return View(false);
        }
    }

    // =====================================================================
    // QUÊN / ĐẶT LẠI MẬT KHẨU
    // =====================================================================
    // Mở form nhập email để xin link đặt lại mật khẩu.
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        try
        {
            return View(new ForgotPasswordViewModel());   // form chỉ có ô Email
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang quên mật khẩu");
            return RedirectToAction(nameof(Login));
        }
    }

    // Nhận email -> xếp email chứa link đặt lại mật khẩu (nếu tài khoản tồn tại) -> về trang đăng nhập với cùng một thông báo.
    [HttpPost]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        try
        {
            if (!ModelState.IsValid) return View(model);

            await accountService.SendPasswordResetLinkAsync(model.Email);

            // Có gửi hay không, câu trả lời đều giống nhau -> kẻ gian không dò được email nào đã đăng ký.
            // TempData sống qua một lần chuyển hướng -> trang Login hiển thị thông báo này.
            TempData["Message"] = "Nếu email đã đăng ký, bạn sẽ nhận được liên kết đặt lại mật khẩu.";
            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi gửi link đặt lại mật khẩu cho {Email}", model.Email);
            ModelState.AddModelError(string.Empty, GenericError);
            return View(model);
        }
    }

    // Mở form mật khẩu mới từ link trong email; thiếu email hoặc code thì đưa về trang quên mật khẩu.
    [HttpGet]   // Mở từ link trong email: đưa email + code vào ô ẩn của form
    public IActionResult ResetPassword(string? email = null, string? code = null)
    {
        try
        {
            // Mở trang không có link hợp lệ -> báo lỗi thay vì hiện form vô dụng.
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(code))
            {
                TempData["Error"] = "Liên kết đặt lại mật khẩu không hợp lệ.";
                return RedirectToAction(nameof(ForgotPassword));
            }
            return View(new ResetPasswordViewModel { Email = email, Token = code });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang đặt lại mật khẩu");
            return RedirectToAction(nameof(ForgotPassword));
        }
    }

    // Nhận mật khẩu mới -> AccountService kiểm tra token rồi đổi mật khẩu -> về trang đăng nhập.
    [HttpPost]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        try
        {
            if (!ModelState.IsValid) return View(model);

            AccountResult result = await accountService.ResetPasswordAsync(model);
            if (!result.Succeeded)
            {
                // Token hết hạn / bị sửa, mật khẩu yếu -> hiện lỗi trên form.
                AddErrors(result);
                return View(model);
            }

            TempData["Message"] = "Đã đặt lại mật khẩu. Hãy đăng nhập bằng mật khẩu mới.";
            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi đặt lại mật khẩu cho {Email}", model.Email);
            ModelState.AddModelError(string.Empty, GenericError);
            return View(model);
        }
    }

    // =====================================================================
    // ĐĂNG NHẬP BẰNG GOOGLE
    // =====================================================================
    // Nút "Đăng nhập bằng Google" (trang Đăng nhập) và "Đăng ký bằng Google" (trang Đăng ký) gửi POST tới đây.
    // Dùng POST + antiforgery thay vì link GET để trang lạ không tự kích hoạt đăng nhập thay bạn.
    // accountType: chỉ có khi bấm từ trang Đăng ký (lấy từ ô chọn Sinh viên / Doanh nghiệp của form).
    // Cách chạy: chuẩn bị thông tin phiên -> Challenge chuyển trình duyệt sang trang đăng nhập Google.
    [HttpPost]
    public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl = null, string? accountType = null)
    {
        try
        {
            AuthenticationProperties? properties = await accountService.PrepareExternalLoginAsync(provider, returnUrl, accountType);
            // Nhà cung cấp chưa được cấu hình -> quay lại trang đăng nhập.
            if (properties == null) return RedirectToAction(nameof(Login), new { returnUrl });

            // Trả về 302 sang accounts.google.com.
            return Challenge(properties, provider);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi bắt đầu đăng nhập bằng {Provider}", provider);
            TempData["Error"] = GenericError;
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
    }

    // Google trả về /signin-google -> middleware ghi cookie tạm rồi chuyển tới đây.
    // Cách chạy: đọc cookie tạm -> tài khoản cũ thì đăng nhập, tài khoản mới thì chuyển sang trang chọn vai trò.
    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null, string? accountType = null)
    {
        try
        {
            AccountResult result = await accountService.HandleExternalLoginAsync(returnUrl, remoteError, accountType);
            if (!result.Succeeded)
            {
                // Không có form để hiện lỗi -> đưa thông báo sang trang Đăng nhập.
                TempData["Error"] = string.Join(" ", result.Errors);
                return RedirectToAction(nameof(Login));
            }

            // Tài khoản Google mới: mang họ tên + loại tài khoản sang trang chọn vai trò để điền sẵn.
            if (result.PrefillName != null) TempData["GoogleName"] = result.PrefillName;
            if (result.PrefillAccountType != null) TempData["GoogleAccountType"] = result.PrefillAccountType;
            return LocalRedirect(result.RedirectUrl!);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi xử lý kết quả đăng nhập Google");
            TempData["Error"] = GenericError;
            return RedirectToAction(nameof(Login));
        }
    }

    // =====================================================================
    // CHỌN VAI TRÒ (tài khoản Google mới)
    // =====================================================================
    // Mở form chọn vai trò, điền sẵn họ tên lấy từ Google.
    [HttpGet]
    public async Task<IActionResult> ChooseRole()
    {
        try
        {
            // Chưa đăng nhập hoặc đã có vai trò -> chuyển đi, không hiện form.
            string? redirectUrl = await accountService.GetChooseRoleRedirectUrlAsync();
            if (redirectUrl != null) return LocalRedirect(redirectUrl);

            // TempData chỉ đọc được một lần; tải lại trang thì ô họ tên để trống, loại tài khoản về mặc định.
            ChooseRoleViewModel model = new ChooseRoleViewModel { FullName = TempData["GoogleName"] as string ?? "" };
            if (TempData["GoogleAccountType"] is string accountType) model.AccountType = accountType;
            return View(model);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang chọn vai trò");
            TempData["Error"] = GenericError;
            return RedirectToAction(nameof(Login));
        }
    }

    // Lưu vai trò và hồ sơ của tài khoản Google mới, làm mới cookie rồi chuyển về trang theo vai trò.
    [HttpPost]
    public async Task<IActionResult> ChooseRole(ChooseRoleViewModel model)
    {
        try
        {
            // Kiểm tra quyền vào trang trước khi kiểm tra form (giống GET).
            string? redirectUrl = await accountService.GetChooseRoleRedirectUrlAsync();
            if (redirectUrl != null) return LocalRedirect(redirectUrl);

            if (!ModelState.IsValid) return View(model);

            AccountResult result = await accountService.ChooseRoleAsync(model);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }
            return LocalRedirect(result.RedirectUrl!);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi lưu vai trò cho tài khoản Google");
            ModelState.AddModelError(string.Empty, GenericError);
            return View(model);
        }
    }

    // =====================================================================
    // ĐĂNG XUẤT
    // =====================================================================
    // Bắt buộc POST + antiforgery: một <a href="/Account/Logout"> trên trang lạ không thể đăng xuất bạn.
    // Cách chạy: xóa cookie đăng nhập rồi về trang chủ.
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        try
        {
            await accountService.LogoutAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi đăng xuất");
        }
        // Dù có lỗi vẫn về trang chủ.
        return RedirectToAction("Index", "LandingPage");
    }

    // =====================================================================
    // KHÔNG CÓ QUYỀN
    // =====================================================================
    // Cách chạy: hỏi AccountService lý do bị chặn (nếu biết) rồi hiện trang "Không có quyền".
    [HttpGet]   // AccessDeniedPath trong Program.cs trỏ tới đây; returnUrl = trang vừa bị từ chối
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        try
        {
            string? message = accountService.GetAccessDeniedMessage(returnUrl);
            if (message != null) TempData["Message"] = message;
            return View(model: returnUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang không có quyền");
            return RedirectToAction("Index", "LandingPage");
        }
    }

    // =====================================================================
    // HÀM PHỤ
    // =====================================================================

    // Đưa lỗi của service lên form (string.Empty -> hiện ở validation-summary).
    private void AddErrors(AccountResult result)
    {
        try
        {
            foreach (string error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi hiển thị lỗi lên form");
            ModelState.AddModelError(string.Empty, GenericError);
        }
    }
}
