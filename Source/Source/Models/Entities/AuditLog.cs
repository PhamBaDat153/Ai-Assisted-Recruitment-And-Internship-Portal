using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class AuditLog
{
    public Guid Id { get; set; }

    public DateTime OccurredAt { get; set; }

    public Guid? UserId { get; set; }

    public string? ActorRole { get; set; }

    public byte ActorType { get; set; }

    public byte Category { get; set; }

    public string Action { get; set; } = null!;

    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public string? ChangedColumns { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public string? RequestPath { get; set; }

    public string? HttpMethod { get; set; }

    public string? CorrelationId { get; set; }

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public virtual User? User { get; set; }
}
