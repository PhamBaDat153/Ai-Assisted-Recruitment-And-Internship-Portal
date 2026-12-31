using Source.Constants;
using Source.Models.Entities;
using Source.Utilities;

namespace Source.Models.ViewModels;

// Giá trị "kết quả" trên form ghi kết quả phỏng vấn: 1 Đạt, 2 Không đạt (như InterviewOutcomes) và Vắng mặt.
public static class InterviewResultInput
{
    public const byte NoShow = 4;
}

public enum TrackStepState
{
    Done,
    Skipped,   // hồ sơ cũ từng nhảy qua bước này trước khi có quy trình một đường thẳng
    Current,
    Locked,
    Stopped
}

public sealed record TrackStep(byte Number, string Name, TrackStepState State, string Hint);

/// <summary>
/// Đường 5 bước ở đầu trang chi tiết. Nội dung của bước đang mở là partial PanelView
/// nằm ngay dưới bước đó (màn rộng: ô liền với thẻ bước; màn hẹp: bung ra tại chỗ).
/// </summary>
public sealed class RecruitmentTrackViewModel
{
    public required IReadOnlyList<TrackStep> Steps { get; init; }
    public required ApplicationDetailViewModel Panel { get; init; }
    public string PanelView { get; init; } = "_StepPanel";

    public static RecruitmentTrackViewModel Create(ApplicationDetailViewModel detail, bool forStudent) => new()
    {
        Steps = RecruitmentFlowDisplay.BuildSteps(detail, forStudent),
        Panel = detail
    };
}

// Đường thu nhỏ trong danh sách.
public sealed record RecruitmentMiniViewModel(byte Step, bool Stopped, bool Finished)
{
    public static RecruitmentMiniViewModel Create(Application application) => new(
        RecruitmentFlow.GetStep(application.CurrentStatusId, application.ApplicationStatusHistories),
        RecruitmentFlow.IsStopped(application.CurrentStatusId),
        application.CurrentStatusId == ApplicationStatusIds.Hired);
}

/// <summary>
/// Chữ hiển thị của quy trình, viết theo người đang xem (nhà tuyển dụng hoặc sinh viên).
/// </summary>
public static class RecruitmentFlowDisplay
{
    public static IReadOnlyList<TrackStep> BuildSteps(ApplicationDetailViewModel detail, bool forStudent)
    {
        Application application = detail.Application;
        byte current = detail.Step;
        bool stopped = detail.Stage == RecruitmentStage.Stopped;
        bool hired = detail.Stage == RecruitmentStage.Hired;

        return RecruitmentFlow.Steps.Select(item =>
        {
            (byte step, string name) = item;
            if (step == current)
            {
                return new TrackStep(step, name,
                    stopped ? TrackStepState.Stopped : hired ? TrackStepState.Done : TrackStepState.Current,
                    StageHint(application, detail.Stage, detail.Round, current, forStudent));
            }
            if (step > current)
            {
                return new TrackStep(step, name, TrackStepState.Locked, stopped ? "Không mở" : LockedHint(step, forStudent));
            }

            DateTime? completedAt = detail.History
                .Where(history => history.FromStatusId == step && history.ToStatusId <= RecruitmentFlow.LastStep)
                .Select(history => (DateTime?)history.ChangedAt)
                .Max();
            if (step == RecruitmentFlow.FirstStep)
            {
                return new TrackStep(step, name, TrackStepState.Done, "Nộp " + Day(application.SubmittedAt));
            }
            return completedAt is DateTime completed
                ? new TrackStep(step, name, TrackStepState.Done, (step == ApplicationStatusIds.Offered ? "Nhận lời " : "Đạt ") + Day(completed))
                : new TrackStep(step, name, TrackStepState.Skipped, "Đã bỏ qua");
        }).ToList();
    }

