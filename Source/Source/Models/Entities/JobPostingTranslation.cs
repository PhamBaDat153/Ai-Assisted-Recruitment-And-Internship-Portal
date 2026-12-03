using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class JobPostingTranslation
{
    public Guid JobPostingId { get; set; }

    public string LanguageCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Requirements { get; set; } = null!;

    public string? Benefits { get; set; }

    public virtual JobPosting JobPosting { get; set; } = null!;
}
