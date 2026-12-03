using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class Province
{
    public int Code { get; set; }

    public string Name { get; set; } = null!;

    public string Codename { get; set; } = null!;

    public string DivisionType { get; set; } = null!;

    public short? PhoneCode { get; set; }

    public bool IsActive { get; set; }

    public DateTime LastSyncedAt { get; set; }

    public virtual ICollection<Company> Companies { get; set; } = new List<Company>();

    public virtual ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();

    public virtual ICollection<StudentProfile> StudentProfiles { get; set; } = new List<StudentProfile>();

    public virtual ICollection<University> Universities { get; set; } = new List<University>();

    public virtual ICollection<Ward> Wards { get; set; } = new List<Ward>();
}