    // Một dòng ngắn cho biết bước hiện tại đang chờ gì.
    public static string StageHint(Application application, RecruitmentStage stage, Interview? round, byte step, bool forStudent)
    {
        string changed = Day(application.LastStatusChangedAt);
        return stage switch
        {
            RecruitmentStage.WaitingReceive => forStudent ? "Chờ nhà tuyển dụng nhận hồ sơ" : "Chờ bạn nhận",
            RecruitmentStage.WaitingReview => forStudent ? "Nhà tuyển dụng đang xem xét" : "Chờ bạn kết luận",
            RecruitmentStage.WaitingInvitation when round?.Status == InterviewStatuses.NoShow =>
                forStudent ? "Bạn vắng mặt, chờ lịch mới" : "Ứng viên vắng mặt",
            RecruitmentStage.WaitingInvitation => forStudent ? "Chờ khung giờ phỏng vấn" : "Chưa gửi khung giờ",
            RecruitmentStage.WaitingSlot => forStudent ? "Chờ bạn chọn giờ" : "Chờ ứng viên chọn giờ",
            RecruitmentStage.SlotsExpired => forStudent ? "Chờ khung giờ mới" : "Khung giờ đã qua",
            RecruitmentStage.WaitingInterview => "Hẹn " + Time(round!.SelectedSlot!.StartAt),
            RecruitmentStage.WaitingResult => forStudent ? "Chờ kết quả phỏng vấn" : "Chờ bạn ghi kết quả",
            RecruitmentStage.InterviewPassed => forStudent ? $"Bạn đã đạt vòng {round!.RoundNumber}" : "Đạt, chờ gửi đề nghị",
            RecruitmentStage.WaitingAnswer => forStudent ? "Chờ bạn trả lời" : "Chờ ứng viên trả lời",
            RecruitmentStage.Hired => (forStudent ? "Bạn nhận lời " : "Ứng viên nhận lời ") + changed,
            _ => application.CurrentStatusId == ApplicationStatusIds.Rejected
                ? (forStudent ? "Không được chọn " : "Từ chối ") + changed
                : (forStudent ? "Bạn " : "Ứng viên ") + (step == ApplicationStatusIds.Offered ? "từ chối " : "rút ") + changed
        };
    }

    // Nút của việc kế tiếp trong danh sách; null khi đang chờ bên kia hoặc hồ sơ đã kết thúc.
    public static string? NextAction(RecruitmentStage stage, bool forStudent) => forStudent
        ? stage switch
        {
            RecruitmentStage.WaitingSlot => "Chọn giờ",
            RecruitmentStage.WaitingAnswer => "Trả lời",
            _ => null
        }
        : stage switch
        {
            RecruitmentStage.WaitingReceive => "Nhận hồ sơ",
            RecruitmentStage.WaitingReview => "Kết luận hồ sơ",
            RecruitmentStage.WaitingInvitation => "Mời phỏng vấn",
            RecruitmentStage.SlotsExpired => "Đổi khung giờ",
            RecruitmentStage.WaitingResult => "Ghi kết quả",
            RecruitmentStage.InterviewPassed => "Gửi đề nghị",
            _ => null
        };

    private static string LockedHint(byte step, bool forStudent) => step switch
    {
        ApplicationStatusIds.Reviewing => forStudent ? "Mở khi hồ sơ được nhận" : "Mở khi bạn nhận hồ sơ",
        ApplicationStatusIds.Interviewing => forStudent ? "Mở khi hồ sơ đạt" : "Mở khi hồ sơ được kết luận Đạt",
        ApplicationStatusIds.Offered => forStudent ? "Mở khi phỏng vấn đạt" : "Mở khi phỏng vấn có kết quả Đạt",
        _ => forStudent ? "Mở khi bạn nhận lời" : "Mở khi ứng viên nhận lời"
    };

    public static string Day(DateTime utc) => VietnamTime.FromUtc(utc).ToString("dd/MM/yyyy");

    public static string Time(DateTime utc) => VietnamTime.FromUtc(utc).ToString("HH:mm, dd/MM/yyyy");
}
