using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class Company
{
    public Guid Id { get; set; }

    public string NameVi { get; set; } = null!;

    public string? NameEn { get; set; }

    public string? ShortName { get; set; }

    public string TaxIdentificationNumber { get; set; } = null!;

    public Guid IndustryId { get; set; }

    public byte CompanySize { get; set; }

    public string Email { get; set; } = null!;

    public string PhoneNumber { get; set; } = null!;

    public string? Website { get; set; }

    public string? LogoUrl { get; set; }

    public string? Description { get; set; }

    public int ProvinceCode { get; set; }

    public int? WardCode { get; set; }

    public string? StreetAddress { get; set; }

    public byte VerificationStatus { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<CompanyRecruiter> CompanyRecruiters { get; set; } = new List<CompanyRecruiter>();

    public virtual ICollection<CompanyVerification> CompanyVerifications { get; set; } = new List<CompanyVerification>();

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<ExportLog> ExportLogs { get; set; } = new List<ExportLog>();

    public virtual Industry Industry { get; set; } = null!;

    public virtual ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();

    public virtual Province ProvinceCodeNavigation { get; set; } = null!;

    public virtual Ward? WardCodeNavigation { get; set; }
}
