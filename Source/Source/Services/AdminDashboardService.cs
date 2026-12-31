using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IAdminDashboardService. Chỉ đọc dữ liệu.
    /// </summary>
    public class AdminDashboardService(AppDbContext db) : IAdminDashboardService
    {
        // Tính toàn bộ số liệu của Dashboard Admin. Cách chạy:
        // 1. Đổi kỳ đang chọn thành mốc thời gian UTC (kỳ này và kỳ trước).
        // 2. Lấy hàng đợi duyệt, tin đang tuyển, đơn nộp, người dùng mới.
        // 3. Đếm các chỉ số, dựng biểu đồ và gom vào view model.
        public async Task<AdminDashboardViewModel> GetAsync(string? periodKey, int actionsPage)
        {
            DashboardPeriod period = DashboardPeriod.Resolve(periodKey);
            DateTime now = DateTime.UtcNow;
            DateOnly today = LocalDate(now);

            // Kỳ đang xem gồm cả hôm nay; kỳ trước là khoảng dài bằng vậy ngay trước đó.
            DateOnly periodStart = today.AddDays(1 - period.Days);
            DateTime startUtc = VietnamTime.ToUtc(periodStart.ToDateTime(TimeOnly.MinValue));
            DateTime previousUtc = VietnamTime.ToUtc(periodStart.AddDays(-period.Days).ToDateTime(TimeOnly.MinValue));

            List<AdminDashboardQueueItem> queue = await LoadQueueAsync(today);

            // Tin sinh viên đang xem và nộp đơn được: cùng điều kiện với trang tìm việc công khai.
            IQueryable<JobPosting> active = db.JobPostings.AsNoTracking().Where(posting =>
                posting.Status == JobPostingStatuses.Published && posting.DeletedAt == null
                && posting.ApplicationDeadline >= today && posting.Company.DeletedAt == null);

            IQueryable<Company> verified = db.Companies.AsNoTracking().Where(company =>
                company.VerificationStatus == CompanyVerificationStatuses.Approved && company.DeletedAt == null);

            List<DateTime> submitted = await db.Applications.AsNoTracking()
                .Where(application => application.SubmittedAt >= startUtc)
                .Select(application => application.SubmittedAt)
                .ToListAsync();

            IQueryable<User> users = db.Users.AsNoTracking().Where(user => user.DeletedAt == null);
            var newUsers = await users
                .Where(user => user.CreatedAt >= startUtc)
                .Select(user => new NewUser(
                    user.CreatedAt,
                    (from membership in db.UserRoles
                     join role in db.Roles on membership.RoleId equals role.Id
                     where membership.UserId == user.Id
                     select role.Name).FirstOrDefault()))
                .ToListAsync();

            IQueryable<EmailOutbox> failedEmails = db.EmailOutboxes.AsNoTracking().Where(email =>
                email.Status == EmailStatuses.Failed && email.CreatedAt >= now.AddDays(-AdminDashboardRules.EmailErrorDays));

            return new AdminDashboardViewModel
            {
                Period = period,

                Queue = queue.Take(AdminDashboardRules.QueueSize).ToList(),
                PendingCompanies = queue.Count(item => item.IsCompany),
                PendingPostings = queue.Count(item => !item.IsCompany),

                UserCount = await users.CountAsync(),
                NewUserCount = newUsers.Count,
                VerifiedCompanyCount = await verified.CountAsync(),
                NewVerifiedCompanyCount = await verified.CountAsync(company => company.CompanyVerifications.Any(record =>
                    record.Decision == CompanyVerificationDecisions.Approved && record.ReviewedAt >= startUtc)),
                ActivePostingCount = await active.CountAsync(),
                HiringCompanyCount = await active.Select(posting => posting.CompanyId).Distinct().CountAsync(),
                ApplicationCount = submitted.Count,
                PreviousApplicationCount = await db.Applications.CountAsync(application =>
                    application.SubmittedAt >= previousUtc && application.SubmittedAt < startUtc),

                ApplicationTrend = BuildBars(period, periodStart, (from, to) =>
                    new DashboardBar(from, to, submitted.Count(date => IsBetween(date, from, to)))),
                UserTrend = BuildBars(period, periodStart, (from, to) =>
                {
                    List<NewUser> joined = newUsers.Where(user => IsBetween(user.CreatedAt, from, to)).ToList();
                    return new AdminDashboardUserBar(from, to,
                        joined.Count(user => user.Role == AppRoles.Student),
                        joined.Count(user => user.Role == AppRoles.Employer));
                }),

                StudentJourney = await BuildJourneyAsync(),
                Skills = await LoadSkillsAsync(active),

                FailedEmailCount = await failedEmails.CountAsync(),
                LastEmailError = await failedEmails.OrderByDescending(email => email.CreatedAt)
                    .Select(email => email.LastError).FirstOrDefaultAsync(),
                OverduePostingCount = await db.JobPostings.CountAsync(posting =>
                    posting.Status == JobPostingStatuses.Published && posting.DeletedAt == null && posting.ApplicationDeadline < today),
                UnapprovedSkillCount = await db.Skills.CountAsync(skill => !skill.IsApproved && skill.IsActive),   // kỹ năng đã ngừng dùng thì không duyệt được
                SuspendedUserCount = await users.CountAsync(user => user.AccountStatus == AccountStatuses.Suspended),

                RecentActions = await LoadActionsAsync(actionsPage)
            };
        }

        // Công ty và tin chờ duyệt trong cùng một danh sách. Thời gian chờ tính từ lần gửi duyệt gần nhất.
        // Cách chạy: lấy công ty và tin đang chờ -> gộp thành một danh sách -> mục chờ lâu nhất xếp trước.
        private async Task<List<AdminDashboardQueueItem>> LoadQueueAsync(DateOnly today)
        {
            var companies = await db.Companies.AsNoTracking()
                .Where(company => company.VerificationStatus == CompanyVerificationStatuses.Pending && company.DeletedAt == null)
                .Select(company => new
                {
                    company.Id,
                    company.NameVi,
                    company.TaxIdentificationNumber,
                    Industry = company.Industry.NameVi,
                    Sender = company.CreatedByUser.EmployerProfile != null
                        ? company.CreatedByUser.EmployerProfile.FullName
                        : company.CreatedByUser.Email,
                    SubmittedAt = company.CompanyVerifications
                        .Where(record => record.Decision == CompanyVerificationDecisions.Submitted)
                        .Max(record => (DateTime?)record.SubmittedAt) ?? company.CreatedAt
                })
                .ToListAsync();

            var postings = await db.JobPostings.AsNoTracking()
                .Where(posting => posting.Status == JobPostingStatuses.PendingReview && posting.DeletedAt == null)
                .Select(posting => new
                {
                    posting.Id,
                    Title = posting.JobPostingTranslations
                        .Where(content => content.LanguageCode == LanguageCodes.Vietnamese)
                        .Select(content => content.Title).FirstOrDefault(),
                    Company = posting.Company.NameVi,
                    CompanyStatus = posting.Company.VerificationStatus,
                    Sender = posting.CreatedByEmployerProfile.FullName,
                    posting.ApplicationDeadline,
                    SubmittedAt = posting.JobPostingReviews
                        .Where(record => record.Decision == JobPostingReviewDecisions.Submitted)
                        .Max(record => (DateTime?)record.SubmittedAt) ?? posting.CreatedAt
                })
                .ToListAsync();

            return companies
                .Select(company => new AdminDashboardQueueItem(
                    true, company.Id, company.NameVi, $"MST {company.TaxIdentificationNumber} · {company.Industry}",
                    company.Sender, company.SubmittedAt, DaysSince(company.SubmittedAt, today)))
                .Concat(postings.Select(posting => new AdminDashboardQueueItem(
                    false, posting.Id, posting.Title ?? "(Chưa có tiêu đề)",
                    $"{posting.Company} · hạn nộp {posting.ApplicationDeadline:dd/MM/yyyy}",
                    posting.Sender, posting.SubmittedAt, DaysSince(posting.SubmittedAt, today),
                    // Trùng với điều kiện duyệt trong JobPostingService.ApproveAsync.
                    posting.CompanyStatus != CompanyVerificationStatuses.Approved ? "Cần xác minh công ty trước"
                        : posting.ApplicationDeadline < today ? "Đã qua hạn nộp, không duyệt được"
                        : null)))
                .OrderBy(item => item.SubmittedAtUtc)
                .ToList();
        }

        // Mỗi bước là tập con của bước trước. Phỏng vấn và được tuyển tính cả hồ sơ từng đạt rồi dừng (theo lịch sử trạng thái).
        private async Task<List<DashboardStage>> BuildJourneyAsync()
        {
            IQueryable<StudentProfile> students = db.StudentProfiles.AsNoTracking()
                .Where(student => student.DeletedAt == null && student.User.DeletedAt == null);

            int registered = await students.CountAsync();
            (string Label, int Count)[] steps =
            [
                ("Đăng ký", registered),
                ("Đã tải CV", await students.CountAsync(student => student.CVs.Any())),
                ("Đã nộp đơn", await students.CountAsync(student => student.Applications.Any())),
                ("Phỏng vấn", await CountReachedAsync(ApplicationStatusIds.Interviewing)),
                ("Được tuyển", await CountReachedAsync(ApplicationStatusIds.Hired))
            ];
            return steps.Select(step => new DashboardStage(step.Label, step.Count,
                registered == 0 ? 0 : (int)Math.Round(step.Count * 100m / registered, MidpointRounding.AwayFromZero))).ToList();

            Task<int> CountReachedAsync(byte stage) => students.CountAsync(student => student.Applications.Any(application =>
                (application.CurrentStatusId >= stage && application.CurrentStatusId <= ApplicationStatusIds.Hired)
                || application.ApplicationStatusHistories.Any(history =>
                    history.ToStatusId >= stage && history.ToStatusId <= ApplicationStatusIds.Hired)));
        }

        // Kỹ năng được nhiều tin yêu cầu nhất, so với số sinh viên có kỹ năng đó.
        private async Task<List<AdminDashboardSkill>> LoadSkillsAsync(IQueryable<JobPosting> active)
        {
            var needed = await active
                .SelectMany(posting => posting.JobPostingSkills)
                .GroupBy(link => new { link.SkillId, link.Skill.Name })
                .Select(group => new { group.Key.SkillId, group.Key.Name, Count = group.Count() })
                .OrderByDescending(item => item.Count).ThenBy(item => item.Name)
                .Take(AdminDashboardRules.SkillSize)
                .ToListAsync();

            List<Guid> ids = needed.Select(item => item.SkillId).ToList();
            Dictionary<Guid, int> students = await db.StudentSkills.AsNoTracking()
                .Where(link => ids.Contains(link.SkillId)
                    && link.StudentProfile.DeletedAt == null && link.StudentProfile.User.DeletedAt == null)
                .GroupBy(link => link.SkillId)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.Key, item => item.Count);

            return needed
                .Select(item => new AdminDashboardSkill(item.Name, item.Count, students.GetValueOrDefault(item.SkillId)))
                .ToList();
        }

        // ===== Thao tác quản trị gần đây =====

        // Cách chạy: lấy một trang nhật ký của Admin -> đổi mỗi dòng thành câu tiếng Việt kèm tên đối tượng và link (nếu còn).
        private async Task<PagedResult<AdminDashboardAction>> LoadActionsAsync(int page)
        {
            // Đình chỉ một công ty còn ghi thêm một dòng cho mỗi tin bị đóng theo; bỏ các dòng đó để không lấn thao tác khác.
            string closedByAdmin = $"\"Status\":{JobPostingStatuses.Closed}";
            IOrderedQueryable<AuditLog> query = db.AuditLogs.AsNoTracking()
                .Include(log => log.User)
                .Where(log => log.ActorRole == AppRoles.Admin && log.Success
                    && (log.Category == AuditCategories.Data || log.Category == AuditCategories.Security)
                    && !(log.EntityType == "JobPostings" && log.NewValues != null && log.NewValues.Contains(closedByAdmin)))
                .OrderByDescending(log => log.OccurredAt).ThenByDescending(log => log.Id);
            PagedResult<AuditLog> logs = await PagedResult<AuditLog>.LoadAsync(query, page, AdminDashboardRules.ActionPageSize);

            var actions = new List<AdminDashboardAction>();
            foreach (AuditLog log in logs.Items)
            {
                Guid? id = Guid.TryParse(log.EntityId, out Guid parsed) ? parsed : null;
                string? name = id is null ? null : await FindNameAsync(log.EntityType, id.Value);
                string text = Describe(log.Action, log.EntityType, log.OldValues, log.NewValues);
                bool hasPage = id is not null && await HasDetailPageAsync(log.EntityType, id.Value);
                actions.Add(new AdminDashboardAction(
                    name is null ? text : $"{text}: {name}", log.User?.Email, log.OccurredAt,
                    log.EntityType, hasPage ? id : null));
            }

            return new PagedResult<AdminDashboardAction>(actions, logs.Page, logs.TotalPages, logs.TotalCount);
        }

        // Tìm tên hiển thị của đối tượng trong nhật ký theo loại bảng; không biết loại thì trả null.
        private Task<string?> FindNameAsync(string? entityType, Guid id) => entityType switch
        {
            "Companies" => db.Companies.Where(item => item.Id == id).Select(item => item.NameVi).FirstOrDefaultAsync(),
            "JobPostings" => db.JobPostingTranslations
                .Where(item => item.JobPostingId == id && item.LanguageCode == LanguageCodes.Vietnamese)
                .Select(item => item.Title).FirstOrDefaultAsync(),
            "Users" => db.Users.Where(item => item.Id == id).Select(item => item.Email).FirstOrDefaultAsync(),
            "Skills" => db.Skills.Where(item => item.Id == id).Select(item => item.Name).FirstOrDefaultAsync(),
            "Industries" => db.Industries.Where(item => item.Id == id).Select(item => item.NameVi).FirstOrDefaultAsync(),
            "Universities" => db.Universities.Where(item => item.Id == id).Select(item => item.NameVi).FirstOrDefaultAsync(),
            "Majors" => db.Majors.Where(item => item.Id == id).Select(item => item.NameVi).FirstOrDefaultAsync(),
            "RecruitmentTags" => db.RecruitmentTags.Where(item => item.Id == id).Select(item => item.NameVi).FirstOrDefaultAsync(),
            "Advertisements" => db.Advertisements.Where(item => item.Id == id).Select(item => item.Title).FirstOrDefaultAsync(),
            _ => Task.FromResult<string?>(null)
        };

        // Trang chi tiết của Admin không mở được mục đã xóa và tin nháp.
        private async Task<bool> HasDetailPageAsync(string? entityType, Guid id) => entityType switch
        {
            "Companies" => await db.Companies.AnyAsync(item => item.Id == id && item.DeletedAt == null),
            "JobPostings" => await db.JobPostings.AnyAsync(item =>
                item.Id == id && item.DeletedAt == null && item.Status != JobPostingStatuses.Draft),
            _ => false
        };

        // Nhật ký chỉ lưu "Update" kèm giá trị cũ/mới, nên đọc trạng thái mới để biết Admin đã làm gì.
        // Cách chạy: chọn danh từ theo bảng, chọn động từ theo giá trị vừa đổi (vd. trạng thái), không rõ thì dùng loại thao tác.
        private static string Describe(string action, string? entityType, string? oldValues, string? newValues)
        {
            string target = entityType switch
            {
                "Companies" => "công ty",
                "JobPostings" => "tin",
                "Users" => "tài khoản",
                "Skills" => "kỹ năng",
                "Industries" => "ngành nghề",
                "Universities" => "trường",
                "Majors" => "chuyên ngành",
                "RecruitmentTags" => "tag tuyển dụng",
                "Advertisements" => "quảng cáo",
                "AdSlots" => "số lượng ở vị trí quảng cáo",
                _ => entityType ?? "dữ liệu"
            };

            string? verb = entityType switch
            {
                "Companies" => ReadByte(newValues, nameof(Company.VerificationStatus)) switch
                {
                    CompanyVerificationStatuses.Approved =>
                        ReadByte(oldValues, nameof(Company.VerificationStatus)) == CompanyVerificationStatuses.Suspended ? "Khôi phục" : "Duyệt",
                    CompanyVerificationStatuses.Rejected => "Từ chối",
                    CompanyVerificationStatuses.Suspended => "Đình chỉ",
                    _ => null
                },
                "JobPostings" => ReadByte(newValues, nameof(JobPosting.Status)) switch
                {
                    JobPostingStatuses.Published => "Duyệt",
                    JobPostingStatuses.Rejected => "Từ chối",
                    _ => null
                },
                "Users" => ReadByte(newValues, nameof(User.AccountStatus)) switch
                {
                    AccountStatuses.Suspended => "Đình chỉ",
                    AccountStatuses.Active => "Khôi phục",
                    _ => null
                },
                "Advertisements" when action == "Update" && ReadBool(newValues, nameof(Advertisement.IsEnabled)) is bool isEnabled =>
                    isEnabled ? "Chạy lại" : "Tạm dừng",
                _ when action == "Update" && ReadBool(newValues, nameof(Skill.IsApproved)) == true => "Duyệt",
                _ when action == "Update" && ReadBool(newValues, nameof(Skill.IsActive)) is bool isActive => isActive ? "Kích hoạt" : "Ngừng sử dụng",
                _ => null
            };

            verb ??= action switch
            {
                "Create" => "Thêm",
                "Delete" or "SoftDelete" => "Xóa",
                _ => "Cập nhật"
            };
            return $"{verb} {target}";
        }

        // Đọc một trường số từ JSON của nhật ký.
        private static byte? ReadByte(string? json, string field) =>
            Read(json, field) is { ValueKind: JsonValueKind.Number } value && value.TryGetByte(out byte number) ? number : null;

        // Đọc một trường đúng / sai từ JSON của nhật ký.
        private static bool? ReadBool(string? json, string field) =>
            Read(json, field) is { ValueKind: JsonValueKind.True or JsonValueKind.False } value ? value.GetBoolean() : null;

        // Đọc một trường bất kỳ từ JSON; JSON trống, hỏng hoặc thiếu trường thì trả null.
        private static JsonElement? Read(string? json, string field)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                return document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty(field, out JsonElement value) ? value.Clone() : null;
            }
            catch (JsonException)
            {
                return null;   // dòng nhật ký hỏng thì chỉ mất phần diễn giải, không làm hỏng dashboard
            }
        }

        // ===== Hàm phụ =====

        private static List<T> BuildBars<T>(DashboardPeriod period, DateOnly periodStart, Func<DateOnly, DateOnly, T> create)
        {
            var bars = new List<T>();
            for (int offset = 0; offset < period.Days; offset += period.BarDays)
            {
                DateOnly from = periodStart.AddDays(offset);
                bars.Add(create(from, from.AddDays(period.BarDays - 1)));
            }

            return bars;
        }

        // Thời điểm UTC có rơi vào khoảng ngày (giờ Việt Nam) hay không.
        private static bool IsBetween(DateTime utc, DateOnly from, DateOnly to) =>
            LocalDate(utc) is DateOnly date && date >= from && date <= to;

        // Số ngày đã trôi qua tính tới hôm nay, không âm.
        private static int DaysSince(DateTime utc, DateOnly today) => Math.Max(0, today.DayNumber - LocalDate(utc).DayNumber);

        // Đổi thời điểm UTC sang ngày Việt Nam.
        private static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(VietnamTime.FromUtc(utc));

        private sealed record NewUser(DateTime CreatedAt, string? Role);
    }
}
