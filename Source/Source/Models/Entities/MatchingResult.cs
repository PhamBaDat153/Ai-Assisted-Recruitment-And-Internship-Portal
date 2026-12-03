using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class MatchingResult
{
    public Guid Id { get; set; }

    public Guid CVId { get; set; }

    public Guid JobPostingId { get; set; }

    public Guid? ApplicationId { get; set; }

    public decimal Score { get; set; }

    public decimal? SkillScore { get; set; }

    public decimal? ExperienceScore { get; set; }

    public decimal? EducationScore { get; set; }

    public string ModelVersion { get; set; } = null!;

    public byte Trigger { get; set; }

    public string? Explanation { get; set; }

    public bool IsLatest { get; set; }

    public DateTime ComputedAt { get; set; }

    public virtual Application? Application { get; set; }

    public virtual CV CV { get; set; } = null!;

    public virtual JobPosting JobPosting { get; set; } = null!;

    public virtual ICollection<MatchingResultSkill> MatchingResultSkills { get; set; } = new List<MatchingResultSkill>();
}
