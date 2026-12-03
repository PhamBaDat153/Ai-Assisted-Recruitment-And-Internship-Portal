using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class Message
{
    public Guid Id { get; set; }

    public Guid ApplicationId { get; set; }

    public Guid SenderUserId { get; set; }

    public string Body { get; set; } = null!;

    public string? AttachmentUrl { get; set; }

    public DateTime SentAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public DateTime? EditedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual Application Application { get; set; } = null!;

    public virtual User SenderUser { get; set; } = null!;
}
