using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Source.Models.Entities;

namespace Source.Data;

public partial class AppDbContext : IdentityDbContext<User, Role, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AISuggestion> AISuggestions { get; set; }

    public virtual DbSet<Application> Applications { get; set; }

    public virtual DbSet<ApplicationStatus> ApplicationStatuses { get; set; }

    public virtual DbSet<ApplicationStatusHistory> ApplicationStatusHistories { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<CV> CVs { get; set; }

    public virtual DbSet<CVParsedSkill> CVParsedSkills { get; set; }

    public virtual DbSet<CVTag> CVTags { get; set; }

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<CompanyRecruiter> CompanyRecruiters { get; set; }

    public virtual DbSet<CompanyVerification> CompanyVerifications { get; set; }

    public virtual DbSet<EmailOutbox> EmailOutboxes { get; set; }

    public virtual DbSet<EmployerProfile> EmployerProfiles { get; set; }

    public virtual DbSet<ExportLog> ExportLogs { get; set; }

    public virtual DbSet<Industry> Industries { get; set; }

    public virtual DbSet<Interview> Interviews { get; set; }

    public virtual DbSet<InterviewSlot> InterviewSlots { get; set; }

    public virtual DbSet<JobPosting> JobPostings { get; set; }

    public virtual DbSet<JobPostingReview> JobPostingReviews { get; set; }

    public virtual DbSet<JobPostingSkill> JobPostingSkills { get; set; }

    public virtual DbSet<JobPostingTag> JobPostingTags { get; set; }

    public virtual DbSet<JobPostingTranslation> JobPostingTranslations { get; set; }

    public virtual DbSet<Major> Majors { get; set; }

    public virtual DbSet<MatchingResult> MatchingResults { get; set; }

    public virtual DbSet<MatchingResultSkill> MatchingResultSkills { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Province> Provinces { get; set; }

    public virtual DbSet<RecruitmentTag> RecruitmentTags { get; set; }

    public virtual DbSet<Advertisement> Advertisements { get; set; }

    public virtual DbSet<AdvertisementPlacement> AdvertisementPlacements { get; set; }

    public virtual DbSet<AdSlot> AdSlots { get; set; }

    public virtual DbSet<Skill> Skills { get; set; }

    public virtual DbSet<StudentEducation> StudentEducations { get; set; }

    public virtual DbSet<StudentExperience> StudentExperiences { get; set; }

    public virtual DbSet<StudentProfile> StudentProfiles { get; set; }

    public virtual DbSet<StudentSkill> StudentSkills { get; set; }

    public virtual DbSet<University> Universities { get; set; }

    public virtual DbSet<UserConsent> UserConsents { get; set; }

    public virtual DbSet<Ward> Wards { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Bắt buộc gọi trước: cấu hình các bảng của ASP.NET Core Identity
        base.OnModelCreating(modelBuilder);

        modelBuilder.UseCollation("Vietnamese_CI_AI");

        modelBuilder.Entity<AISuggestion>(entity =>
        {
            entity.HasIndex(e => e.CVId, "IX_AISuggestions_CVId");

            entity.HasIndex(e => e.JobPostingId, "IX_AISuggestions_JobPostingId");

            entity.HasIndex(e => new { e.StudentProfileId, e.CreatedAt }, "IX_AISuggestions_StudentProfileId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AISuggestions_CreatedAt");
            entity.Property(e => e.ModelVersion)
                .HasMaxLength(50)
                .IsUnicode(false);

            entity.HasOne(d => d.CV).WithMany(p => p.AISuggestions)
                .HasForeignKey(d => d.CVId)
                .HasConstraintName("FK_AISuggestions_CVs");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.AISuggestions)
                .HasForeignKey(d => d.JobPostingId)
                .HasConstraintName("FK_AISuggestions_JobPostings");

            entity.HasOne(d => d.StudentProfile).WithMany(p => p.AISuggestions)
                .HasForeignKey(d => d.StudentProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AISuggestions_StudentProfiles");
        });

        modelBuilder.Entity<Application>(entity =>
        {
            entity.HasIndex(e => e.CVId, "IX_Applications_CVId");

            entity.HasIndex(e => new { e.JobPostingId, e.CurrentStatusId }, "IX_Applications_Posting_Status");

            entity.HasIndex(e => new { e.StudentProfileId, e.SubmittedAt }, "IX_Applications_Student_SubmittedAt").IsDescending(false, true);

            entity.HasIndex(e => new { e.StudentProfileId, e.JobPostingId }, "UQ_Applications_Student_Posting").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CoverLetter).HasMaxLength(4000);
            entity.Property(e => e.CurrentStatusId).HasDefaultValue((byte)1, "DF_Applications_CurrentStatusId");
            entity.Property(e => e.LastStatusChangedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Applications_LastStatusChangedAt");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Applications_SubmittedAt");

            entity.HasOne(d => d.CV).WithMany(p => p.Applications)
                .HasForeignKey(d => d.CVId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Applications_CVs");

            entity.HasOne(d => d.CurrentStatus).WithMany(p => p.Applications)
                .HasForeignKey(d => d.CurrentStatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Applications_ApplicationStatuses");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.Applications)
                .HasForeignKey(d => d.JobPostingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Applications_JobPostings");

            entity.HasOne(d => d.StudentProfile).WithMany(p => p.Applications)
                .HasForeignKey(d => d.StudentProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Applications_StudentProfiles");
        });

        modelBuilder.Entity<ApplicationStatus>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_ApplicationStatuses_Code").IsUnique();

            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.NameEn).HasMaxLength(50);
            entity.Property(e => e.NameVi).HasMaxLength(50);
        });

        modelBuilder.Entity<ApplicationStatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.ToTable("ApplicationStatusHistory");

            entity.HasIndex(e => new { e.ApplicationId, e.ChangedAt }, "CX_ApplicationStatusHistory_App_ChangedAt").IsClustered();

            entity.HasIndex(e => e.ChangedByUserId, "IX_ApplicationStatusHistory_ChangedBy");

            entity.HasIndex(e => new { e.ToStatusId, e.ChangedAt }, "IX_ApplicationStatusHistory_ToStatus");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ChangedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ApplicationStatusHistory_ChangedAt");
            entity.Property(e => e.Note).HasMaxLength(1000);

            entity.HasOne(d => d.Application).WithMany(p => p.ApplicationStatusHistories)
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ApplicationStatusHistory_Applications");

            entity.HasOne(d => d.ChangedByUser).WithMany(p => p.ApplicationStatusHistories)
                .HasForeignKey(d => d.ChangedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ApplicationStatusHistory_ChangedByUser");

            entity.HasOne(d => d.FromStatus).WithMany(p => p.ApplicationStatusHistoryFromStatuses)
                .HasForeignKey(d => d.FromStatusId)
                .HasConstraintName("FK_ApplicationStatusHistory_FromStatus");

            entity.HasOne(d => d.ToStatus).WithMany(p => p.ApplicationStatusHistoryToStatuses)
                .HasForeignKey(d => d.ToStatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ApplicationStatusHistory_ToStatus");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.HasIndex(e => e.OccurredAt, "CX_AuditLogs_OccurredAt").IsClustered();

            entity.HasIndex(e => new { e.Category, e.Action, e.OccurredAt }, "IX_AuditLogs_Category_Action").IsDescending(false, false, true);

            entity.HasIndex(e => e.CorrelationId, "IX_AuditLogs_Correlation").HasFilter("([CorrelationId] IS NOT NULL)");

            entity.HasIndex(e => new { e.EntityType, e.EntityId, e.OccurredAt }, "IX_AuditLogs_Entity").IsDescending(false, false, true);

            entity.HasIndex(e => new { e.IpAddress, e.OccurredAt }, "IX_AuditLogs_Ip")
                .IsDescending(false, true)
                .HasFilter("([IpAddress] IS NOT NULL)");

            entity.HasIndex(e => new { e.UserId, e.OccurredAt }, "IX_AuditLogs_User").IsDescending(false, true);

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Action)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.ActorRole)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.ChangedColumns).HasMaxLength(1000);
            entity.Property(e => e.CorrelationId)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.EntityId).HasMaxLength(128);
            entity.Property(e => e.EntityType)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.ErrorMessage).HasMaxLength(1000);
            entity.Property(e => e.HttpMethod)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.IpAddress)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.OccurredAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AuditLogs_OccurredAt");
            entity.Property(e => e.RequestPath).HasMaxLength(400);
            entity.Property(e => e.Success).HasDefaultValue(true, "DF_AuditLogs_Success");
            entity.Property(e => e.UserAgent).HasMaxLength(512);

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_AuditLogs_Users");
        });

        modelBuilder.Entity<CV>(entity =>
        {
            entity.HasIndex(e => e.StudentProfileId, "IX_CVs_StudentProfileId");

            entity.HasIndex(e => e.StudentProfileId, "UQ_CVs_OneDefault")
                .IsUnique()
                .HasFilter("([IsDefault]=(1) AND [DeletedAt] IS NULL)");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ContentType)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CVs_CreatedAt");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.FileHashSha256)
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.LanguageCode)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.ParsedAt).HasPrecision(0);
            entity.Property(e => e.ParserModelVersion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.StoragePath)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Title).HasMaxLength(150);

            entity.HasOne(d => d.StudentProfile).WithMany(p => p.CVs)
                .HasForeignKey(d => d.StudentProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CVs_StudentProfiles");
        });

        modelBuilder.Entity<CVParsedSkill>(entity =>
        {
            entity.HasKey(e => new { e.CVId, e.SkillId });

            entity.HasIndex(e => e.SkillId, "IX_CVParsedSkills_SkillId");

            entity.Property(e => e.Confidence).HasColumnType("decimal(5, 4)");
            entity.Property(e => e.EvidenceText).HasMaxLength(500);

            entity.HasOne(d => d.CV).WithMany(p => p.CVParsedSkills)
                .HasForeignKey(d => d.CVId)
                .HasConstraintName("FK_CVParsedSkills_CVs");

            entity.HasOne(d => d.Skill).WithMany(p => p.CVParsedSkills)
                .HasForeignKey(d => d.SkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CVParsedSkills_Skills");
        });

        modelBuilder.Entity<CVTag>(entity =>
        {
            entity.HasKey(e => new { e.CVId, e.TagId });

            entity.HasIndex(e => e.TagId, "IX_CVTags_TagId");

            entity.HasOne(d => d.CV).WithMany(p => p.CVTags)
                .HasForeignKey(d => d.CVId)
                .HasConstraintName("FK_CVTags_CVs");

            entity.HasOne(d => d.Tag).WithMany(p => p.CVTags)
                .HasForeignKey(d => d.TagId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CVTags_RecruitmentTags");
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasIndex(e => e.CreatedByUserId, "IX_Companies_CreatedByUserId");

            entity.HasIndex(e => e.IndustryId, "IX_Companies_IndustryId");

            entity.HasIndex(e => e.ProvinceCode, "IX_Companies_ProvinceCode");

            entity.HasIndex(e => e.WardCode, "IX_Companies_WardCode");

            entity.HasIndex(e => e.TaxIdentificationNumber, "UQ_Companies_TaxIdentificationNumber").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Companies_CreatedAt");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.Description).HasMaxLength(4000);
            entity.Property(e => e.Email)
                .HasMaxLength(256)
                .IsUnicode(false);
            entity.Property(e => e.LogoUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.NameEn).HasMaxLength(255);
            entity.Property(e => e.NameVi).HasMaxLength(255);
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.ShortName).HasMaxLength(100);
            entity.Property(e => e.StreetAddress).HasMaxLength(255);
            entity.Property(e => e.TaxIdentificationNumber)
                .HasMaxLength(14)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
            entity.Property(e => e.Website)
                .HasMaxLength(255)
                .IsUnicode(false);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Companies)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Companies_CreatedByUser");

            entity.HasOne(d => d.Industry).WithMany(p => p.Companies)
                .HasForeignKey(d => d.IndustryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Companies_Industries");

            entity.HasOne(d => d.ProvinceCodeNavigation).WithMany(p => p.Companies)
                .HasForeignKey(d => d.ProvinceCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Companies_Provinces");

            entity.HasOne(d => d.WardCodeNavigation).WithMany(p => p.Companies)
                .HasForeignKey(d => d.WardCode)
                .HasConstraintName("FK_Companies_Wards");
        });

        modelBuilder.Entity<CompanyRecruiter>(entity =>
        {
            entity.HasIndex(e => e.ApprovedByEmployerProfileId, "IX_CompanyRecruiters_ApprovedBy");

            entity.HasIndex(e => new { e.CompanyId, e.JoinStatus }, "IX_CompanyRecruiters_CompanyId");

            entity.HasIndex(e => e.EmployerProfileId, "UQ_CompanyRecruiters_OneCurrentCompany")
                .IsUnique()
                .HasFilter("([JoinStatus] IN ((0), (1)))");

            entity.HasIndex(e => e.CompanyId, "UQ_CompanyRecruiters_OneOwner")
                .IsUnique()
                .HasFilter("([IsOwner]=(1) AND [JoinStatus]=(1))");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.EndedAt).HasPrecision(0);
            entity.Property(e => e.RequestedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CompanyRecruiters_RequestedAt");
            entity.Property(e => e.StartedAt).HasPrecision(0);

            entity.HasOne(d => d.ApprovedByEmployerProfile).WithMany(p => p.CompanyRecruiterApprovedByEmployerProfiles)
                .HasForeignKey(d => d.ApprovedByEmployerProfileId)
                .HasConstraintName("FK_CompanyRecruiters_ApprovedBy");

            entity.HasOne(d => d.Company).WithMany(p => p.CompanyRecruiters)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompanyRecruiters_Companies");

            entity.HasOne(d => d.EmployerProfile).WithMany(p => p.CompanyRecruiterEmployerProfiles)
                .HasForeignKey(d => d.EmployerProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompanyRecruiters_EmployerProfiles");
        });

        modelBuilder.Entity<CompanyVerification>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.SubmittedAt }, "IX_CompanyVerifications_CompanyId");

            entity.HasIndex(e => new { e.Decision, e.SubmittedAt }, "IX_CompanyVerifications_Queue").HasFilter("([ReviewedAt] IS NULL)");

            entity.HasIndex(e => e.ReviewedByUserId, "IX_CompanyVerifications_ReviewedByUserId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Reason).HasMaxLength(1000);
            entity.Property(e => e.ReviewedAt).HasPrecision(0);
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CompanyVerifications_SubmittedAt");

            entity.HasOne(d => d.Company).WithMany(p => p.CompanyVerifications)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompanyVerifications_Companies");

            entity.HasOne(d => d.ReviewedByUser).WithMany(p => p.CompanyVerifications)
                .HasForeignKey(d => d.ReviewedByUserId)
                .HasConstraintName("FK_CompanyVerifications_ReviewedByUser");
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.ToTable("EmailOutbox");

            entity.HasIndex(e => new { e.Status, e.CreatedAt }, "CX_EmailOutbox_Status_CreatedAt").IsClustered();

            entity.HasIndex(e => e.UserId, "IX_EmailOutbox_UserId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EmailOutbox_CreatedAt");
            entity.Property(e => e.LastError).HasMaxLength(1000);
            entity.Property(e => e.SentAt).HasPrecision(0);
            entity.Property(e => e.Subject).HasMaxLength(255);
            entity.Property(e => e.TemplateCode)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.ToEmail)
                .HasMaxLength(256)
                .IsUnicode(false);

            entity.HasOne(d => d.User).WithMany(p => p.EmailOutboxes)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_EmailOutbox_Users");
        });

        modelBuilder.Entity<EmployerProfile>(entity =>
        {
            entity.HasIndex(e => e.UserId, "UQ_EmployerProfiles_UserId").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EmployerProfiles_CreatedAt");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.JobTitle).HasMaxLength(100);
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.User).WithOne(p => p.EmployerProfile)
                .HasForeignKey<EmployerProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EmployerProfiles_Users");
        });

        modelBuilder.Entity<ExportLog>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.HasIndex(e => new { e.UserId, e.ExportedAt }, "CX_ExportLogs_User_ExportedAt").IsClustered();

            entity.HasIndex(e => e.CompanyId, "IX_ExportLogs_CompanyId");

            entity.HasIndex(e => e.JobPostingId, "IX_ExportLogs_JobPostingId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ExportedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ExportLogs_ExportedAt");
            entity.Property(e => e.FilterJson).HasMaxLength(1000);

            entity.HasOne(d => d.Company).WithMany(p => p.ExportLogs)
                .HasForeignKey(d => d.CompanyId)
                .HasConstraintName("FK_ExportLogs_Companies");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.ExportLogs)
                .HasForeignKey(d => d.JobPostingId)
                .HasConstraintName("FK_ExportLogs_JobPostings");

            entity.HasOne(d => d.User).WithMany(p => p.ExportLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExportLogs_Users");
        });

        modelBuilder.Entity<Industry>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_Industries_Code").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Industries_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Industries_IsActive");
            entity.Property(e => e.NameEn).HasMaxLength(150);
            entity.Property(e => e.NameVi).HasMaxLength(150);
        });

        modelBuilder.Entity<Interview>(entity =>
        {
            entity.HasIndex(e => e.CreatedByEmployerProfileId, "IX_Interviews_CreatedBy");

            entity.HasIndex(e => new { e.ApplicationId, e.RoundNumber }, "UQ_Interviews_Application_Round").IsUnique();

            entity.HasIndex(e => e.SelectedSlotId, "UQ_Interviews_SelectedSlotId")
                .IsUnique()
                .HasFilter("([SelectedSlotId] IS NOT NULL)");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Interviews_CreatedAt");
            entity.Property(e => e.Feedback).HasMaxLength(2000);
            entity.Property(e => e.Location).HasMaxLength(255);
            entity.Property(e => e.MeetingUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Title).HasMaxLength(150);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion).IsRowVersion();

            entity.HasOne(d => d.Application).WithMany(p => p.Interviews)
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Interviews_Applications");

            entity.HasOne(d => d.CreatedByEmployerProfile).WithMany(p => p.Interviews)
                .HasForeignKey(d => d.CreatedByEmployerProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Interviews_EmployerProfiles");

            entity.HasOne(d => d.SelectedSlot).WithOne(p => p.Interview)
                .HasForeignKey<Interview>(d => d.SelectedSlotId)
                .HasConstraintName("FK_Interviews_SelectedSlot");
        });

        modelBuilder.Entity<InterviewSlot>(entity =>
        {
            entity.HasIndex(e => new { e.InterviewId, e.StartAt }, "UQ_InterviewSlots_Interview_Start").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.EndAt).HasPrecision(0);
            entity.Property(e => e.StartAt).HasPrecision(0);

            entity.HasOne(d => d.InterviewNavigation).WithMany(p => p.InterviewSlots)
                .HasForeignKey(d => d.InterviewId)
                .HasConstraintName("FK_InterviewSlots_Interviews");
        });

        modelBuilder.Entity<JobPosting>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.Status }, "IX_JobPostings_Company_Status");

            entity.HasIndex(e => e.CreatedByEmployerProfileId, "IX_JobPostings_CreatedBy");

            entity.HasIndex(e => e.IndustryId, "IX_JobPostings_IndustryId");

            entity.HasIndex(e => e.ProvinceCode, "IX_JobPostings_ProvinceCode");

            entity.HasIndex(e => new { e.Status, e.ApplicationDeadline }, "IX_JobPostings_Search").HasFilter("([DeletedAt] IS NULL)");

            entity.HasIndex(e => e.WardCode, "IX_JobPostings_WardCode");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ClosedAt).HasPrecision(0);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_JobPostings_CreatedAt");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.Headcount).HasDefaultValue((short)1, "DF_JobPostings_Headcount");
            entity.Property(e => e.PublishedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.SalaryMax).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SalaryMin).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.StreetAddress).HasMaxLength(255);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.Company).WithMany(p => p.JobPostings)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostings_Companies");

            entity.HasOne(d => d.CreatedByEmployerProfile).WithMany(p => p.JobPostings)
                .HasForeignKey(d => d.CreatedByEmployerProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostings_EmployerProfiles");

            entity.HasOne(d => d.Industry).WithMany(p => p.JobPostings)
                .HasForeignKey(d => d.IndustryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostings_Industries");

            entity.HasOne(d => d.ProvinceCodeNavigation).WithMany(p => p.JobPostings)
                .HasForeignKey(d => d.ProvinceCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostings_Provinces");

            entity.HasOne(d => d.WardCodeNavigation).WithMany(p => p.JobPostings)
                .HasForeignKey(d => d.WardCode)
                .HasConstraintName("FK_JobPostings_Wards");
        });

        modelBuilder.Entity<JobPostingReview>(entity =>
        {
            entity.HasIndex(e => new { e.JobPostingId, e.SubmittedAt }, "IX_JobPostingReviews_JobPostingId");

            entity.HasIndex(e => new { e.Decision, e.SubmittedAt }, "IX_JobPostingReviews_Queue").HasFilter("([ReviewedAt] IS NULL)");

            entity.HasIndex(e => e.ReviewedByUserId, "IX_JobPostingReviews_ReviewedByUserId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Reason).HasMaxLength(1000);
            entity.Property(e => e.ReviewedAt).HasPrecision(0);
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_JobPostingReviews_SubmittedAt");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.JobPostingReviews)
                .HasForeignKey(d => d.JobPostingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostingReviews_JobPostings");

            entity.HasOne(d => d.ReviewedByUser).WithMany(p => p.JobPostingReviews)
                .HasForeignKey(d => d.ReviewedByUserId)
                .HasConstraintName("FK_JobPostingReviews_ReviewedByUser");
        });

        modelBuilder.Entity<JobPostingSkill>(entity =>
        {
            entity.HasKey(e => new { e.JobPostingId, e.SkillId });

            entity.HasIndex(e => e.SkillId, "IX_JobPostingSkills_SkillId");

            entity.Property(e => e.IsRequired).HasDefaultValue(true, "DF_JobPostingSkills_IsRequired");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.JobPostingSkills)
                .HasForeignKey(d => d.JobPostingId)
                .HasConstraintName("FK_JobPostingSkills_JobPostings");

            entity.HasOne(d => d.Skill).WithMany(p => p.JobPostingSkills)
                .HasForeignKey(d => d.SkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostingSkills_Skills");
        });

        modelBuilder.Entity<JobPostingTag>(entity =>
        {
            entity.HasKey(e => new { e.JobPostingId, e.TagId });

            entity.HasIndex(e => e.TagId, "IX_JobPostingTags_TagId");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.JobPostingTags)
                .HasForeignKey(d => d.JobPostingId)
                .HasConstraintName("FK_JobPostingTags_JobPostings");

            entity.HasOne(d => d.Tag).WithMany(p => p.JobPostingTags)
                .HasForeignKey(d => d.TagId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPostingTags_RecruitmentTags");
        });

        modelBuilder.Entity<RecruitmentTag>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_RecruitmentTags_Code").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_RecruitmentTags_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_RecruitmentTags_IsActive");
            entity.Property(e => e.NameEn).HasMaxLength(100);
            entity.Property(e => e.NameVi).HasMaxLength(100);
        });

        modelBuilder.Entity<AdSlot>(entity =>
        {
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).ValueGeneratedNever();
        });

        modelBuilder.Entity<Advertisement>(entity =>
        {
            entity.HasIndex(e => new { e.EndDate, e.StartDate }, "IX_Advertisements_EndDate");

            // Mọi cột đều do ứng dụng gửi xuống, kể cả IsEnabled = false (xem AppDbContext.Defaults.cs)
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Title).HasMaxLength(60);
            entity.Property(e => e.SponsorName).HasMaxLength(80);
            entity.Property(e => e.Description).HasMaxLength(120);
            entity.Property(e => e.ButtonText).HasMaxLength(24);
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.WideImageUrl).HasMaxLength(500);
            entity.Property(e => e.SquareImageUrl).HasMaxLength(500);
            entity.Property(e => e.ImageAlt).HasMaxLength(120);
            entity.Property(e => e.TargetUrl).HasMaxLength(500);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Advertisements_CreatedAt");
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
        });

        modelBuilder.Entity<AdvertisementPlacement>(entity =>
        {
            entity.HasKey(e => new { e.AdvertisementId, e.SlotCode });
            entity.HasIndex(e => e.SlotCode, "IX_AdvertisementPlacements_SlotCode");

            entity.HasOne(e => e.Advertisement).WithMany(e => e.Placements)
                .HasForeignKey(e => e.AdvertisementId)
                .HasConstraintName("FK_AdvertisementPlacements_Advertisements");
            entity.HasOne(e => e.Slot).WithMany(e => e.Placements)
                .HasForeignKey(e => e.SlotCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdvertisementPlacements_AdSlots");
        });

        modelBuilder.Entity<JobPostingTranslation>(entity =>
        {
            entity.HasKey(e => new { e.JobPostingId, e.LanguageCode });

            entity.Property(e => e.LanguageCode)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.JobPosting).WithMany(p => p.JobPostingTranslations)
                .HasForeignKey(d => d.JobPostingId)
                .HasConstraintName("FK_JobPostingTranslations_JobPostings");
        });

        modelBuilder.Entity<Major>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_Majors_Code")
                .IsUnique()
                .HasFilter("([Code] IS NOT NULL)");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Majors_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Majors_IsActive");
            entity.Property(e => e.NameEn).HasMaxLength(200);
            entity.Property(e => e.NameVi).HasMaxLength(200);
        });

        modelBuilder.Entity<MatchingResult>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.HasIndex(e => new { e.JobPostingId, e.ComputedAt }, "CX_MatchingResults_Posting_ComputedAt").IsClustered();

            entity.HasIndex(e => e.ApplicationId, "IX_MatchingResults_ApplicationId");

            entity.HasIndex(e => new { e.JobPostingId, e.IsLatest, e.Score }, "IX_MatchingResults_RankedApplicants").IsDescending(false, false, true);

            entity.HasIndex(e => new { e.CVId, e.IsLatest, e.Score }, "IX_MatchingResults_Recommendations").IsDescending(false, false, true);

            entity.HasIndex(e => new { e.CVId, e.JobPostingId }, "UQ_MatchingResults_Latest")
                .IsUnique()
                .HasFilter("([IsLatest]=(1))");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ComputedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_MatchingResults_ComputedAt");
            entity.Property(e => e.EducationScore).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.ExperienceScore).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Explanation).HasMaxLength(2000);
            entity.Property(e => e.IsLatest).HasDefaultValue(true, "DF_MatchingResults_IsLatest");
            entity.Property(e => e.ModelVersion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Score).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.SkillScore).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Application).WithMany(p => p.MatchingResults)
                .HasForeignKey(d => d.ApplicationId)
                .HasConstraintName("FK_MatchingResults_Applications");

            entity.HasOne(d => d.CV).WithMany(p => p.MatchingResults)
                .HasForeignKey(d => d.CVId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MatchingResults_CVs");

            entity.HasOne(d => d.JobPosting).WithMany(p => p.MatchingResults)
                .HasForeignKey(d => d.JobPostingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MatchingResults_JobPostings");
        });

        modelBuilder.Entity<MatchingResultSkill>(entity =>
        {
            entity.HasKey(e => new { e.MatchingResultId, e.SkillId });

            entity.HasIndex(e => e.SkillId, "IX_MatchingResultSkills_SkillId");

            entity.Property(e => e.Weight).HasColumnType("decimal(5, 4)");

            entity.HasOne(d => d.MatchingResult).WithMany(p => p.MatchingResultSkills)
                .HasForeignKey(d => d.MatchingResultId)
                .HasConstraintName("FK_MatchingResultSkills_MatchingResults");

            entity.HasOne(d => d.Skill).WithMany(p => p.MatchingResultSkills)
                .HasForeignKey(d => d.SkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MatchingResultSkills_Skills");
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.HasIndex(e => new { e.ApplicationId, e.SentAt }, "CX_Messages_App_SentAt").IsClustered();

            entity.HasIndex(e => e.SenderUserId, "IX_Messages_SenderUserId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.AttachmentUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Body).HasMaxLength(4000);
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.EditedAt).HasPrecision(0);
            entity.Property(e => e.ReadAt).HasPrecision(0);
            entity.Property(e => e.SentAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Messages_SentAt");

            entity.HasOne(d => d.Application).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Applications");

            entity.HasOne(d => d.SenderUser).WithMany(p => p.Messages)
                .HasForeignKey(d => d.SenderUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_SenderUser");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id).IsClustered(false);

            entity.HasIndex(e => new { e.UserId, e.CreatedAt }, "CX_Notifications_User_CreatedAt").IsClustered();

            entity.HasIndex(e => new { e.UserId, e.ReadAt }, "IX_Notifications_Unread");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Body).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Notifications_CreatedAt");
            entity.Property(e => e.LinkUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.ReadAt).HasPrecision(0);
            entity.Property(e => e.RelatedEntityType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.Type)
                .HasMaxLength(50)
                .IsUnicode(false);

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_Notifications_Users");
        });

        modelBuilder.Entity<Province>(entity =>
        {
            entity.HasKey(e => e.Code);

            entity.HasIndex(e => e.Codename, "UQ_Provinces_Codename").IsUnique();

            entity.Property(e => e.Code).ValueGeneratedNever();
            entity.Property(e => e.Codename)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.DivisionType).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Provinces_IsActive");
            entity.Property(e => e.LastSyncedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Provinces_LastSyncedAt");
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "UQ_Roles_NormalizedName").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "UQ_Skills_NormalizedName").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Skills_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Skills_IsActive");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.NormalizedName).HasMaxLength(100);
        });

        modelBuilder.Entity<StudentEducation>(entity =>
        {
            entity.HasIndex(e => e.MajorId, "IX_StudentEducations_MajorId");

            entity.HasIndex(e => e.StudentProfileId, "IX_StudentEducations_StudentProfileId");

            entity.HasIndex(e => e.UniversityId, "IX_StudentEducations_UniversityId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_StudentEducations_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.GPA).HasColumnType("decimal(4, 2)");
            entity.Property(e => e.GPAScale).HasColumnType("decimal(4, 2)");
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.Major).WithMany(p => p.StudentEducations)
                .HasForeignKey(d => d.MajorId)
                .HasConstraintName("FK_StudentEducations_Majors");

            entity.HasOne(d => d.StudentProfile).WithMany(p => p.StudentEducations)
                .HasForeignKey(d => d.StudentProfileId)
                .HasConstraintName("FK_StudentEducations_StudentProfiles");

            entity.HasOne(d => d.University).WithMany(p => p.StudentEducations)
                .HasForeignKey(d => d.UniversityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StudentEducations_Universities");
        });

        modelBuilder.Entity<StudentExperience>(entity =>
        {
            entity.HasIndex(e => e.StudentProfileId, "IX_StudentExperiences_StudentProfileId");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_StudentExperiences_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Organization).HasMaxLength(200);
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.StudentProfile).WithMany(p => p.StudentExperiences)
                .HasForeignKey(d => d.StudentProfileId)
                .HasConstraintName("FK_StudentExperiences_StudentProfiles");
        });

        modelBuilder.Entity<StudentProfile>(entity =>
        {
            entity.HasIndex(e => e.ProvinceCode, "IX_StudentProfiles_ProvinceCode");

            entity.HasIndex(e => e.WardCode, "IX_StudentProfiles_WardCode");

            entity.HasIndex(e => e.UserId, "UQ_StudentProfiles_UserId").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.AllowAIProcessing).HasDefaultValue(true, "DF_StudentProfiles_AllowAI");
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.CoverUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_StudentProfiles_CreatedAt");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.FamilyName).HasMaxLength(50);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.GivenName).HasMaxLength(50);
            entity.Property(e => e.Headline).HasMaxLength(200);
            entity.Property(e => e.IsOpenToWork).HasDefaultValue(true, "DF_StudentProfiles_IsOpenToWork");
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.StreetAddress).HasMaxLength(255);
            entity.Property(e => e.Summary).HasMaxLength(2000);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.ProvinceCodeNavigation).WithMany(p => p.StudentProfiles)
                .HasForeignKey(d => d.ProvinceCode)
                .HasConstraintName("FK_StudentProfiles_Provinces");

            entity.HasOne(d => d.User).WithOne(p => p.StudentProfile)
                .HasForeignKey<StudentProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StudentProfiles_Users");

            entity.HasOne(d => d.WardCodeNavigation).WithMany(p => p.StudentProfiles)
                .HasForeignKey(d => d.WardCode)
                .HasConstraintName("FK_StudentProfiles_Wards");
        });

        modelBuilder.Entity<StudentSkill>(entity =>
        {
            entity.HasKey(e => new { e.StudentProfileId, e.SkillId });

            entity.HasIndex(e => e.SkillId, "IX_StudentSkills_SkillId");

            entity.Property(e => e.YearsOfExperience).HasColumnType("decimal(3, 1)");

            entity.HasOne(d => d.Skill).WithMany(p => p.StudentSkills)
                .HasForeignKey(d => d.SkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StudentSkills_Skills");

            entity.HasOne(d => d.StudentProfile).WithMany(p => p.StudentSkills)
                .HasForeignKey(d => d.StudentProfileId)
                .HasConstraintName("FK_StudentSkills_StudentProfiles");
        });

        modelBuilder.Entity<University>(entity =>
        {
            entity.HasIndex(e => e.ProvinceCode, "IX_Universities_ProvinceCode");

            entity.HasIndex(e => e.Code, "UQ_Universities_Code").IsUnique();

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Universities_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Universities_IsActive");
            entity.Property(e => e.NameEn).HasMaxLength(255);
            entity.Property(e => e.NameVi).HasMaxLength(255);

            entity.HasOne(d => d.ProvinceCodeNavigation).WithMany(p => p.Universities)
                .HasForeignKey(d => d.ProvinceCode)
                .HasConstraintName("FK_Universities_Provinces");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.NormalizedEmail, "UQ_Users_NormalizedEmail").IsUnique();

            entity.HasIndex(e => e.NormalizedUserName, "UQ_Users_NormalizedUserName")
                .IsUnique()
                .HasFilter("([NormalizedUserName] IS NOT NULL)");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.AccountStatus).HasDefaultValue((byte)1, "DF_Users_AccountStatus");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Users_CreatedAt");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.LastLoginAt).HasPrecision(0);
            entity.Property(e => e.LockoutEnabled).HasDefaultValue(true, "DF_Users_LockoutEnabled");
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
            entity.Property(e => e.UserName).HasMaxLength(256);
        });

        modelBuilder.Entity<UserConsent>(entity =>
        {
            entity.HasIndex(e => new { e.UserId, e.Purpose, e.GrantedAt }, "IX_UserConsents_User_Purpose").IsDescending(false, false, true);

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.GrantedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UserConsents_GrantedAt");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.PolicyVersion)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.WithdrawnAt).HasPrecision(0);

            entity.HasOne(d => d.User).WithMany(p => p.UserConsents)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserConsents_Users");
        });

        modelBuilder.Entity<Ward>(entity =>
        {
            entity.HasKey(e => e.Code);

            entity.HasIndex(e => new { e.ProvinceCode, e.IsActive }, "IX_Wards_ProvinceCode");

            entity.Property(e => e.Code).ValueGeneratedNever();
            entity.Property(e => e.Codename)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.DivisionType).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Wards_IsActive");
            entity.Property(e => e.LastSyncedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Wards_LastSyncedAt");
            entity.Property(e => e.Name).HasMaxLength(150);

            entity.HasOne(d => d.ProvinceCodeNavigation).WithMany(p => p.Wards)
                .HasForeignKey(d => d.ProvinceCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Wards_Provinces");
        });

        // ===== Map ASP.NET Core Identity vào tên bảng trong InitDatabase.sql (mặc định là AspNet*) =====
        modelBuilder.Entity<User>().ToTable("Users");
        modelBuilder.Entity<Role>().ToTable("Roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>(b =>
        {
            b.ToTable("UserRoles");
            b.HasIndex(x => x.RoleId, "IX_UserRoles_RoleId");
        });
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.ToTable("UserLogins");
            b.Property(x => x.LoginProvider).HasMaxLength(64).IsUnicode(false);
            b.Property(x => x.ProviderKey).HasMaxLength(128).IsUnicode(false);
        });
        modelBuilder.Entity<IdentityUserToken<Guid>>(b =>
        {
            b.ToTable("UserTokens");
            b.Property(x => x.LoginProvider).HasMaxLength(64).IsUnicode(false);
            b.Property(x => x.Name).HasMaxLength(64).IsUnicode(false);
        });

        // ===== Khóa chính Guid: ứng dụng tự sinh UUIDv7 khi gọi Add() (theo Database Design) =====
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var pk = entityType.FindPrimaryKey();
            if (pk is { Properties.Count: 1 } && pk.Properties[0].ClrType == typeof(Guid))
            {
                pk.Properties[0].ValueGenerated = ValueGenerated.OnAdd;
                pk.Properties[0].SetValueGeneratorFactory((_, _) => new UuidV7ValueGenerator());
            }
        }

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
