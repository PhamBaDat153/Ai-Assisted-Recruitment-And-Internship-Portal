using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class Skill
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string NormalizedName { get; set; } = null!;

    public byte Category { get; set; }

    public bool IsApproved { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<CVParsedSkill> CVParsedSkills { get; set; } = new List<CVParsedSkill>();

    public virtual ICollection<JobPostingSkill> JobPostingSkills { get; set; } = new List<JobPostingSkill>();

    public virtual ICollection<MatchingResultSkill> MatchingResultSkills { get; set; } = new List<MatchingResultSkill>();

    public virtual ICollection<StudentSkill> StudentSkills { get; set; } = new List<StudentSkill>();
}
