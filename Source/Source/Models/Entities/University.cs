using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class University
{
    public Guid Id { get; set; }

    public string Code { get; set; } = null!;

    public string NameVi { get; set; } = null!;

    public string? NameEn { get; set; }

    public int? ProvinceCode { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Province? ProvinceCodeNavigation { get; set; }

    public virtual ICollection<StudentEducation> StudentEducations { get; set; } = new List<StudentEducation>();
}
