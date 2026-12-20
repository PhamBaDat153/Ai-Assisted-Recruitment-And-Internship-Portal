using System.ComponentModel.DataAnnotations;
using Source.Constants;
using Source.Models.Entities;

namespace Source.Models.ViewModels;

public sealed class ApplyInput
{
    public Guid CvId { get; set; }

    [StringLength(4000)]
    public string? CoverLetter { get; set; }
}

public sealed class EmployerApplicationsViewModel
{
    public const string SortScore = "score";
    public const string SortNewest = "newest";
    public const string SortOldest = "oldest";

    public required IReadOnlyList<JobPosting> Postings { get; init; }
    public JobPosting? SelectedPosting { get; init; }
    public byte? SelectedStatus { get; init; }
    public string Sort { get; init; } = SortScore;
    public required IReadOnlyList<ApplicationStatus> Statuses { get; init; }
    public IReadOnlyList<EmployerApplicantRow> Rows { get; init; } = [];

    // Số liệu của toàn bộ hồ sơ trong tin (không phụ thuộc bộ lọc trạng thái).
    public int TotalCount { get; init; }
    public IReadOnlyDictionary<byte, int> StatusCounts { get; init; } = new Dictionary<byte, int>();
    public int ScoredCount { get; init; }
    public decimal? AverageScore { get; init; }
    public decimal? TopScore { get; init; }

    public int CountFor(byte statusId) => StatusCounts.TryGetValue(statusId, out int count) ? count : 0;
}

/// <summary>
/// Một dòng trong danh sách ứng viên: hồ sơ, điểm matching mới nhất (nếu có), hạng theo điểm
/// và các trạng thái nhà tuyển dụng được chuyển tiếp.
/// </summary>
public sealed class EmployerApplicantRow
{
    public required Application Application { get; init; }
    public MatchingResult? Match { get; init; }
    public int? Rank { get; init; }
    public IReadOnlyList<ApplicationStatus> NextStatuses { get; init; } = [];

    public int? Score => Match is null ? null : EmployerApplicantDisplay.RoundScore(Match.Score);
    public bool IsAiScore => Match is not null && EmployerApplicantDisplay.IsAiScore(Match);
}

public sealed class ApplicationDetailViewModel
{
    public required Application Application { get; init; }
    public required IReadOnlyList<ApplicationStatusHistory> History { get; init; }
    public required IReadOnlyList<Interview> Interviews { get; init; }
    public IReadOnlyList<ApplicationStatus> NextStatuses { get; init; } = [];
    public bool CanCreateInterview { get; init; }

    // Điểm matching mới nhất giữa CV đã nộp và tin (kèm kỹ năng khớp / thiếu); null nếu chưa đánh giá.
    public MatchingResult? Match { get; init; }
}

public sealed class InterviewFormViewModel
{
    public Guid ApplicationId { get; set; }
    public Guid? InterviewId { get; set; }
    public string? Version { get; set; }

    [Required(ErrorMessage = "Nhập tiêu đề phỏng vấn.")]
    [StringLength(150)]
    public string Title { get; set; } = "";

    [Range(1, 3)]
    public byte Mode { get; set; } = InterviewModes.Online;

    [StringLength(500)]
    public string? MeetingUrl { get; set; }

    [StringLength(255)]
    public string? Location { get; set; }

    [Range(1, 480, ErrorMessage = "Thời lượng phải từ 1 đến 480 phút.")]
    public short DurationMinutes { get; set; } = 30;

    public List<DateTime?> StartTimes { get; set; } = [];
    public string? ApplicantName { get; set; }

    // Hiển thị thêm khi đổi lịch / tạo lịch (không nhận từ form).
    public string? JobTitle { get; set; }
    public byte? RoundNumber { get; set; }
    public DateTime? CurrentSlotStart { get; set; }   // giờ ứng viên đã chọn (giờ Việt Nam), nếu có
}

public static class InterviewDisplay
{
    public static string GetStatusLabel(byte status) => status switch
    {
        InterviewStatuses.SlotsOffered => "Chờ chọn giờ",
        InterviewStatuses.Scheduled => "Đã lên lịch",
        InterviewStatuses.Completed => "Đã hoàn thành",
        InterviewStatuses.Cancelled => "Đã hủy",
        InterviewStatuses.NoShow => "Vắng mặt",
        _ => "Chưa xác định"
    };

    // Lớp màu cho nhãn trạng thái (dùng chung ở trang sinh viên và nhà tuyển dụng).
    public static string GetStatusCss(byte status) => status switch
    {
        InterviewStatuses.SlotsOffered => "is-waiting",
        InterviewStatuses.Scheduled => "is-scheduled",
        InterviewStatuses.Completed => "is-done",
        InterviewStatuses.Cancelled => "is-cancelled",
        InterviewStatuses.NoShow => "is-noshow",
        _ => "is-muted"
    };

    public static string GetModeLabel(byte mode) => mode switch
    {
        InterviewModes.Online => "Trực tuyến",
        InterviewModes.Onsite => "Trực tiếp",
        _ => "Điện thoại"
    };

    public static string GetModeIcon(byte mode) => mode switch
    {
        InterviewModes.Online => "bi-camera-video",
        InterviewModes.Onsite => "bi-geo-alt",
        _ => "bi-telephone"
    };

    private static readonly System.Globalization.CultureInfo Vietnamese = new("vi-VN");

    // "Thứ Hai, 22/12/2026" (đầu vào là giờ Việt Nam).
    public static string FormatDay(DateTime local) =>
        System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(local.ToString("dddd", Vietnamese)) + ", " + local.ToString("dd/MM/yyyy");

    // Link họp chỉ dùng khi là địa chỉ http(s) hợp lệ.
    public static Uri? SafeMeetingUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https" ? uri : null;
}

/// <summary>
/// Hiển thị dùng chung cho danh sách và chi tiết hồ sơ phía nhà tuyển dụng.
/// </summary>
public static class EmployerApplicantDisplay
{
    public static string StatusCss(byte statusId) => statusId switch
    {
        ApplicationStatusIds.Submitted => "is-new",
        ApplicationStatusIds.Reviewing => "is-review",
        ApplicationStatusIds.Interviewing => "is-interview",
        ApplicationStatusIds.Offered => "is-offer",
        ApplicationStatusIds.Hired => "is-hired",
        ApplicationStatusIds.Rejected => "is-rejected",
        _ => "is-muted"
    };

    public static string ScoreCss(int score) => score switch
    {
        >= 80 => "is-high",
        >= 60 => "is-good",
        >= 40 => "is-mid",
        _ => "is-low"
    };

    public static string RateLabel(int score) => score switch
    {
        >= 80 => "Rất phù hợp",
        >= 60 => "Phù hợp",
        >= 40 => "Phù hợp một phần",
        _ => "Chưa phù hợp"
    };

    public static int RoundScore(decimal score) => (int)Math.Round(score, MidpointRounding.AwayFromZero);

    public static bool IsAiScore(MatchingResult match) =>
        match.ModelVersion.StartsWith(Source.Services.GeminiJsonClient.ModelVersionPrefix, StringComparison.Ordinal);

    public static string Initials(string name)
    {
        string[] parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => string.Concat(parts[^2][..1], parts[^1][..1]).ToUpperInvariant()
        };
    }
}
