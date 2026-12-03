using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class ExportLog
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid? CompanyId { get; set; }

    public Guid? JobPostingId { get; set; }

    public byte ExportType { get; set; }

    public byte Format { get; set; }

    public int RowCount { get; set; }

    public string? FilterJson { get; set; }

    public DateTime ExportedAt { get; set; }

    public virtual Company? Company { get; set; }

    public virtual JobPosting? JobPosting { get; set; }

    public virtual User User { get; set; } = null!;
}
