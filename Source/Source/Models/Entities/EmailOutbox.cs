using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class EmailOutbox
{
    public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public string ToEmail { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string? BodyHtml { get; set; }

    public string TemplateCode { get; set; } = null!;

    public byte Status { get; set; }

    public byte Attempts { get; set; }

    public string? LastError { get; set; }

    public DateTime? SentAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User? User { get; set; }
}
