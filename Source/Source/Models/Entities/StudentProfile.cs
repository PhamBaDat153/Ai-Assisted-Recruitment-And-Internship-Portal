using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class StudentProfile
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? FamilyName { get; set; }

    public string? GivenName { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public byte? Gender { get; set; }

    public string? PhoneNumber { get; set; }

    public int? ProvinceCode { get; set; }

    public int? WardCode { get; set; }

    public string? StreetAddress { get; set; }

    public string? Headline { get; set; }

    public string? Summary { get; set; }

    public string? AvatarUrl { get; set; }

    public string? CoverUrl { get; set; }

    public bool IsOpenToWork { get; set; }

    public bool ShowPhoneToEmployers { get; set; }

    public bool ShowEmailToEmployers { get; set; }

    public bool AllowAIProcessing { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<AISuggestion> AISuggestions { get; set; } = new List<AISuggestion>();

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    public virtual ICollection<CV> CVs { get; set; } = new List<CV>();

    public virtual Province? ProvinceCodeNavigation { get; set; }

    public virtual ICollection<StudentEducation> StudentEducations { get; set; } = new List<StudentEducation>();

    public virtual ICollection<StudentExperience> StudentExperiences { get; set; } = new List<StudentExperience>();

    public virtual ICollection<StudentSkill> StudentSkills { get; set; } = new List<StudentSkill>();

    public virtual User User { get; set; } = null!;

    public virtual Ward? WardCodeNavigation { get; set; }
}
