using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class MatchingResultSkill
{
    public Guid MatchingResultId { get; set; }

    public Guid SkillId { get; set; }

    public byte MatchType { get; set; }

    public decimal? Weight { get; set; }

    public virtual MatchingResult MatchingResult { get; set; } = null!;

    public virtual Skill Skill { get; set; } = null!;
}
