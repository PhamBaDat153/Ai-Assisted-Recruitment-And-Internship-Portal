using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories;
using Source.Repositories.Interfaces;
using Source.Services;
using Source.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// ===== MVC: Controller + View =====
// Đăng ký MVC (controller có view Razor) cho toàn bộ ứng dụng.
builder.Services.AddControllersWithViews(options =>
{
    // Tự kiểm tra antiforgery token cho MỌI request POST/PUT/PATCH/DELETE (GET thì bỏ qua).
    // Chặn tấn công CSRF: trang web lạ không thể gửi form thay người dùng đang đăng nhập.
    // Form viết bằng tag helper <form asp-controller=...> tự chèn token nên không cần làm thêm gì.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// EF Core + SQL Server (connection string lưu trong User Secrets)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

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
        // Tối thiểu 8 ký tự.
        options.Password.RequiredLength = 8;
    })
    // Lưu user/role bằng EF Core qua AppDbContext (bảng Users, Roles, UserRoles, ...).
    .AddEntityFrameworkStores<AppDbContext>()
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

// ===== Dependency Injection: Repository & Service (phải đăng ký TRƯỚC builder.Build()) =====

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
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IInterviewService, InterviewService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IMatchingResultService, MatchingResultService>();
builder.Services.AddScoped<IAISuggestionService, AISuggestionService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailOutboxService, EmailOutboxService>();
builder.Services.AddScoped<IUserConsentService, UserConsentService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IExportLogService, ExportLogService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>(); // dky dich vu luu file

var app = builder.Build();   // sau dòng này không được đăng ký thêm service

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/LandingPage/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();   // chuyển http -> https (cookie đăng nhập chỉ đi qua HTTPS)
app.UseRouting();            // xác định request thuộc controller/action nào

// THỨ TỰ BẮT BUỘC: Authentication (đọc cookie -> biết bạn là ai)
// rồi mới tới Authorization (kiểm tra [Authorize] -> bạn được làm gì).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=LandingPage}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapGet("/dbtest", async (AppDbContext db) => new
{
    users = await db.Users.CountAsync(),
    roles = await db.Roles.CountAsync(),
    industries = await db.Industries.CountAsync()
});

app.Run();
