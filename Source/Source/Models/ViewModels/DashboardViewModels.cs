namespace Source.Models.ViewModels;

// Các kiểu dùng chung cho dashboard nhà tuyển dụng và dashboard Admin.

/// <summary>
/// Khoảng thời gian của số liệu và biểu đồ. BarDays = số ngày gộp trong một cột biểu đồ.
/// </summary>
public sealed record DashboardPeriod(string Key, string Label, int Days, int BarDays)
{
    public static readonly IReadOnlyList<DashboardPeriod> All =
    [
        new("4w", "4 tuần qua", 28, 7),
        new("3m", "3 tháng qua", 91, 7),
        new("6m", "6 tháng qua", 182, 14)
    ];

    // Giá trị lạ trên URL thì dùng 4 tuần.
    public static DashboardPeriod Resolve(string? key) =>
        All.FirstOrDefault(period => period.Key == key) ?? All[0];
}

public sealed record DashboardBar(DateOnly From, DateOnly To, int Count);

public sealed record DashboardStage(string Label, int Count, int Percent);
