using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories;
using Source.Repositories.Interfaces;
using Source.Services;
using Source.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// EF Core + SQL Server (connection string lưu trong User Secrets)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity dùng bảng Users / Roles trong database
builder.Services.AddIdentity<User, Role>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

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
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapGet("/dbtest", async (AppDbContext db) => new
{
    users = await db.Users.CountAsync(),
    roles = await db.Roles.CountAsync(),
    industries = await db.Industries.CountAsync()
});

app.Run();
