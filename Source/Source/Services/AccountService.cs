using System.Security.Claims;                   // ClaimTypes.Email, ClaimTypes.Name, FindFirstValue
using System.Text;                              // Encoding.UTF8
using Microsoft.AspNetCore.Authentication;      // AuthenticationProperties, AuthenticationScheme, SignOutAsync
using Microsoft.AspNetCore.Identity;            // UserManager, SignInManager, IdentityResult, IdentityConstants
using Microsoft.AspNetCore.WebUtilities;        // WebEncoders (Base64Url)
using Microsoft.EntityFrameworkCore.Storage;    // IDbContextTransaction
using Source.Constants;                         // AppRoles, AccountStatuses, ConsentPurposes
using Source.Models.Entities;                   // User
using Source.Models.Results;                    // AccountResult
using Source.Models.ViewModels;                 // LoginViewModel, RegisterViewModel, ...
using Source.Repositories.Interfaces;           // IRepository<User> (mở transaction)
using Source.Services.Interfaces;               // các service tạo hồ sơ, consent, email
// SignInResult có ở cả Identity và Mvc -> ghi rõ dùng bản của Identity.
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IAccountService.
    ///
    /// UserManager / SignInManager là lớp có sẵn của ASP.NET Identity:
    /// UserManager lo băm mật khẩu, sinh token, đọc ghi bảng Users / UserRoles / UserLogins;
    /// SignInManager lo kiểm tra mật khẩu, đếm lần sai và ghi / xóa cookie đăng nhập.
    /// Cả hai dùng chung AppDbContext với các repository nên nằm chung transaction được.
    /// </summary>
    public class AccountService : IAccountService
    {
        // Phiên bản điều khoản người dùng đồng ý; đổi khi cập nhật điều khoản.
        private const string TermsVersion = "2026-12";

        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IRepository<User> _userRepository;
        private readonly IStudentProfileService _studentProfileService;
        private readonly IEmployerProfileService _employerProfileService;
        private readonly IUserConsentService _userConsentService;
        private readonly IEmailOutboxService _emailOutboxService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly LinkGenerator _linkGenerator;
        private readonly ILogger<AccountService> _logger;

        public AccountService(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IRepository<User> userRepository,
            IStudentProfileService studentProfileService,
            IEmployerProfileService employerProfileService,
            IUserConsentService userConsentService,
            IEmailOutboxService emailOutboxService,
            IHttpContextAccessor httpContextAccessor,   // đọc người dùng hiện tại, IP, địa chỉ web
            LinkGenerator linkGenerator,                // tạo đường dẫn tới action (giống Url.Action trong controller)
            ILogger<AccountService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userRepository = userRepository;
            _studentProfileService = studentProfileService;
            _employerProfileService = employerProfileService;
            _userConsentService = userConsentService;
            _emailOutboxService = emailOutboxService;
            _httpContextAccessor = httpContextAccessor;
            _linkGenerator = linkGenerator;
            _logger = logger;
        }

        // Request đang xử lý. Service này chỉ dùng trong request web (đăng nhập luôn gắn với cookie của request).
        private HttpContext CurrentHttpContext
        {
            get
            {
                HttpContext? context = _httpContextAccessor.HttpContext;
                if (context == null)
                {
                    throw new InvalidOperationException("AccountService chỉ dùng được trong một HTTP request.");
                }
                return context;
            }
        }

        // =====================================================================
        // ĐĂNG NHẬP
        // =====================================================================

        public async Task<string?> GetSignedInHomeUrlAsync()
        {
            // GetUserAsync đọc Id trong cookie rồi tải User từ DB; null = chưa đăng nhập.
            User? user = await _userManager.GetUserAsync(CurrentHttpContext.User);
            if (user == null)
            {
                return null;
            }
            return await GetHomeUrlAsync(user);
        }

        // Đăng nhập bằng email và mật khẩu. Các bước: tìm tài khoản -> kiểm tra mật khẩu, khóa tạm, xác nhận email
        // -> kiểm tra Admin có khóa không -> ghi cookie -> trả về trang đích.
        public async Task<AccountResult> LoginAsync(LoginViewModel model)
        {
            // Tìm theo NormalizedEmail (không phân biệt hoa thường).
            User? user = await _userManager.FindByEmailAsync(model.Email);
            // Không có user hoặc đã xóa mềm -> báo chung chung, không nói "email không tồn tại".
            if (user == null || user.DeletedAt != null)
            {
                return AccountResult.Fail("Email hoặc mật khẩu không đúng.");
            }

            // Tài khoản tạo bằng Google chưa có mật khẩu: nói rõ cách đăng nhập thay vì báo "sai mật khẩu".
            if (!await _userManager.HasPasswordAsync(user))
            {
                return AccountResult.Fail(
                    "Tài khoản này được tạo bằng Google và chưa có mật khẩu. Hãy bấm \"Đăng nhập bằng Google\", hoặc dùng \"Quên mật khẩu?\" để tạo mật khẩu.");
            }

            // Kiểm tra mật khẩu (so hash PBKDF2), đếm lần sai, kiểm tra email đã xác nhận.
            // CHƯA ghi cookie: còn phải kiểm tra AccountStatus ở dưới.
            // lockoutOnFailure: true -> sai thì cộng AccessFailedCount, đủ 5 lần thì khóa 15 phút.
            // Tài khoản chỉ đăng nhập bằng Google (không có PasswordHash) luôn thất bại ở đây.
            IdentitySignInResult result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);

            // Đang bị khóa tạm thời (LockoutEnd > hiện tại).
            if (result.IsLockedOut)
            {
                return AccountResult.Fail("Bạn đã nhập sai 5 lần. Vui lòng thử lại sau 15 phút.");
            }
            // Mật khẩu đúng nhưng chưa xác nhận email (RequireConfirmedEmail trong Program.cs).
            if (result.IsNotAllowed)
            {
                return AccountResult.Fail("Bạn cần xác nhận email trước khi đăng nhập.");
            }
            // Sai mật khẩu.
            if (!result.Succeeded)
            {
                return AccountResult.Fail("Email hoặc mật khẩu không đúng.");
            }

            // Trạng thái do Admin quản lý: bị tạm khóa / vô hiệu hóa thì không cho vào.
            if (IsBlockedByAdmin(user))
            {
                return AccountResult.Fail("Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên.");
            }

            // Lưu thời điểm đăng nhập gần nhất (giờ UTC).
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            // Ghi cookie UefNetwork.Auth. isPersistent = RememberMe: true thì cookie còn sau khi đóng trình duyệt.
            await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);

            string redirectUrl = await ResolveRedirectUrlAsync(user, model.ReturnUrl);
            return AccountResult.Success(redirectUrl);
        }

        // =====================================================================
        // ĐĂNG KÝ
        // =====================================================================

        public string NormalizeAccountType(string? type)
        {
            if (type == AppRoles.Employer)
            {
                return AppRoles.Employer;
            }
            return AppRoles.Student;
        }

        // Đăng ký tài khoản. Tạo user, vai trò, hồ sơ trong một transaction rồi xếp email xác nhận.
        public async Task<AccountResult> RegisterAsync(RegisterViewModel model)
        {
            // Không tin giá trị từ form (có thể bị sửa thành "Admin" bằng DevTools): chỉ cho Student / Employer.
            if (!IsSelfServiceRole(model.AccountType))
            {
                return AccountResult.Fail("Loại tài khoản không hợp lệ.");
            }

            User user = new User();
            user.UserName = model.Email;                    // dùng email làm UserName
            user.Email = model.Email;
            user.AccountStatus = AccountStatuses.Active;    // EmailConfirmed mặc định false -> phải xác nhận email
            user.CreatedAt = DateTime.UtcNow;

            // Tạo tài khoản + vai trò + hồ sơ trong MỘT transaction: lỗi giữa chừng thì không để lại dữ liệu dở.
            // await using: rời khối mà chưa Commit (return sớm hoặc exception) thì transaction tự Rollback.
            await using (IDbContextTransaction transaction = await _userRepository.BeginTransactionAsync())
            {
                // Kiểm tra chính sách mật khẩu + email trùng, băm mật khẩu, INSERT vào Users.
                IdentityResult created = await _userManager.CreateAsync(user, model.Password);
                if (!created.Succeeded)
                {
                    return AccountResult.Fail(DescribeRegisterErrors(created));
                }

                await AddRoleProfileAndConsentAsync(user, model.AccountType, model.FullName);

                // Mọi thao tác thành công -> ghi hẳn vào DB.
                await transaction.CommitAsync();
            }

            // Gửi link xác nhận. Đặt SAU Commit: user đã chắc chắn tồn tại.
            // Lỗi gửi email không làm hỏng việc đăng ký (tài khoản đã được tạo).
            AccountResult success = AccountResult.Success();
            bool emailQueued = await SendConfirmationEmailAsync(user);
            if (!emailQueued)
            {
                success.Message = "Tài khoản đã được tạo nhưng chưa gửi được email xác nhận. Vui lòng liên hệ quản trị viên.";
            }
            return success;
        }

        // =====================================================================
        // XÁC NHẬN EMAIL
        // =====================================================================

        public async Task<bool> ConfirmEmailAsync(Guid userId, string? code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return false;
            }

            User? user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return false;
            }

            // code bị sửa tay, không giải mã được -> coi như link sai.
            string? token = DecodeToken(code);
            if (token == null)
            {
                return false;
            }

            // Kiểm tra token; đúng thì đặt EmailConfirmed = 1.
            IdentityResult result = await _userManager.ConfirmEmailAsync(user, token);
            return result.Succeeded;
        }

        // =====================================================================
        // QUÊN / ĐẶT LẠI MẬT KHẨU
        // =====================================================================

        public async Task SendPasswordResetLinkAsync(string email)
        {
            User? user = await _userManager.FindByEmailAsync(email);
            // Chỉ gửi khi email có thật, chưa bị xóa VÀ đã xác nhận.
            // Hàm không trả về gì -> người gọi không dò được email nào đã đăng ký.
            if (user == null || user.DeletedAt != null || !await _userManager.IsEmailConfirmedAsync(user))
            {
                return;
            }

            // Token đặt lại mật khẩu: mất hiệu lực khi mật khẩu đổi (SecurityStamp đổi).
            string token = await _userManager.GeneratePasswordResetTokenAsync(user);
            string code = EncodeToken(token);
            // Link tuyệt đối: https://.../Account/ResetPassword?email=...&code=...
            string link = BuildAbsoluteUrl("ResetPassword", "Account", new { email = user.Email, code });

            await _emailOutboxService.EnqueueAsync(user.Email!, "Đặt lại mật khẩu UEF Network",
                $"<p>Bấm vào <a href=\"{link}\">liên kết này</a> để đặt mật khẩu mới.</p>",
                "RESET_PASSWORD", user.Id);
            // Chỉ để test khi chưa có SMTP; xóa trước khi chạy thật.
            _logger.LogInformation("Link đặt lại mật khẩu cho {Email}: {Link}", user.Email, link);
        }

        // Đặt lại mật khẩu bằng token trong email.
        public async Task<AccountResult> ResetPasswordAsync(ResetPasswordViewModel model)
        {
            User? user = await _userManager.FindByEmailAsync(model.Email);
            // user == null: vẫn báo thành công như bình thường (không lộ email có tồn tại hay không).
            if (user == null)
            {
                return AccountResult.Success();
            }

            // Token trong ô ẩn bị sửa, không giải mã được.
            string? token = DecodeToken(model.Token);
            if (token == null)
            {
                return AccountResult.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
            }

            // Kiểm tra token + chính sách mật khẩu, băm mật khẩu mới, đổi SecurityStamp
            // -> mọi phiên đăng nhập cũ (máy khác) sẽ bị đăng xuất.
            // Tài khoản chỉ có Google (chưa có mật khẩu) cũng đặt được mật khẩu đầu tiên ở đây.
            IdentityResult result = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (!result.Succeeded)
            {
                return AccountResult.Fail(result.Errors.Select(error => error.Description));
            }
            return AccountResult.Success();
        }

        // =====================================================================
        // ĐĂNG NHẬP BẰNG GOOGLE
        // =====================================================================

        public async Task<AuthenticationProperties?> PrepareExternalLoginAsync(string provider, string? returnUrl, string? accountType)
        {
            // Chỉ chấp nhận nhà cung cấp đã đăng ký trong Program.cs ("Google").
            // Challenge với tên scheme lạ sẽ ném exception -> chặn trước.
            IEnumerable<AuthenticationScheme> schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
            if (!schemes.Any(scheme => scheme.Name == provider))
            {
                return null;
            }

            // Chỉ mang theo loại tài khoản hợp lệ; giá trị lạ thì bỏ (người dùng vẫn chọn lại ở trang chọn vai trò).
            string? selectedType = null;
            if (accountType != null && IsSelfServiceRole(accountType))
            {
                selectedType = accountType;
            }

            // URL Google sẽ trả về SAU KHI middleware xử lý xong /signin-google.
            // Giá trị null không xuất hiện trong URL.
            string callbackUrl = BuildPath("ExternalLoginCallback", "Account", new { returnUrl, accountType = selectedType });
            // Gói callbackUrl + tên provider vào "state"; state này được ký và mã hóa trước khi gửi sang Google.
            AuthenticationProperties properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, callbackUrl);
            return properties;
        }

        // Xử lý kết quả Google trả về; luôn xóa cookie tạm khi xong.
        public async Task<AccountResult> HandleExternalLoginAsync(string? returnUrl, string? remoteError, string? accountType)
        {
            try
            {
                return await SignInWithExternalLoginAsync(returnUrl, remoteError, accountType);
            }
            finally
            {
                // Thành công hay thất bại (kể cả exception) thì cookie tạm Identity.External cũng đã hết việc -> xóa.
                await ClearExternalCookieAsync();
            }
        }

        // Phần chính của đăng nhập Google. Middleware đã ghi cookie tạm Identity.External trước khi vào đây.
        private async Task<AccountResult> SignInWithExternalLoginAsync(string? returnUrl, string? remoteError, string? accountType)
        {
            // Người dùng bấm "Hủy" trên trang Google, hoặc Google báo lỗi.
            // Không đưa remoteError lên giao diện: đó là chữ lấy từ URL, ai cũng sửa được.
            if (remoteError != null)
            {
                return AccountResult.Fail("Đăng nhập bằng Google không thành công. Vui lòng thử lại.");
            }

            // Đọc cookie tạm: LoginProvider = "Google", ProviderKey = mã tài khoản Google (claim "sub"),
            // Principal = các claim Google trả về (email, họ tên...).
            ExternalLoginInfo? info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                return AccountResult.Fail("Không đọc được thông tin từ Google. Vui lòng thử lại.");
            }

            // Đã từng đăng nhập bằng tài khoản Google này -> tra bảng UserLogins.
            User? user = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);

            if (user == null)
            {
                // Lần đầu dùng tài khoản Google này: tìm tài khoản cùng email để liên kết, không có thì tạo mới.
                AccountResult? failure = null;
                bool linkedExistingAccount = false;

                // Tạo / sửa user và ghi UserLogins trong MỘT transaction: lỗi giữa chừng thì không để lại user dở.
                await using (IDbContextTransaction transaction = await _userRepository.BeginTransactionAsync())
                {
                    (user, linkedExistingAccount, failure) = await FindOrCreateUserForExternalLoginAsync(info);
                    if (failure != null || user == null)
                    {
                        // return trước Commit -> transaction tự Rollback.
                        return failure ?? AccountResult.Fail("Không liên kết được tài khoản Google. Vui lòng thử lại.");
                    }
                    await transaction.CommitAsync();
                }

                // Báo qua email khi Google vừa được gắn vào tài khoản có sẵn (lỗi gửi không chặn đăng nhập).
                if (linkedExistingAccount)
                {
                    await SendExternalLoginLinkedEmailAsync(user, info.ProviderDisplayName ?? info.LoginProvider);
                }
            }

            // Các kiểm tra giống đăng nhập bằng mật khẩu.
            // Đã xóa mềm, bị đình chỉ hoặc vô hiệu hóa -> không cho vào.
            if (user.DeletedAt != null || IsBlockedByAdmin(user))
            {
                return AccountResult.Fail("Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên.");
            }
            // Đang bị khóa tạm thời do nhập sai mật khẩu nhiều lần -> Google cũng không mở khóa được.
            if (await _userManager.IsLockedOutAsync(user))
            {
                return AccountResult.Fail("Tài khoản đang bị khóa tạm thời. Vui lòng thử lại sau.");
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            // Ghi cookie chính UefNetwork.Auth. Tham số thứ 3 lưu claim "amr" = Google (đăng nhập bằng cách nào).
            await _signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);

            string redirectUrl = await ResolveRedirectUrlAsync(user, returnUrl);
            AccountResult success = AccountResult.Success(redirectUrl);
            // Chưa chọn vai trò -> mang theo họ tên Google và loại tài khoản đã chọn ở trang Đăng ký để điền sẵn.
            if (user.AccountStatus == AccountStatuses.PendingRoleSelection)
            {
                success.PrefillName = info.Principal.FindFirstValue(ClaimTypes.Name);
                if (accountType != null && IsSelfServiceRole(accountType))
                {
                    success.PrefillAccountType = accountType;
                }
            }
            return success;
        }

        // Tìm tài khoản cho một tài khoản Google CHƯA từng liên kết, rồi liên kết.
        // Trả về: user, có phải gắn vào tài khoản có sẵn không, và lỗi (null = thành công).
        // Phải gọi bên trong transaction của người gọi.
        private async Task<(User? User, bool LinkedExisting, AccountResult? Failure)> FindOrCreateUserForExternalLoginAsync(ExternalLoginInfo info)
        {
            string? email = info.Principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrEmpty(email))
            {
                return (null, false, AccountResult.Fail("Tài khoản Google không cung cấp email."));
            }

            // Chỉ tin email Google ĐÃ xác minh. Nếu không, ai đó tạo tài khoản Google bằng email của bạn
            // (chưa xác minh) là đăng nhập được vào tài khoản của bạn.
            if (info.Principal.FindFirstValue("email_verified") != "true")
            {
                return (null, false, AccountResult.Fail(
                    "Email của tài khoản Google này chưa được Google xác minh. Hãy xác minh email với Google hoặc đăng ký bằng email và mật khẩu."));
            }

            // Đã có tài khoản cùng email (đăng ký thủ công bằng email + mật khẩu) -> liên kết vào tài khoản đó.
            User? user = await _userManager.FindByEmailAsync(email);
            bool linkedExisting = user != null;

            if (user == null)
            {
                // Người dùng hoàn toàn mới -> tạo User KHÔNG có mật khẩu.
                user = new User();
                user.UserName = email;
                user.Email = email;
                user.EmailConfirmed = true;                                  // Google đã xác minh email
                user.AccountStatus = AccountStatuses.PendingRoleSelection;   // 0: chờ chọn vai trò
                user.CreatedAt = DateTime.UtcNow;

                // CreateAsync KHÔNG truyền mật khẩu -> PasswordHash = NULL.
                IdentityResult created = await _userManager.CreateAsync(user);
                if (!created.Succeeded)
                {
                    return (null, false, AccountResult.Fail("Không tạo được tài khoản. Vui lòng thử lại."));
                }
            }
            else
            {
                // Không liên kết vào tài khoản đã xóa / bị khóa bởi Admin.
                if (user.DeletedAt != null || IsBlockedByAdmin(user))
                {
                    return (null, false, AccountResult.Fail("Tài khoản đã bị khóa. Vui lòng liên hệ quản trị viên."));
                }

                if (!user.EmailConfirmed)
                {
                    // Tài khoản thủ công chưa xác nhận email: có thể do người khác đăng ký bằng email của bạn.
                    // Google chứng minh bạn sở hữu email -> xác nhận email và xóa mật khẩu do người kia đặt.
                    // (Chủ thật muốn dùng mật khẩu thì bấm "Quên mật khẩu?" để đặt lại.)
                    user.EmailConfirmed = true;
                    EnsureSucceeded(await _userManager.UpdateAsync(user), "xác nhận email");
                    if (await _userManager.HasPasswordAsync(user))
                    {
                        // Cũng đổi SecurityStamp -> phiên đăng nhập cũ bị đăng xuất.
                        EnsureSucceeded(await _userManager.RemovePasswordAsync(user), "xóa mật khẩu chưa xác nhận");
                    }
                }
                // Email đã xác nhận: giữ nguyên mật khẩu -> đăng nhập được bằng CẢ mật khẩu lẫn Google.
            }

            // Ghi một dòng vào UserLogins: lần sau tìm thấy ngay bằng FindByLoginAsync.
            IdentityResult linked = await _userManager.AddLoginAsync(user, info);
            if (!linked.Succeeded)
            {
                return (null, false, AccountResult.Fail("Không liên kết được tài khoản Google. Vui lòng thử lại."));
            }
            return (user, linkedExisting, null);
        }

        // Báo cho chủ tài khoản biết Google vừa được liên kết. Lỗi chỉ ghi log.
        private async Task SendExternalLoginLinkedEmailAsync(User user, string providerName)
        {
            try
            {
                await _emailOutboxService.EnqueueAsync(user.Email!, $"Đã liên kết {providerName} với tài khoản UEF Network",
                    $"<p>Tài khoản {providerName} ({user.Email}) vừa được liên kết với tài khoản UEF Network của bạn.</p>"
                    + $"<p>Từ nay bạn có thể đăng nhập bằng {providerName} hoặc bằng email và mật khẩu như trước.</p>"
                    + "<p>Nếu không phải bạn thực hiện, hãy đổi mật khẩu và liên hệ quản trị viên.</p>",
                    "EXTERNAL_LOGIN_LINKED", user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo email báo liên kết đăng nhập ngoài cho {Email}", user.Email);
            }
        }

        // =====================================================================
        // CHỌN VAI TRÒ (tài khoản Google mới)
        // =====================================================================

        public async Task<string?> GetChooseRoleRedirectUrlAsync()
        {
            User? user = await _userManager.GetUserAsync(CurrentHttpContext.User);
            // AccountController có [AllowAnonymous] nên phải tự kiểm tra đã đăng nhập chưa.
            if (user == null)
            {
                return BuildPath("Login", "Account", null);
            }
            // Đã có vai trò rồi -> không cho chọn lại.
            if (user.AccountStatus != AccountStatuses.PendingRoleSelection)
            {
                return await GetHomeUrlAsync(user);
            }
            return null;
        }

        // Lưu vai trò cho tài khoản Google mới rồi làm mới cookie để vai trò có hiệu lực ngay.
        public async Task<AccountResult> ChooseRoleAsync(ChooseRoleViewModel model)
        {
            // Kiểm tra lại ở đây (không chỉ trông vào controller): chặn gửi form hai lần hoặc gửi lại để đổi vai trò.
            string? redirectUrl = await GetChooseRoleRedirectUrlAsync();
            if (redirectUrl != null)
            {
                return AccountResult.Success(redirectUrl);
            }

            // Giống đăng ký: không tin giá trị từ form, chỉ cho Student / Employer.
            if (!IsSelfServiceRole(model.AccountType))
            {
                return AccountResult.Fail("Loại tài khoản không hợp lệ.");
            }

            // GetUserAsync trả về cùng một đối tượng User đã tải ở trên (DbContext nhớ theo Id), không truy vấn lại.
            User user = (await _userManager.GetUserAsync(CurrentHttpContext.User))!;

            // Vai trò + hồ sơ + đồng ý điều khoản + trạng thái: tất cả hoặc không gì cả.
            await using (IDbContextTransaction transaction = await _userRepository.BeginTransactionAsync())
            {
                await AddRoleProfileAndConsentAsync(user, model.AccountType, model.FullName);

                // Hết trạng thái chờ -> 1 = Active.
                user.AccountStatus = AccountStatuses.Active;
                EnsureSucceeded(await _userManager.UpdateAsync(user), "cập nhật trạng thái tài khoản");

                await transaction.CommitAsync();
            }

            // Cookie hiện tại được tạo khi user CHƯA có vai trò -> không có claim role.
            // RefreshSignInAsync ghi lại cookie với vai trò mới, nếu không [Authorize(Policy=...)] vẫn từ chối.
            await _signInManager.RefreshSignInAsync(user);
            string homeUrl = await GetHomeUrlAsync(user);
            return AccountResult.Success(homeUrl);
        }

        // =====================================================================
        // ĐĂNG XUẤT / KHÔNG CÓ QUYỀN
        // =====================================================================

        public async Task LogoutAsync()
        {
            // Xóa cookie UefNetwork.Auth (và cookie đăng nhập ngoài nếu có).
            await _signInManager.SignOutAsync();
        }

        // Giải thích lý do bị chặn nếu đoán được; không thì trả null.
        public string? GetAccessDeniedMessage(string? returnUrl)
        {
            // Employer bị chặn ở trang của nhà tuyển dụng -> lý do gần như chắc chắn là công ty chưa được xác minh
            // (policy "ApprovedEmployer"). Giải thích rõ thay vì chỉ báo "không có quyền".
            bool isEmployer = CurrentHttpContext.User.IsInRole(AppRoles.Employer);
            bool fromEmployerPage = returnUrl != null && returnUrl.StartsWith("/Employer", StringComparison.OrdinalIgnoreCase);
            if (isEmployer && fromEmployerPage)
            {
                return "Công ty của bạn chưa được xác minh. Hoàn tất hồ sơ công ty để mở chức năng tuyển dụng.";
            }
            return null;
        }

        // =====================================================================
        // HÀM PHỤ
        // =====================================================================

        // Chỉ Student / Employer được tự chọn. Admin chỉ được tạo bằng IdentitySeeder.
        private static bool IsSelfServiceRole(string accountType)
        {
            return accountType == AppRoles.Student || accountType == AppRoles.Employer;
        }

        // Admin đình chỉ / vô hiệu hóa tài khoản.
        private static bool IsBlockedByAdmin(User user)
        {
            return user.AccountStatus == AccountStatuses.Suspended || user.AccountStatus == AccountStatuses.Deactivated;
        }

        // Thêm vai trò, tạo hồ sơ tương ứng và ghi nhận đồng ý điều khoản.
        // Phải gọi bên trong transaction của người gọi.
        private async Task AddRoleProfileAndConsentAsync(User user, string accountType, string fullName)
        {
            // INSERT UserRoles. Lỗi (ví dụ chưa seed vai trò) -> ném exception để transaction Rollback.
            EnsureSucceeded(await _userManager.AddToRoleAsync(user, accountType), "gán vai trò");

            // INSERT StudentProfiles / EmployerProfiles.
            if (accountType == AppRoles.Student)
            {
                await _studentProfileService.CreateAsync(user.Id, fullName);
            }
            else
            {
                await _employerProfileService.CreateAsync(user.Id, fullName, null, null);   // jobTitle, phone để sau
            }

            // Lưu bằng chứng người dùng đã đồng ý điều khoản: mục đích, phiên bản chính sách, IP.
            string? ipAddress = CurrentHttpContext.Connection.RemoteIpAddress?.ToString();
            await _userConsentService.GrantAsync(user.Id, ConsentPurposes.TermsOfService, TermsVersion, ipAddress);
        }

        // Đổi lỗi tạo tài khoản của Identity thành câu dễ hiểu.
        // Email trùng (UserName = email nên báo trùng cả hai) -> gợi ý đăng nhập, kể cả bằng Google
        // (tài khoản có thể đã được tạo bằng Google trước đó). Các lỗi khác (mật khẩu yếu...) giữ nguyên.
        // Cách chạy: gộp hai lỗi trùng email / trùng tên đăng nhập thành một câu, các lỗi khác giữ nguyên.
        private static List<string> DescribeRegisterErrors(IdentityResult result)
        {
            List<string> messages = new List<string>();
            bool duplicateEmail = false;
            foreach (IdentityError error in result.Errors)
            {
                if (error.Code == "DuplicateEmail" || error.Code == "DuplicateUserName")
                {
                    duplicateEmail = true;
                }
                else
                {
                    messages.Add(error.Description);
                }
            }
            if (duplicateEmail)
            {
                messages.Insert(0, "Email này đã được đăng ký. Hãy đăng nhập bằng mật khẩu, hoặc bấm \"Đăng nhập bằng Google\" nếu đây là Gmail của bạn.");
            }
            return messages;
        }

        // Thao tác Identity thất bại ở chỗ "không được phép thất bại" -> ném exception kèm lý do.
        private static void EnsureSucceeded(IdentityResult result, string action)
        {
            if (!result.Succeeded)
            {
                string reasons = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Không thể {action}: {reasons}");
            }
        }

        // Tạo token xác nhận email, xếp email vào hàng đợi. Trả về false nếu lỗi (đã ghi log).
        private async Task<bool> SendConfirmationEmailAsync(User user)
        {
            try
            {
                // Token do DataProtection ký, gắn với SecurityStamp của user, mặc định hết hạn sau 1 ngày.
                string token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                string code = EncodeToken(token);
                // URL tuyệt đối https://localhost:7157/Account/ConfirmEmail?userId=...&code=...
                string link = BuildAbsoluteUrl("ConfirmEmail", "Account", new { userId = user.Id, code });

                // Chỉ ghi vào bảng EmailOutbox; EmailOutboxSender chạy nền sẽ gửi thật.
                await _emailOutboxService.EnqueueAsync(user.Email!, "Xác nhận email UEF Network",
                    $"<p>Bấm vào <a href=\"{link}\">liên kết này</a> để kích hoạt tài khoản.</p>",
                    "CONFIRM_EMAIL",   // templateCode: để thống kê / lọc
                    user.Id);

                // Khi chưa cấu hình SMTP: lấy link trong cửa sổ Output để test. Xóa trước khi chạy thật.
                _logger.LogInformation("Link xác nhận email cho {Email}: {Link}", user.Email, link);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo email xác nhận cho {Email}", user.Email);
                return false;
            }
        }

        // Xóa cookie tạm của đăng nhập ngoài. Lỗi ở đây không được che mất kết quả chính -> chỉ ghi log.
        private async Task ClearExternalCookieAsync()
        {
            try
            {
                await CurrentHttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa cookie đăng nhập ngoài");
            }
        }

        // Có returnUrl nội bộ hợp lệ -> quay lại đó; không thì về trang chủ theo vai trò.
        private async Task<string> ResolveRedirectUrlAsync(User user, string? returnUrl)
        {
            // Tài khoản chưa chọn vai trò luôn phải chọn trước, bỏ qua returnUrl.
            if (user.AccountStatus != AccountStatuses.PendingRoleSelection && IsLocalUrl(returnUrl))
            {
                return returnUrl!;
            }
            return await GetHomeUrlAsync(user);
        }

        // Trang chủ theo vai trò.
        private async Task<string> GetHomeUrlAsync(User user)
        {
            // Tài khoản chưa chọn vai trò (tạo từ Google) luôn bị đưa về trang chọn, dù đăng nhập bằng cách nào.
            if (user.AccountStatus == AccountStatuses.PendingRoleSelection)
            {
                return BuildPath("ChooseRole", "Account", null);
            }

            IList<string> roles = await _userManager.GetRolesAsync(user);   // đọc UserRoles + Roles
            if (roles.Contains(AppRoles.Admin))
            {
                return BuildPath("Index", "AdminDashboard", null);
            }
            if (roles.Contains(AppRoles.Employer))
            {
                return BuildPath("Index", "EmployerDashboard", null);
            }
            return BuildPath("Index", "LandingPage", null);   // Student: sau này đổi thành trang sinh viên
        }

        // Chỉ chấp nhận đường dẫn nội bộ ("/..."), chặn open redirect kiểu ?returnUrl=https://web-gia-mao
        // hoặc "//web-gia-mao" (trình duyệt hiểu là https://web-gia-mao). Cùng quy tắc với Url.IsLocalUrl.
        private static bool IsLocalUrl(string? url)
        {
            if (string.IsNullOrEmpty(url) || url[0] != '/')
            {
                return false;
            }
            if (url.Length == 1)
            {
                return true;
            }
            return url[1] != '/' && url[1] != '\\';
        }

        // Đường dẫn tương đối tới action, ví dụ "/Account/Login".
        private string BuildPath(string action, string controller, object? values)
        {
            string? path = _linkGenerator.GetPathByAction(CurrentHttpContext, action, controller, values);
            return path ?? "/";
        }

        // Đường dẫn tuyệt đối (có https://tên-miền) để đặt trong email.
        private string BuildAbsoluteUrl(string action, string controller, object? values)
        {
            string? url = _linkGenerator.GetUriByAction(CurrentHttpContext, action, controller, values);
            if (url == null)
            {
                throw new InvalidOperationException($"Không tạo được đường dẫn tới {controller}/{action}.");
            }
            return url;
        }

        // Token có ký tự + / = (làm hỏng URL) -> mã hóa Base64Url trước khi đưa vào link.
        private static string EncodeToken(string token)
        {
            return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        }

        // Giải mã ngược Base64Url -> token gốc. null = chuỗi không hợp lệ (bị sửa tay).
        private static string? DecodeToken(string code)
        {
            try
            {
                return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
