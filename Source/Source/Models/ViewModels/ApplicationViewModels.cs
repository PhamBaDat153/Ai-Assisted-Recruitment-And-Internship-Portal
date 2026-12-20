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
    public required IReadOnlyList<JobPosting> Postings { get; init; }
    public JobPosting? SelectedPosting { get; init; }
    public byte? SelectedStatus { get; init; }
    public required IReadOnlyList<ApplicationStatus> Statuses { get; init; }
    public required IReadOnlyList<Application> Applications { get; init; }
}

public sealed class ApplicationDetailViewModel
{
    public required Application Application { get; init; }
    public required IReadOnlyList<ApplicationStatusHistory> History { get; init; }
    public required IReadOnlyList<Interview> Interviews { get; init; }
    public IReadOnlyList<ApplicationStatus> NextStatuses { get; init; } = [];
    public bool CanCreateInterview { get; init; }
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
}
