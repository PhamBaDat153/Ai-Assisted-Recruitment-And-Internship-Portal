using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class UserConsent
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public byte Purpose { get; set; }

    public string PolicyVersion { get; set; } = null!;

    public bool IsGranted { get; set; }

    public DateTime GrantedAt { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public string? IpAddress { get; set; }

    public virtual User User { get; set; } = null!;
}
