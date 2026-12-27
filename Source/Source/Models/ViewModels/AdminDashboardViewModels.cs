using Source.Models.Search;

namespace Source.Models.ViewModels;

/// <summary>
/// Dữ liệu trang Tổng quan hệ thống của Admin.
/// Kỳ đang xem chỉ áp dụng cho 4 chỉ số và 2 biểu đồ; các khối còn lại tính đến hiện tại.
/// </summary>
public sealed class AdminDashboardViewModel
{
    public required DashboardPeriod Period { get; init; }

    // Hàng đợi duyệt: công ty và tin chờ duyệt, chờ lâu nhất xếp trước.
    public IReadOnlyList<AdminDashboardQueueItem> Queue { get; init; } = [];
    public int PendingCompanies { get; init; }
    public int PendingPostings { get; init; }

    // Chỉ số
    public int UserCount { get; init; }
    public int NewUserCount { get; init; }
    public int VerifiedCompanyCount { get; init; }
    public int NewVerifiedCompanyCount { get; init; }
    public int ActivePostingCount { get; init; }
    public int HiringCompanyCount { get; init; }
    public int ApplicationCount { get; init; }
    public int PreviousApplicationCount { get; init; }

    public IReadOnlyList<DashboardBar> ApplicationTrend { get; init; } = [];
    public IReadOnlyList<AdminDashboardUserBar> UserTrend { get; init; } = [];
    public IReadOnlyList<DashboardStage> StudentJourney { get; init; } = [];
    public IReadOnlyList<AdminDashboardSkill> Skills { get; init; } = [];

    // Tình trạng hệ thống
    public int FailedEmailCount { get; init; }
    public string? LastEmailError { get; init; }
    public int OverduePostingCount { get; init; }
    public int UnapprovedSkillCount { get; init; }
    public int SuspendedUserCount { get; init; }

    public required PagedResult<AdminDashboardAction> RecentActions { get; init; }
}

/// <summary>
/// Một mục chờ duyệt. BlockedReason = lý do tạm thời chưa duyệt được (null nếu duyệt được ngay).
/// </summary>
public sealed record AdminDashboardQueueItem(
    bool IsCompany, Guid Id, string Name, string Detail, string? Sender, DateTime SubmittedAtUtc, int WaitingDays,
    string? BlockedReason = null)
{
    public bool IsOverdue => WaitingDays >= AdminDashboardRules.OverdueDays;
}

public sealed record AdminDashboardUserBar(DateOnly From, DateOnly To, int Students, int Employers)
{
    public int Total => Students + Employers;
}

public sealed record AdminDashboardSkill(string Name, int PostingCount, int StudentCount)
{
    // Số sinh viên có kỹ năng ít hơn số tin đang cần.
    public bool IsScarce => StudentCount < PostingCount;
}

/// <summary>
/// Một thao tác của Admin đã diễn giải từ nhật ký. EntityId chỉ có khi mở được trang chi tiết.
/// </summary>
public sealed record AdminDashboardAction(
    string Text, string? Actor, DateTime OccurredAtUtc, string? EntityType = null, Guid? EntityId = null);

/// <summary>
/// Các mốc cảnh báo và giới hạn trên dashboard Admin.
/// </summary>
public static class AdminDashboardRules
{
    public const int OverdueDays = 3;        // chờ duyệt từ số ngày này trở lên thì cảnh báo
    public const int EmailErrorDays = 30;    // chỉ đếm email gửi lỗi trong số ngày này
    public const int QueueSize = 8;          // số dòng tối đa của hàng đợi duyệt
    public const int SkillSize = 6;          // số kỹ năng được cần nhiều nhất
    public const int ActionPageSize = 4;     // số thao tác quản trị mỗi trang, vừa chiều cao biểu đồ bên cạnh
}
