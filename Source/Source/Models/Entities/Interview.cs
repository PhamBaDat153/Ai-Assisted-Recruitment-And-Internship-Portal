using System;
using System.Collections.Generic;

using Source.Constants;

namespace Source.Models.Entities;

public partial class Interview
{
    public Guid Id { get; set; }

    public Guid ApplicationId { get; set; }

    public byte RoundNumber { get; set; }

    public string Title { get; set; } = null!;

    public byte Mode { get; set; }

    public string? MeetingUrl { get; set; }

    public string? Location { get; set; }

    public short DurationMinutes { get; set; }

    public Guid? SelectedSlotId { get; set; }

    public byte Status { get; set; }

    public bool IsActive => Status is InterviewStatuses.SlotsOffered or InterviewStatuses.Scheduled;

    public byte? Outcome { get; set; }

    public string? Feedback { get; set; }

    public Guid CreatedByEmployerProfileId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Application Application { get; set; } = null!;

    public virtual EmployerProfile CreatedByEmployerProfile { get; set; } = null!;

    public virtual ICollection<InterviewSlot> InterviewSlots { get; set; } = new List<InterviewSlot>();

    public virtual InterviewSlot? SelectedSlot { get; set; }
}
