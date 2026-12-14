using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

/// <summary>Bảng nối nhiều-nhiều: tin tuyển dụng - tag tuyển dụng.</summary>
public partial class JobPostingTag
{
    public Guid JobPostingId { get; set; }

    public Guid TagId { get; set; }

    public virtual JobPosting JobPosting { get; set; } = null!;

    public virtual RecruitmentTag Tag { get; set; } = null!;
}
