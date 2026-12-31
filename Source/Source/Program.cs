using Microsoft.AspNetCore.Authentication;   // ClaimActions.MapCustomJson
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Authorization;
using Source.Constants;
using Source.Data;
using Source.Utilities;
using Source.Models.Entities;
using Source.Repositories;
using Source.Repositories.Interfaces;
using Source.Services;
using Source.Services.Interfaces;
using Source.Hubs;

// =====================================================================
// Program.cs: điểm bắt đầu của ứng dụng. Chạy từ trên xuống, gồm 4 phần:
//   1. builder.Services.Add...  : đăng ký dịch vụ (MVC, DB, đăng nhập, repository, service).
//   2. builder.Build()          : khóa danh sách dịch vụ và tạo ứng dụng.
//   3. app.Use...               : xếp các middleware; mỗi request đi lần lượt qua chúng theo đúng thứ tự viết ở đây.
//   4. app.Map... và app.Run()  : khai báo đường dẫn rồi bắt đầu nhận request.
// Một request đi theo đường: middleware -> controller -> service -> repository -> AppDbContext -> SQL Server.
// =====================================================================

// Đọc cấu hình theo thứ tự: appsettings.json -> appsettings.{môi trường}.json -> User Secrets (khi Development)
// -> biến môi trường -> tham số dòng lệnh. Nguồn đọc sau ghi đè nguồn đọc trước.
var builder = WebApplication.CreateBuilder(args);

// Giấy phép và phông chữ cho báo cáo PDF
DashboardPdfReport.Configure();

// ===== MVC: Controller + View =====
// Đăng ký MVC (controller có view Razor) cho toàn bộ ứng dụng.
builder.Services.AddControllersWithViews(options =>
{
    // Tự kiểm tra antiforgery token cho MỌI request POST/PUT/PATCH/DELETE (GET thì bỏ qua).
    // Chặn tấn công CSRF: trang web lạ không thể gửi form thay người dùng đang đăng nhập.
    // Form viết bằng tag helper <form asp-controller=...> tự chèn token nên không cần làm thêm gì.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // Thông báo mặc định của model binding (khi giá trị gửi lên sai kiểu, bỏ trống...) bằng tiếng Việt
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Vui lòng nhập thông tin này.");
    messages.SetMissingBindRequiredValueAccessor(field => $"Vui lòng nhập {field}.");
    messages.SetMissingKeyOrValueAccessor(() => "Vui lòng nhập thông tin này.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Giá trị \"{value}\" không hợp lệ cho {field}.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị \"{value}\" không hợp lệ.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"Giá trị của {field} không hợp lệ.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
    messages.SetValueIsInvalidAccessor(value => $"Giá trị \"{value}\" không hợp lệ.");
    messages.SetValueMustBeANumberAccessor(field => $"{field} phải là số.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
});

// ===== EF Core + SQL Server (connection string lưu trong User Secrets) =====
// IHttpContextAccessor: cho service đọc request / người dùng hiện tại dù không phải controller.
// AuditLogSaveChangesInterceptor: chen vào mỗi lần SaveChanges để tự ghi nhật ký thay đổi vào bảng AuditLogs.
// AppDbContext là Scoped: mỗi request một đối tượng riêng, mọi repository trong request dùng chung nên lưu trong cùng transaction.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditLogSaveChangesInterceptor>();
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
    options.AddInterceptors(serviceProvider.GetRequiredService<AuditLogSaveChangesInterceptor>());
});

