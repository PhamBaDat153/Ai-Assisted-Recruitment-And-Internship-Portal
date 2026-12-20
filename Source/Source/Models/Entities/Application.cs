using System;
using System.Collections.Generic;

using Source.Constants;

namespace Source.Models.Entities;

public partial class Application
{
    public Guid Id { get; set; }

    public Guid StudentProfileId { get; set; }

    public Guid JobPostingId { get; set; }

    public Guid CVId { get; set; }

    public string? CoverLetter { get; set; }

    public byte CurrentStatusId { get; set; }

    public bool CanProposeInterview => CurrentStatusId is
        ApplicationStatusIds.Submitted or ApplicationStatusIds.Reviewing or ApplicationStatusIds.Interviewing;

    public bool CanUseExistingInterview => CanProposeInterview || CurrentStatusId == ApplicationStatusIds.Offered;

    public DateTime SubmittedAt { get; set; }

    public DateTime LastStatusChangedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<ApplicationStatusHistory> ApplicationStatusHistories { get; set; } = new List<ApplicationStatusHistory>();

    public virtual CV CV { get; set; } = null!;

    public virtual ApplicationStatus CurrentStatus { get; set; } = null!;

    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();

    public virtual JobPosting JobPosting { get; set; } = null!;

    public virtual ICollection<MatchingResult> MatchingResults { get; set; } = new List<MatchingResult>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual StudentProfile StudentProfile { get; set; } = null!;
}
