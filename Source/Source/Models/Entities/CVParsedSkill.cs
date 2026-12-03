using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class CVParsedSkill
{
    public Guid CVId { get; set; }

    public Guid SkillId { get; set; }

    public decimal Confidence { get; set; }

    public string? EvidenceText { get; set; }

    public virtual CV CV { get; set; } = null!;

    public virtual Skill Skill { get; set; } = null!;
}