// ===== ASP.NET Core Identity: xác thực bằng bảng Users / Roles trong database =====
// AddIdentity đăng ký UserManager, SignInManager, RoleManager, PasswordHasher (PBKDF2)
// và cookie đăng nhập "Identity.Application". CHỈ được gọi MỘT lần trong toàn bộ Program.cs.
builder.Services.AddIdentity<User, Role>(options =>
    {
        // --- Tài khoản ---
        // Mỗi email chỉ dùng cho một tài khoản (DB cũng có UNIQUE trên NormalizedEmail).
        options.User.RequireUniqueEmail = true;

        // --- Đăng nhập ---
        // Phải bấm link xác nhận trong email thì mới đăng nhập được (EmailConfirmed = 1).
        options.SignIn.RequireConfirmedEmail = true;

        // --- Khóa tạm thời khi nhập sai mật khẩu (chống dò mật khẩu) ---
        // Sai liên tiếp 5 lần thì tài khoản bị khóa (đếm ở cột AccessFailedCount).
        options.Lockout.MaxFailedAccessAttempts = 5;
        // Thời gian khóa: 15 phút (ghi vào cột LockoutEnd).
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        // Tài khoản mới tạo cũng áp dụng khóa (LockoutEnabled = 1, khớp DEFAULT trong DB).
        options.Lockout.AllowedForNewUsers = true;

        // --- Chính sách mật khẩu (Identity kiểm tra khi tạo / đổi / đặt lại mật khẩu) ---
        // Chỉ kiểm tra độ dài: tối thiểu 8 ký tự.
        options.Password.RequiredLength = 8;
        // Mặc định Identity còn bắt chữ hoa, chữ thường, số, ký tự đặc biệt -> tắt hết.
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;   // không bắt số ký tự khác nhau (1 = mặc định, coi như tắt)
    })
    // Lưu user/role bằng EF Core qua AppDbContext (bảng Users, Roles, UserRoles, ...).
    .AddEntityFrameworkStores<AppDbContext>()
    // Thông báo lỗi của Identity (mật khẩu quá ngắn, email trùng...) bằng tiếng Việt
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>()
    // Bộ sinh token cho link xác nhận email và đặt lại mật khẩu.
    .AddDefaultTokenProviders();

// ===== Cookie đăng nhập (do AddIdentity tạo ra ở trên) =====
builder.Services.ConfigureApplicationCookie(options =>
{
    // Chưa đăng nhập mà vào trang có [Authorize] -> chuyển tới đây (kèm ?ReturnUrl=trang-cũ).
    options.LoginPath = "/Account/Login";
    // Đường dẫn đăng xuất.
    options.LogoutPath = "/Account/Logout";
    // Đã đăng nhập nhưng sai vai trò (vd. Student vào /AdminDashboard) -> chuyển tới đây.
    options.AccessDeniedPath = "/Account/AccessDenied";

    // Tên cookie trong trình duyệt (mặc định là ".AspNetCore.Identity.Application").
    options.Cookie.Name = "UefNetwork.Auth";
    // JavaScript trên trang không đọc được cookie -> giảm thiệt hại nếu bị XSS.
    options.Cookie.HttpOnly = true;
    // Chỉ gửi cookie qua HTTPS (app đã bật UseHttpsRedirection).
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    // Không gửi cookie kèm request POST từ trang web khác (thêm một lớp chống CSRF).
    options.Cookie.SameSite = SameSiteMode.Lax;

    // Cookie hết hạn sau 8 giờ không hoạt động.
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    // Còn dùng thì tự gia hạn (khi đã qua nửa thời gian 8 giờ).
    options.SlidingExpiration = true;
});

// ===== Khóa tài khoản có hiệu lực gần như ngay lập tức =====
// Cứ mỗi request, nếu cookie đã quá 1 phút kể từ lần kiểm tra trước, Identity so SecurityStamp
// trong cookie với cột SecurityStamp trong DB. Khác nhau -> cookie bị hủy, phải đăng nhập lại.
// Admin khóa tài khoản / đổi vai trò thì gọi userManager.UpdateSecurityStampAsync(user). (Mặc định 30 phút.)
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);   // ngắn hơn = khóa nhanh hơn, nhưng thêm truy vấn DB
});

// ===== Đăng nhập bằng Google (OAuth2 / OpenID Connect) =====
// Đọc từ User Secrets. Dấu ":" trong khóa = cấp lồng nhau trong cấu hình.
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

