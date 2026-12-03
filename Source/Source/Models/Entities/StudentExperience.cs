using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class StudentExperience
{
    public Guid Id { get; set; }

    public Guid StudentProfileId { get; set; }

    public byte ExperienceType { get; set; }

    public string Title { get; set; } = null!;

    public string? Organization { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual StudentProfile StudentProfile { get; set; } = null!;
}
