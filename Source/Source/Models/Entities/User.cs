using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;

namespace Source.Models.Entities;

public partial class User : IdentityUser<Guid>
{
    public byte AccountStatus { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<ApplicationStatusHistory> ApplicationStatusHistories { get; set; } = new List<ApplicationStatusHistory>();

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual ICollection<Company> Companies { get; set; } = new List<Company>();

    public virtual ICollection<CompanyVerification> CompanyVerifications { get; set; } = new List<CompanyVerification>();

    public virtual ICollection<EmailOutbox> EmailOutboxes { get; set; } = new List<EmailOutbox>();

    public virtual EmployerProfile? EmployerProfile { get; set; }

    public virtual ICollection<ExportLog> ExportLogs { get; set; } = new List<ExportLog>();

    public virtual ICollection<JobPostingReview> JobPostingReviews { get; set; } = new List<JobPostingReview>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual StudentProfile? StudentProfile { get; set; }

    public virtual ICollection<UserConsent> UserConsents { get; set; } = new List<UserConsent>();
}