// Chỉ bật Google khi máy này đã cấu hình secret.
// Thành viên chưa có secret vẫn chạy app bình thường, chỉ không thấy nút Google ở trang đăng nhập.
if (!string.IsNullOrEmpty(googleClientId) && !string.IsNullOrEmpty(googleClientSecret))
{
    // AddAuthentication() KHÔNG tham số: giữ nguyên scheme mặc định mà AddIdentity đã đặt
    // (cookie Identity.Application), chỉ thêm một "nhà cung cấp ngoài" tên "Google".
    builder.Services.AddAuthentication()
        .AddGoogle(options =>
        {
            // Định danh ứng dụng của bạn với Google.
            options.ClientId = googleClientId;
            // Dùng ở phía server khi đổi "code" lấy access token; trình duyệt không bao giờ thấy.
            options.ClientSecret = googleClientSecret;
            // CallbackPath mặc định là "/signin-google" -> phải khai đúng trong Google Cloud Console.
            // SignInScheme mặc định do AddIdentity đặt = IdentityConstants.ExternalScheme
            // -> kết quả từ Google được ghi vào cookie tạm Identity.External, không phải cookie chính.
            // Scope mặc định: openid, profile, email -> đủ để lấy email và họ tên.

            // Google trả "email_verified" (true/false) nhưng mặc định ASP.NET không chuyển thành claim.
            // Cần claim này để chỉ liên kết với tài khoản đăng ký thủ công khi Google ĐÃ xác minh email,
            // nếu không ai đó có thể tạo tài khoản Google với email của bạn (chưa xác minh) để chiếm tài khoản.
            options.ClaimActions.MapCustomJson("email_verified", json =>
                json.TryGetProperty("email_verified", out var verified)
                && verified.ValueKind == System.Text.Json.JsonValueKind.True ? "true" : "false");
        });
}

// ===== Phân quyền: policy theo vai trò =====
// Handler kiểm tra "NTD đã gia nhập công ty đã xác minh". Scoped vì dùng service -> repository -> AppDbContext.
// Đăng ký Singleton sẽ lỗi "Cannot consume scoped service from singleton".
builder.Services.AddScoped<IAuthorizationHandler, ApprovedEmployerHandler>();

// Đặt tên policy một lần ở đây; controller chỉ ghi [Authorize(Policy = "...")].
builder.Services.AddAuthorizationBuilder()
    // Cookie phải có claim role = "Admin".
    .AddPolicy("AdminOnly", p => p.RequireRole(AppRoles.Admin))
    // Chỉ nhà tuyển dụng (kể cả NTD chưa được duyệt) -> dùng cho dashboard, hồ sơ công ty.
    .AddPolicy("EmployerOnly", p => p.RequireRole(AppRoles.Employer))
    // Chỉ sinh viên.
    .AddPolicy("StudentOnly", p => p.RequireRole(AppRoles.Student))
    // Employer VÀ qua được ApprovedEmployerHandler -> dùng cho đăng tin, xem ứng viên, phỏng vấn.
    .AddPolicy("ApprovedEmployer", p => p
        .RequireRole(AppRoles.Employer)
        .AddRequirements(new ApprovedEmployerRequirement()));

// ===== Gửi email nền: đọc bảng EmailOutbox và gửi qua SMTP (Services/EmailOutboxSender.cs) =====
builder.Services.AddHostedService<EmailOutboxSender>();

// ===== Dependency Injection: Repository & Service (phải đăng ký TRƯỚC builder.Build()) =====
// AddScoped<IGiaoDien, LopCaiDat>(): khi constructor nào cần IGiaoDien thì ASP.NET Core tự tạo LopCaiDat và truyền vào.
// Scoped = mỗi request tạo một đối tượng, hết request thì giải phóng.

// Repository chung: mọi IRepository<T> đều dùng được ngay
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

