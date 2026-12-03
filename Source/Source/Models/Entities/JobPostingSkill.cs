using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class JobPostingSkill
{
    public Guid JobPostingId { get; set; }

    public Guid SkillId { get; set; }

    public bool IsRequired { get; set; }

    public byte? MinProficiencyLevel { get; set; }

    public virtual JobPosting JobPosting { get; set; } = null!;

    public virtual Skill Skill { get; set; } = null!;
}
