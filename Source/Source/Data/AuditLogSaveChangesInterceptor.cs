using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Source.Constants;
using Source.Models.Entities;

namespace Source.Data;

/// <summary>
/// Ghi các thay đổi dữ liệu nghiệp vụ thuộc danh sách cho phép vào AuditLogs cùng lần SaveChanges.
/// Trường nhạy cảm hoặc nội dung tự do chỉ ghi tên trường, tuyệt đối không ghi giá trị.
/// </summary>
public sealed class AuditLogSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
    : SaveChangesInterceptor
{
    private static readonly IReadOnlyDictionary<Type, EntityAuditPolicy> Policies =
        new Dictionary<Type, EntityAuditPolicy>
        {
            [typeof(User)] = Policy([nameof(User.AccountStatus), nameof(User.DeletedAt)]),
            [typeof(Industry)] = Policy([nameof(Industry.Code), nameof(Industry.NameVi), nameof(Industry.NameEn), nameof(Industry.IsActive)]),
            [typeof(University)] = Policy([nameof(University.Code), nameof(University.NameVi), nameof(University.NameEn),
                nameof(University.ProvinceCode), nameof(University.IsActive)]),
            [typeof(Major)] = Policy([nameof(Major.Code), nameof(Major.NameVi), nameof(Major.NameEn), nameof(Major.IsActive)]),
            [typeof(Skill)] = Policy([nameof(Skill.Name), nameof(Skill.Category), nameof(Skill.IsApproved), nameof(Skill.IsActive)]),
            [typeof(RecruitmentTag)] = Policy([nameof(RecruitmentTag.Code), nameof(RecruitmentTag.NameVi), nameof(RecruitmentTag.NameEn),
                nameof(RecruitmentTag.SortOrder), nameof(RecruitmentTag.IsActive)]),
            [typeof(Advertisement)] = Policy([nameof(Advertisement.Format), nameof(Advertisement.Title), nameof(Advertisement.SponsorName),
                nameof(Advertisement.TargetUrl), nameof(Advertisement.StartDate), nameof(Advertisement.EndDate), nameof(Advertisement.IsEnabled)],
                [nameof(Advertisement.Description), nameof(Advertisement.ButtonText), nameof(Advertisement.ImageUrl),
                    nameof(Advertisement.WideImageUrl), nameof(Advertisement.SquareImageUrl), nameof(Advertisement.ImageAlt)]),
            [typeof(AdSlot)] = Policy([nameof(AdSlot.MaxVisible)]),
            [typeof(Company)] = Policy(
                [nameof(Company.NameVi), nameof(Company.NameEn), nameof(Company.ShortName), nameof(Company.IndustryId),
                    nameof(Company.CompanySize), nameof(Company.Website), nameof(Company.LogoUrl), nameof(Company.VerificationStatus),
                    nameof(Company.DeletedAt)],
                [nameof(Company.TaxIdentificationNumber), nameof(Company.Email), nameof(Company.PhoneNumber),
                    nameof(Company.StreetAddress), nameof(Company.Description)]),
            [typeof(CompanyRecruiter)] = Policy(
                [nameof(CompanyRecruiter.CompanyId), nameof(CompanyRecruiter.IsOwner), nameof(CompanyRecruiter.JoinStatus),
                    nameof(CompanyRecruiter.ApprovedByEmployerProfileId), nameof(CompanyRecruiter.StartedAt), nameof(CompanyRecruiter.EndedAt)]),
            [typeof(EmployerProfile)] = Policy(
                [nameof(EmployerProfile.DeletedAt)],
                [nameof(EmployerProfile.FullName), nameof(EmployerProfile.JobTitle), nameof(EmployerProfile.PhoneNumber), nameof(EmployerProfile.AvatarUrl)]),
            [typeof(JobPosting)] = Policy(
                [nameof(JobPosting.CompanyId), nameof(JobPosting.IndustryId), nameof(JobPosting.JobType), nameof(JobPosting.WorkMode),
                    nameof(JobPosting.ExperienceLevel), nameof(JobPosting.SalaryMin), nameof(JobPosting.SalaryMax), nameof(JobPosting.SalaryPeriod),
                    nameof(JobPosting.IsSalaryNegotiable), nameof(JobPosting.Headcount), nameof(JobPosting.DurationMonths),
                    nameof(JobPosting.MinAiMatchScore),
                    nameof(JobPosting.ProvinceCode), nameof(JobPosting.WardCode), nameof(JobPosting.ApplicationDeadline),
                    nameof(JobPosting.Status), nameof(JobPosting.PublishedAt), nameof(JobPosting.ClosedAt), nameof(JobPosting.ClosedReason),
                    nameof(JobPosting.DeletedAt)],
                [nameof(JobPosting.StreetAddress)]),
            [typeof(JobPostingTranslation)] = Policy(
                [nameof(JobPostingTranslation.Title)],
                [nameof(JobPostingTranslation.Description), nameof(JobPostingTranslation.Requirements), nameof(JobPostingTranslation.Benefits)]),
            [typeof(JobPostingSkill)] = Policy(
                [nameof(JobPostingSkill.SkillId), nameof(JobPostingSkill.IsRequired), nameof(JobPostingSkill.MinProficiencyLevel)]),
            [typeof(StudentProfile)] = Policy(
                [nameof(StudentProfile.IsOpenToWork), nameof(StudentProfile.ShowPhoneToEmployers),
                    nameof(StudentProfile.ShowEmailToEmployers), nameof(StudentProfile.AllowAIProcessing), nameof(StudentProfile.DeletedAt)],
                [nameof(StudentProfile.FullName), nameof(StudentProfile.FamilyName), nameof(StudentProfile.GivenName),
                    nameof(StudentProfile.DateOfBirth), nameof(StudentProfile.Gender), nameof(StudentProfile.PhoneNumber),
                    nameof(StudentProfile.ProvinceCode), nameof(StudentProfile.WardCode), nameof(StudentProfile.StreetAddress),
                    nameof(StudentProfile.Headline), nameof(StudentProfile.Summary), nameof(StudentProfile.AvatarUrl),
                    nameof(StudentProfile.CoverUrl)]),
            [typeof(StudentEducation)] = Policy(
                [nameof(StudentEducation.UniversityId), nameof(StudentEducation.MajorId), nameof(StudentEducation.Degree),
                    nameof(StudentEducation.StartYear), nameof(StudentEducation.ExpectedGraduationYear)],
                [nameof(StudentEducation.GPA), nameof(StudentEducation.GPAScale), nameof(StudentEducation.Description)]),
            [typeof(StudentExperience)] = Policy(
                [nameof(StudentExperience.ExperienceType), nameof(StudentExperience.StartDate), nameof(StudentExperience.EndDate)],
                [nameof(StudentExperience.Title), nameof(StudentExperience.Organization), nameof(StudentExperience.Description)]),
            [typeof(StudentSkill)] = Policy(
                [nameof(StudentSkill.SkillId), nameof(StudentSkill.ProficiencyLevel), nameof(StudentSkill.YearsOfExperience)]),
            [typeof(CV)] = Policy(
                [nameof(CV.Title), nameof(CV.LanguageCode), nameof(CV.FileSizeBytes), nameof(CV.IsDefault),
                    nameof(CV.ParseStatus), nameof(CV.ParserModelVersion), nameof(CV.DeletedAt)],
                [nameof(CV.FileName), nameof(CV.StoragePath), nameof(CV.ContentType), nameof(CV.FileHashSha256), nameof(CV.ParsedText)]),
            [typeof(Application)] = Policy(
                [nameof(Application.JobPostingId), nameof(Application.CVId), nameof(Application.CurrentStatusId),
                    nameof(Application.SubmittedAt), nameof(Application.LastStatusChangedAt)],
                [nameof(Application.CoverLetter)]),
            [typeof(Interview)] = Policy(
                [nameof(Interview.RoundNumber), nameof(Interview.Mode), nameof(Interview.DurationMinutes),
                    nameof(Interview.SelectedSlotId), nameof(Interview.Status), nameof(Interview.Outcome)],
                [nameof(Interview.MeetingUrl), nameof(Interview.Location), nameof(Interview.Feedback)]),
            [typeof(InterviewSlot)] = Policy(
                [nameof(InterviewSlot.StartAt), nameof(InterviewSlot.EndAt), nameof(InterviewSlot.IsBooked)])
        };

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void AddAuditEntries(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        // Đồng bộ trạng thái entity trước khi so sánh để không bỏ sót thay đổi.
        context.ChangeTracker.DetectChanges();
        List<AuditLog> auditEntries = context.ChangeTracker.Entries()
            .Where(entry => Policies.ContainsKey(entry.Metadata.ClrType)
                && entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(CreateAuditEntry)
            .Where(entry => entry is not null)
            .Cast<AuditLog>()
            .ToList();

        if (auditEntries.Count > 0)
        {
            context.Set<AuditLog>().AddRange(auditEntries);
        }
    }

    private AuditLog? CreateAuditEntry(EntityEntry entry)
    {
        EntityAuditPolicy policy = Policies[entry.Metadata.ClrType];
        string[] allowedFields = policy.ValueFields.Concat(policy.NameOnlyFields).ToArray();
        var changedFields = new List<string>();
        var oldValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();

        foreach (string fieldName in allowedFields)
        {
            PropertyEntry property = entry.Property(fieldName);
            bool isChanged = entry.State switch
            {
                EntityState.Added or EntityState.Deleted => true,
                EntityState.Modified => property.IsModified && !Equals(property.OriginalValue, property.CurrentValue),
                _ => false
            };

            if (!isChanged)
            {
                continue;
            }

            changedFields.Add(fieldName);
            if (policy.ValueFields.Contains(fieldName, StringComparer.Ordinal))
            {
                if (entry.State != EntityState.Added)
                {
                    oldValues[fieldName] = property.OriginalValue;
                }

                if (entry.State != EntityState.Deleted)
                {
                    newValues[fieldName] = property.CurrentValue;
                }
            }
        }

        // Không tạo bản ghi rỗng nếu EF chỉ đánh dấu thay đổi ở trường ngoài danh sách theo dõi.
        if (changedFields.Count == 0)
        {
            return null;
        }

        HttpContext? httpContext = httpContextAccessor.HttpContext;
        ClaimsPrincipal? principal = httpContext?.User;
        Guid? userId = TryGetUserId(principal);
        // Phân biệt người dùng, tác vụ nền và yêu cầu chưa xác thực.
        byte actorType = userId.HasValue
            ? AuditActorTypes.User
            : httpContext is null ? AuditActorTypes.BackgroundJob : AuditActorTypes.Anonymous;

        string action = entry.State switch
        {
            EntityState.Added => "Create",
            EntityState.Deleted => "Delete",
            EntityState.Modified when changedFields.Contains(nameof(CV.DeletedAt), StringComparer.Ordinal)
                => entry.Property(nameof(CV.DeletedAt)).CurrentValue is null ? "Restore" : "SoftDelete",
            _ => "Update"
        };

        return new AuditLog
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            ActorRole = Truncate(principal?.FindFirst(ClaimTypes.Role)?.Value, 20),
            ActorType = actorType,
            Category = entry.Entity is User ? AuditCategories.Security : AuditCategories.Data,
            Action = action,
            EntityType = entry.Metadata.GetTableName() ?? entry.Metadata.ClrType.Name,
            EntityId = GetEntityId(entry),
            OldValues = oldValues.Count == 0 ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues.Count == 0 ? null : JsonSerializer.Serialize(newValues),
            ChangedColumns = Truncate(string.Join(',', changedFields.OrderBy(name => name, StringComparer.Ordinal)), 1000),
            IpAddress = Truncate(httpContext?.Connection.RemoteIpAddress?.ToString(), 45),
            UserAgent = Truncate(httpContext?.Request.Headers["User-Agent"].ToString(), 512),
            RequestPath = Truncate(httpContext?.Request.Path.Value, 400),
            HttpMethod = Truncate(httpContext?.Request.Method, 10),
            CorrelationId = Truncate(Activity.Current?.TraceId.ToString() ?? httpContext?.TraceIdentifier, 64),
            Success = true
        };
    }

    private static string? GetEntityId(EntityEntry entry)
    {
        IReadOnlyList<IProperty> keyProperties = entry.Metadata.FindPrimaryKey()?.Properties ?? [];
        if (keyProperties.Count == 0)
        {
            return null;
        }

        string value = string.Join(',', keyProperties.Select(property =>
        {
            PropertyEntry propertyEntry = entry.Property(property.Name);
            object? keyValue = entry.State == EntityState.Deleted
                ? propertyEntry.OriginalValue
                : propertyEntry.CurrentValue;
            return Convert.ToString(keyValue, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        }));

        return Truncate(value, 128);
    }

    private static Guid? TryGetUserId(ClaimsPrincipal? principal)
    {
        string? value = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out Guid userId) ? userId : null;
    }

    private static string? Truncate(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) || value.Length <= maxLength ? value : value[..maxLength];

    private static EntityAuditPolicy Policy(string[] valueFields, string[]? nameOnlyFields = null) =>
        new(valueFields, nameOnlyFields ?? []);

    private sealed record EntityAuditPolicy(string[] ValueFields, string[] NameOnlyFields);
}