// ----- Repository: mỗi bảng một repository -----
// Danh mục
builder.Services.AddScoped<IIndustryRepository, IndustryRepository>();
builder.Services.AddScoped<IProvinceRepository, ProvinceRepository>();
builder.Services.AddScoped<IWardRepository, WardRepository>();
builder.Services.AddScoped<IUniversityRepository, UniversityRepository>();
builder.Services.AddScoped<IMajorRepository, MajorRepository>();
builder.Services.AddScoped<ISkillRepository, SkillRepository>();
builder.Services.AddScoped<IApplicationStatusRepository, ApplicationStatusRepository>();
// Công ty & nhà tuyển dụng
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<ICompanyVerificationRepository, CompanyVerificationRepository>();
builder.Services.AddScoped<ICompanyRecruiterRepository, CompanyRecruiterRepository>();
builder.Services.AddScoped<IEmployerProfileRepository, EmployerProfileRepository>();
// Tin tuyển dụng
builder.Services.AddScoped<IJobPostingRepository, JobPostingRepository>();
builder.Services.AddScoped<IJobPostingTranslationRepository, JobPostingTranslationRepository>();
builder.Services.AddScoped<IJobPostingSkillRepository, JobPostingSkillRepository>();
builder.Services.AddScoped<IJobPostingReviewRepository, JobPostingReviewRepository>();
// Sinh viên & CV
builder.Services.AddScoped<IStudentProfileRepository, StudentProfileRepository>();
builder.Services.AddScoped<IStudentEducationRepository, StudentEducationRepository>();
builder.Services.AddScoped<IStudentExperienceRepository, StudentExperienceRepository>();
builder.Services.AddScoped<IStudentSkillRepository, StudentSkillRepository>();
builder.Services.AddScoped<ICVRepository, CVRepository>();
builder.Services.AddScoped<IRecruitmentTagRepository, RecruitmentTagRepository>();
builder.Services.AddScoped<ICVParsedSkillRepository, CVParsedSkillRepository>();
// Ứng tuyển, phỏng vấn, tin nhắn, AI so khớp
builder.Services.AddScoped<IApplicationRepository, ApplicationRepository>();
builder.Services.AddScoped<IApplicationStatusHistoryRepository, ApplicationStatusHistoryRepository>();
builder.Services.AddScoped<IInterviewRepository, InterviewRepository>();
builder.Services.AddScoped<IInterviewSlotRepository, InterviewSlotRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IMatchingResultRepository, MatchingResultRepository>();
builder.Services.AddScoped<IMatchingResultSkillRepository, MatchingResultSkillRepository>();
builder.Services.AddScoped<IAISuggestionRepository, AISuggestionRepository>();
// Thông báo, email, nhật ký
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
builder.Services.AddScoped<IUserConsentRepository, UserConsentRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IExportLogRepository, ExportLogRepository>();

// ----- Service: mỗi nhóm nghiệp vụ một service -----
builder.Services.AddScoped<IIndustryService, IndustryService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IUniversityService, UniversityService>();
builder.Services.AddScoped<IMajorService, MajorService>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddScoped<IEmployerProfileService, EmployerProfileService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<ICompanyRecruiterService, CompanyRecruiterService>();
builder.Services.AddScoped<IJobPostingService, JobPostingService>();
builder.Services.AddScoped<IStudentProfileService, StudentProfileService>();
builder.Services.AddScoped<ICVService, CVService>();
builder.Services.AddScoped<IRecruitmentTagService, RecruitmentTagService>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IInterviewService, InterviewService>();
builder.Services.AddScoped<IEmployerDashboardService, EmployerDashboardService>(); // số liệu trang Tổng quan tuyển dụng
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IMatchingResultService, MatchingResultService>();
builder.Services.AddScoped<IAISuggestionService, AISuggestionService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailOutboxService, EmailOutboxService>();
builder.Services.AddScoped<IUserConsentService, UserConsentService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IExportLogService, ExportLogService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>(); // dky dich vu luu file
builder.Services.AddScoped<ICvTextExtractor, CvTextExtractor>(); // đọc chữ từ CV PDF/DOCX
builder.Services.AddScoped<ICvSkillExtractor, CvSkillExtractor>(); // dò kỹ năng trong CV bằng từ điển Skills
// Phân tích CV bằng Gemini. API key đặt trong User Secrets: dotnet user-secrets set "Gemini:ApiKey" "<key>"
builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
builder.Services.AddHttpClient<GeminiJsonClient>();   // HttpClient do hệ thống quản lý, tránh cạn kết nối khi gọi API nhiều lần
builder.Services.AddScoped<ICvAiAnalyzer, GeminiCvAnalyzer>();
builder.Services.AddScoped<ICvJobMatcher, GeminiCvJobMatcher>();   // AI so sánh CV với tin tuyển dụng
builder.Services.AddScoped<ICvJobMatchService, CvJobMatchService>();
builder.Services.AddScoped<ICvAiAnalysisService, CvAiAnalysisService>();
builder.Services.AddScoped<ICvMatchProfileService, CvMatchProfileService>(); // suy ra tiêu chí lọc việc làm từ CV mặc định
// Nghiệp vụ tài khoản (đăng nhập, đăng ký, Google...). Cần IHttpContextAccessor để đọc cookie / người dùng hiện tại.
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<ILandingPageService, LandingPageService>(); // dữ liệu trang chủ công khai
builder.Services.AddScoped<IAdvertisementService, AdvertisementService>(); // quảng cáo trên các trang công khai
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>(); // số liệu trang Tổng quan hệ thống
builder.Services.AddScoped<AdminUserService>();        // quản lý tài khoản người dùng (Admin)
builder.Services.AddScoped<AdminReferenceService>();   // quản lý dữ liệu tham chiếu (Admin)

