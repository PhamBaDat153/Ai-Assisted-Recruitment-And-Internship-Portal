using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class ApplicationStatus
{
    public byte Id { get; set; }

    public string Code { get; set; } = null!;

    public string NameVi { get; set; } = null!;

    public string NameEn { get; set; } = null!;

    public byte SortOrder { get; set; }

    public bool IsFinal { get; set; }

    public virtual ICollection<ApplicationStatusHistory> ApplicationStatusHistoryFromStatuses { get; set; } = new List<ApplicationStatusHistory>();

    public virtual ICollection<ApplicationStatusHistory> ApplicationStatusHistoryToStatuses { get; set; } = new List<ApplicationStatusHistory>();

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();
}
