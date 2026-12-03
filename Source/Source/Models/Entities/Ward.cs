using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class Ward
{
    public int Code { get; set; }

    public int ProvinceCode { get; set; }

    public string Name { get; set; } = null!;

    public string Codename { get; set; } = null!;

    public string DivisionType { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime LastSyncedAt { get; set; }

    public virtual ICollection<Company> Companies { get; set; } = new List<Company>();

    public virtual ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();

    public virtual Province ProvinceCodeNavigation { get; set; } = null!;

    public virtual ICollection<StudentProfile> StudentProfiles { get; set; } = new List<StudentProfile>();
}