// ===== Real-time: SignalR cho thông báo & nhắn tin =====
// Giữ kết nối hai chiều với trình duyệt để máy chủ chủ động đẩy tin nhắn, thông báo mà không cần tải lại trang.
builder.Services.AddSignalR();

var app = builder.Build();   // sau dòng này không được đăng ký thêm service

// ===== Seed dữ liệu xác thực: 3 vai trò + Admin đầu tiên (Data/IdentitySeeder.cs) =====
// Tạo một scope tạm: UserManager/RoleManager/AppDbContext là Scoped,
// không lấy trực tiếp từ app.Services (root) được.
using (var scope = app.Services.CreateScope())
{
    try
    {
        // Chạy seeder một lần lúc khởi động; await để chắc chắn xong trước khi nhận request.
        await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
    }
    catch (Exception ex)
    {
        // Không kết nối được DB (SQL Server chưa bật...) -> ghi log rồi vẫn cho app chạy,
        // để thấy lỗi rõ ràng thay vì app tắt ngay khi khởi động.
        app.Logger.LogError(ex, "Không seed được dữ liệu xác thực (vai trò / Admin đầu tiên)");
    }
}   // hết khối using -> scope (và DbContext bên trong) được giải phóng

// ===== Middleware: mỗi request đi lần lượt qua các bước dưới đây =====
// Development: lỗi chưa bắt hiện trang chi tiết cho lập trình viên.
// Môi trường khác: hiện trang lỗi 500 chung, không lộ chi tiết hệ thống.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/loi/500");
    // HSTS: yêu cầu trình duyệt chỉ dùng HTTPS với trang này (mặc định nhớ 30 ngày).
    app.UseHsts();
}

// Lỗi 4xx / 5xx chưa có nội dung (NotFound(), sai địa chỉ...) -> hiện trang lỗi, giữ nguyên địa chỉ và mã lỗi.
// Phản hồi JSON của các API có sẵn nội dung nên không bị thay.
app.UseStatusCodePagesWithReExecute("/loi/{0}");

app.UseHttpsRedirection();   // chuyển http -> https (cookie đăng nhập chỉ đi qua HTTPS)
app.UseRouting();            // xác định request thuộc controller/action nào

// THỨ TỰ BẮT BUỘC: Authentication (đọc cookie -> biết bạn là ai)
// rồi mới tới Authorization (kiểm tra [Authorize] -> bạn được làm gì).
app.UseAuthentication();
app.UseAuthorization();

// ===== Đường dẫn =====
// Tệp tĩnh trong wwwroot (css, js, ảnh), đã nén và gắn mã phiên bản lúc build.
app.MapStaticAssets();

// Đường dẫn mặc định: /TênController/TênAction/id. Bỏ trống thì mở LandingPage/Index (trang chủ).
// Action có [HttpGet("/...")] hoặc [Route] thì dùng đường dẫn riêng đã khai báo.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=LandingPage}/{action=Index}/{id?}")
    .WithStaticAssets();

// Địa chỉ JavaScript kết nối SignalR để nhận tin nhắn và thông báo tức thời.
app.MapHub<RealtimeHub>("/hubs/realtime");

// Kiểm tra nhanh kết nối DB khi phát triển: mở /dbtest thấy số dòng của ba bảng là kết nối được.
app.MapGet("/dbtest", async (AppDbContext db) => new
{
    users = await db.Users.CountAsync(),
    roles = await db.Roles.CountAsync(),
    industries = await db.Industries.CountAsync()
});

// Bắt đầu nhận request; dòng này chạy tới khi tắt ứng dụng.
app.Run();
