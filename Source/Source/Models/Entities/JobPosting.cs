using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class JobPosting
{
    public Guid Id { get; set; }

    public Guid CompanyId { get; set; }

    public Guid CreatedByEmployerProfileId { get; set; }

    public Guid IndustryId { get; set; }

    public byte JobType { get; set; }

    public byte WorkMode { get; set; }

    public byte ExperienceLevel { get; set; }

    public decimal? SalaryMin { get; set; }

    public decimal? SalaryMax { get; set; }

    public byte? SalaryPeriod { get; set; }

    public bool IsSalaryNegotiable { get; set; }

    public short Headcount { get; set; }

    public byte? DurationMonths { get; set; }

    public byte? MinAiMatchScore { get; set; }

    public int ProvinceCode { get; set; }

    public int? WardCode { get; set; }

    public string? StreetAddress { get; set; }

    public DateOnly ApplicationDeadline { get; set; }

    public byte Status { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public byte? ClosedReason { get; set; }

    public int ViewCount { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<AISuggestion> AISuggestions { get; set; } = new List<AISuggestion>();

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    public virtual Company Company { get; set; } = null!;

    public virtual EmployerProfile CreatedByEmployerProfile { get; set; } = null!;

    public virtual ICollection<ExportLog> ExportLogs { get; set; } = new List<ExportLog>();

    public virtual Industry Industry { get; set; } = null!;

    public virtual ICollection<JobPostingReview> JobPostingReviews { get; set; } = new List<JobPostingReview>();

    public virtual ICollection<JobPostingSkill> JobPostingSkills { get; set; } = new List<JobPostingSkill>();

    public virtual ICollection<JobPostingTag> JobPostingTags { get; set; } = new List<JobPostingTag>();

    public virtual ICollection<JobPostingTranslation> JobPostingTranslations { get; set; } = new List<JobPostingTranslation>();

    public virtual ICollection<MatchingResult> MatchingResults { get; set; } = new List<MatchingResult>();

    public virtual Province ProvinceCodeNavigation { get; set; } = null!;

    public virtual Ward? WardCodeNavigation { get; set; }
}
