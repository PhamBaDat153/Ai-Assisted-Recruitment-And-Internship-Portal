using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

public partial class InterviewSlot
{
    public Guid Id { get; set; }

    public Guid InterviewId { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public bool IsBooked { get; set; }

    public virtual Interview? Interview { get; set; }

    public virtual Interview InterviewNavigation { get; set; } = null!;
}
