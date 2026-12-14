using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class CV
{
    public Guid Id { get; set; }

    public Guid StudentProfileId { get; set; }

    public string Title { get; set; } = null!;

    public string LanguageCode { get; set; } = null!;

    public string FileName { get; set; } = null!;

    public string StoragePath { get; set; } = null!;

    public string ContentType { get; set; } = null!;

    public int FileSizeBytes { get; set; }

    public string FileHashSha256 { get; set; } = null!;

    public bool IsDefault { get; set; }

    public byte ParseStatus { get; set; }

    public DateTime? ParsedAt { get; set; }

    public string? ParserModelVersion { get; set; }

    public string? ParsedText { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<AISuggestion> AISuggestions { get; set; } = new List<AISuggestion>();

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    public virtual ICollection<CVParsedSkill> CVParsedSkills { get; set; } = new List<CVParsedSkill>();

    public virtual ICollection<CVTag> CVTags { get; set; } = new List<CVTag>();

    public virtual ICollection<MatchingResult> MatchingResults { get; set; } = new List<MatchingResult>();

    public virtual StudentProfile StudentProfile { get; set; } = null!;
}
