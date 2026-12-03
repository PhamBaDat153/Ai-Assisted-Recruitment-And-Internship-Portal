using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class StudentSkill
{
    public Guid StudentProfileId { get; set; }

    public Guid SkillId { get; set; }

    public byte ProficiencyLevel { get; set; }

    public decimal? YearsOfExperience { get; set; }

    public virtual Skill Skill { get; set; } = null!;

    public virtual StudentProfile StudentProfile { get; set; } = null!;
}
