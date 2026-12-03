using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class ApplicationStatusHistory
{
    public Guid Id { get; set; }

    public Guid ApplicationId { get; set; }

    public byte? FromStatusId { get; set; }

    public byte ToStatusId { get; set; }

    public Guid ChangedByUserId { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Note { get; set; }

    public virtual Application Application { get; set; } = null!;

    public virtual User ChangedByUser { get; set; } = null!;

    public virtual ApplicationStatus? FromStatus { get; set; }

    public virtual ApplicationStatus ToStatus { get; set; } = null!;
}
