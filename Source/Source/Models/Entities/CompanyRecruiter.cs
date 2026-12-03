using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class CompanyRecruiter
{
    public Guid Id { get; set; }

    public Guid CompanyId { get; set; }

    public Guid EmployerProfileId { get; set; }

    public bool IsOwner { get; set; }

    public byte JoinStatus { get; set; }

    public DateTime RequestedAt { get; set; }

    public Guid? ApprovedByEmployerProfileId { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public virtual EmployerProfile? ApprovedByEmployerProfile { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual EmployerProfile EmployerProfile { get; set; } = null!;
}
