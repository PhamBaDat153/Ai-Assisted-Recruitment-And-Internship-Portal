using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class AISuggestion
{
    public Guid Id { get; set; }

    public Guid StudentProfileId { get; set; }

    public Guid? CVId { get; set; }

    public Guid? JobPostingId { get; set; }

    public byte TargetType { get; set; }

    public string? InputText { get; set; }

    public string SuggestionText { get; set; } = null!;

    public string ModelVersion { get; set; } = null!;

    public byte? Rating { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual CV? CV { get; set; }

    public virtual JobPosting? JobPosting { get; set; }

    public virtual StudentProfile StudentProfile { get; set; } = null!;
}
