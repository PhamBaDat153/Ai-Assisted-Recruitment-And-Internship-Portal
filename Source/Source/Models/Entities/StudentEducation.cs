using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class StudentEducation
{
    public Guid Id { get; set; }

    public Guid StudentProfileId { get; set; }

    public Guid UniversityId { get; set; }

    public Guid? MajorId { get; set; }

    public byte Degree { get; set; }

    public short StartYear { get; set; }

    public short? ExpectedGraduationYear { get; set; }

    public decimal? GPA { get; set; }

    public decimal? GPAScale { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual Major? Major { get; set; }

    public virtual StudentProfile StudentProfile { get; set; } = null!;

    public virtual University University { get; set; } = null!;
}
