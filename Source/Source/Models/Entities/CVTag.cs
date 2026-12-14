using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

/// <summary>Bảng nối nhiều-nhiều: phiên bản CV - tag tuyển dụng.</summary>
public partial class CVTag
{
    public Guid CVId { get; set; }

    public Guid TagId { get; set; }

    public virtual CV CV { get; set; } = null!;

    public virtual RecruitmentTag Tag { get; set; } = null!;
}
