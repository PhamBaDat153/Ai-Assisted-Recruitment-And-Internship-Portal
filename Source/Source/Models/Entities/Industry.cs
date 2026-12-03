using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class Industry
{
    public Guid Id { get; set; }

    public string Code { get; set; } = null!;

    public string NameVi { get; set; } = null!;

    public string NameEn { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Company> Companies { get; set; } = new List<Company>();

    public virtual ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();
}
