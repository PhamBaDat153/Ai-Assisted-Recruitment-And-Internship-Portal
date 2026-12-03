using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class CompanyVerification
{
    public Guid Id { get; set; }

    public Guid CompanyId { get; set; }

    public byte Decision { get; set; }

    public string? Reason { get; set; }

    public string? DocumentUrl { get; set; }

    public DateTime SubmittedAt { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual User? ReviewedByUser { get; set; }
}
