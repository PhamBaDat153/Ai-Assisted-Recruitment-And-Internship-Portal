namespace Source.Models.ViewModels;

/// <summary>
/// Dữ liệu trang Tổng quan tuyển dụng. Số liệu tính trên toàn bộ tin của công ty.
/// </summary>
public sealed class EmployerDashboardViewModel
{
    public Guid? CompanyId { get; init; }   // null khi chưa có công ty
    public required string CompanyName { get; set; }

    // Bước hoàn tất hồ sơ khi chưa được tuyển dụng; Ready = hiện dashboard.
    public EmployerDashboardSetup Setup { get; set; } = EmployerDashboardSetup.Ready;

    public required DashboardPeriod Period { get; init; }
    public bool HasPostings { get; init; }

    // Việc cần xử lý (chỉ chứa việc có số lượng > 0).
    public IReadOnlyList<EmployerDashboardTask> Tasks { get; init; } = [];

    // Chỉ số
    public int ActivePostings { get; init; }
    public int PendingPostings { get; init; }
    public int ReceivedCount { get; init; }
    public int PreviousReceivedCount { get; init; }
    public int InterviewsNext7Days { get; init; }
    public int HiredCount { get; init; }
    public int HeadcountTotal { get; init; }

    public IReadOnlyList<DashboardBar> Trend { get; init; } = [];
    public IReadOnlyList<DashboardStage> Funnel { get; init; } = [];
    public int RejectedCount { get; init; }
    public int WithdrawnCount { get; init; }

    public IReadOnlyList<EmployerDashboardCandidate> Candidates { get; init; } = [];
    public int NewCandidateCount { get; init; }

    public IReadOnlyList<EmployerDashboardInterview> Interviews { get; init; } = [];
    public int WaitingInterviewCount { get; init; }

    public IReadOnlyList<EmployerDashboardJob> Jobs { get; init; } = [];
}

public enum EmployerDashboardSetup
{
    Ready,
    NoCompany,
    WaitingForMembership,
    WaitingForVerification,
    CompanyRejected,
    CompanySuspended
}

public enum EmployerDashboardTaskKind
{
    OverdueApplications,
    InterviewResults,
    ExpiringInterviewSlots,
    RejectedPostings,
    ExpiringPostings,
    UnreadMessages
}

/// <summary>
/// Một dòng việc cần xử lý. JobPostingId = tin nên mở trước (null thì mở trang danh sách).
/// </summary>
public sealed record EmployerDashboardTask(
    EmployerDashboardTaskKind Kind, int Count, Guid? JobPostingId = null, string? JobTitle = null, int JobCount = 0);

public sealed record EmployerDashboardCandidate(
    Guid ApplicationId, string Name, string JobTitle, DateTime SubmittedAtUtc, int? Score);

public sealed record EmployerDashboardInterview(
    Guid ApplicationId, string Name, string JobTitle, byte RoundNumber, byte Mode, string? MeetingUrl,
    DateTime StartAtUtc, DateTime EndAtUtc);

public sealed record EmployerDashboardJob(
    Guid Id, string Title, int Views, int Applications, int NewApplications, int Hired, int Headcount,
    DateOnly Deadline, int DaysLeft)
{
    // Nhiều người xem mà chưa ai nộp: nên xem lại nội dung hoặc điều kiện của tin.
    public bool HasViewsButNoApplications => Applications == 0 && Views >= EmployerDashboardRules.LowConversionViews;
}

/// <summary>
/// Các mốc cảnh báo trên dashboard nhà tuyển dụng.
/// </summary>
public static class EmployerDashboardRules
{
    public const int OverdueDays = 3;            // đơn mới nộp quá số ngày này mà chưa xem
    public const int DeadlineWarningDays = 7;    // tin còn tối đa số ngày này là hết hạn
    public const int SlotWarningHours = 24;      // khung giờ phỏng vấn cuối cùng còn dưới số giờ này
    public const int LowConversionViews = 50;    // từ số lượt xem này mà chưa có đơn nào thì nhắc
    public const int ListSize = 5;               // số dòng tối đa của danh sách ứng viên / phỏng vấn
}
