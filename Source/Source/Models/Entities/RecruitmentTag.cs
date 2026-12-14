using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

/// <summary>Tag tuyển dụng (nhóm ngành nghề) gắn cho tin tuyển dụng và CV.</summary>
public partial class RecruitmentTag
{
    public Guid Id { get; set; }

    public string Code { get; set; } = null!;

    public string NameVi { get; set; } = null!;

    public string NameEn { get; set; } = null!;

    public short SortOrder { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<CVTag> CVTags { get; set; } = new List<CVTag>();

    public virtual ICollection<JobPostingTag> JobPostingTags { get; set; } = new List<JobPostingTag>();
}
