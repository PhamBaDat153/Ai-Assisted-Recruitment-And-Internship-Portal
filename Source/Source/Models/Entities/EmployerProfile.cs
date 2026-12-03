using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class EmployerProfile
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? JobTitle { get; set; }

    public string? PhoneNumber { get; set; }

    public string? AvatarUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<CompanyRecruiter> CompanyRecruiterApprovedByEmployerProfiles { get; set; } = new List<CompanyRecruiter>();

    public virtual ICollection<CompanyRecruiter> CompanyRecruiterEmployerProfiles { get; set; } = new List<CompanyRecruiter>();

    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();

    public virtual ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();

    public virtual User User { get; set; } = null!;
}
