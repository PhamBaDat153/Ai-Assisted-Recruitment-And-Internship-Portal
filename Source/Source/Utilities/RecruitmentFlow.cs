using Source.Constants;
using Source.Models.Entities;

namespace Source.Utilities;

/// <summary>
/// Việc đang chờ trong bước hiện tại của hồ sơ.
/// </summary>
public enum RecruitmentStage
{
    WaitingReceive,     // Bước 1: chờ nhà tuyển dụng nhận hồ sơ
    WaitingReview,      // Bước 2: chờ nhà tuyển dụng kết luận
    WaitingInvitation,  // Bước 3: chưa có vòng phỏng vấn nào đang mở
    WaitingSlot,        // Bước 3: chờ ứng viên chọn giờ
    SlotsExpired,       // Bước 3: mọi khung giờ đã qua mà ứng viên chưa chọn
    WaitingInterview,   // Bước 3: đã chốt giờ, chưa tới giờ phỏng vấn
    WaitingResult,      // Bước 3: tới giờ rồi, chờ nhà tuyển dụng ghi kết quả
    InterviewPassed,    // Bước 3: vòng gần nhất Đạt, chờ gửi đề nghị
    WaitingAnswer,      // Bước 4: chờ ứng viên trả lời đề nghị
    Hired,              // Bước 5
    Stopped             // Từ chối hoặc ứng viên tự rút
}

/// <summary>
/// Luật của quy trình tuyển dụng: một đường thẳng 5 bước, mỗi lúc chỉ một bước mở,
/// bước đang mở hoàn thành thì bước kế tiếp mới mở và không quay lại bước cũ.
/// Hồ sơ chỉ có thể dừng (từ chối / rút) ngay tại bước đang mở.
/// Mọi nơi cần biết "được làm gì tiếp" đều hỏi lớp này, không tự so sánh trạng thái.
/// </summary>
public static class RecruitmentFlow
{
    public const byte FirstStep = ApplicationStatusIds.Submitted;
    public const byte LastStep = ApplicationStatusIds.Hired;

    // Bước trùng với mã trạng thái 1..5 trong bảng ApplicationStatuses.
    public static readonly IReadOnlyList<(byte Step, string Name)> Steps =
    [
        (ApplicationStatusIds.Submitted, "Nộp hồ sơ"),
        (ApplicationStatusIds.Reviewing, "Xem xét"),
        (ApplicationStatusIds.Interviewing, "Phỏng vấn"),
        (ApplicationStatusIds.Offered, "Đề nghị nhận việc"),
        (ApplicationStatusIds.Hired, "Đã tuyển")
    ];

    public static string StepName(byte step) => Steps[Math.Clamp(step, FirstStep, LastStep) - 1].Name;

    public static bool IsStopped(byte statusId) => statusId is ApplicationStatusIds.Rejected or ApplicationStatusIds.Withdrawn;

    // Còn đang đi trên đường: chưa tuyển, chưa dừng.
    public static bool IsOpen(byte statusId) => statusId is >= ApplicationStatusIds.Submitted and < ApplicationStatusIds.Hired;

    // Vòng quyết định bước Phỏng vấn: vòng gần nhất chưa bị hủy.
    public static Interview? CurrentRound(IEnumerable<Interview> rounds) => rounds
        .Where(round => round.Status != InterviewStatuses.Cancelled)
        .MaxBy(round => round.RoundNumber);

    // rounds cần kèm InterviewSlots và SelectedSlot.
    public static RecruitmentStage GetStage(byte statusId, IEnumerable<Interview> rounds, DateTime nowUtc) => statusId switch
    {
        ApplicationStatusIds.Submitted => RecruitmentStage.WaitingReceive,
        ApplicationStatusIds.Reviewing => RecruitmentStage.WaitingReview,
        ApplicationStatusIds.Interviewing => GetInterviewStage(CurrentRound(rounds), nowUtc),
        ApplicationStatusIds.Offered => RecruitmentStage.WaitingAnswer,
        ApplicationStatusIds.Hired => RecruitmentStage.Hired,
        _ => RecruitmentStage.Stopped
    };

    private static RecruitmentStage GetInterviewStage(Interview? round, DateTime nowUtc) => round switch
    {
        { Status: InterviewStatuses.SlotsOffered } => round.InterviewSlots.Any(slot => slot.StartAt > nowUtc)
            ? RecruitmentStage.WaitingSlot
            : RecruitmentStage.SlotsExpired,
        { Status: InterviewStatuses.Scheduled } => HasStarted(round, nowUtc)
            ? RecruitmentStage.WaitingResult
            : RecruitmentStage.WaitingInterview,
        { Status: InterviewStatuses.Completed, Outcome: InterviewOutcomes.Pass } => RecruitmentStage.InterviewPassed,
        // Chưa mời, hoặc vòng gần nhất ứng viên vắng mặt: phải mời lại.
        _ => RecruitmentStage.WaitingInvitation
    };

    public static bool HasStarted(Interview round, DateTime nowUtc) => round.SelectedSlot is { } slot && slot.StartAt <= nowUtc;

    public static bool IsEmployerTurn(RecruitmentStage stage) => stage is
        RecruitmentStage.WaitingReceive or RecruitmentStage.WaitingReview or RecruitmentStage.WaitingInvitation or
        RecruitmentStage.SlotsExpired or RecruitmentStage.WaitingResult or RecruitmentStage.InterviewPassed;

    public static bool IsStudentTurn(RecruitmentStage stage) => stage is RecruitmentStage.WaitingSlot or RecruitmentStage.WaitingAnswer;

    // Được mở vòng phỏng vấn mới: đang ở bước 3 và không còn vòng nào dang dở.
    public static bool CanInvite(RecruitmentStage stage) => stage is
        RecruitmentStage.WaitingInvitation or RecruitmentStage.InterviewPassed;

    // Bước mà nhà tuyển dụng được chuyển tới lúc này; null nếu bước đang mở chưa hoàn thành
    // hoặc chỉ ứng viên mới hoàn thành được (bước 4).
    public static byte? NextStepForEmployer(RecruitmentStage stage) => stage switch
    {
        RecruitmentStage.WaitingReceive => ApplicationStatusIds.Reviewing,
        RecruitmentStage.WaitingReview => ApplicationStatusIds.Interviewing,
        RecruitmentStage.InterviewPassed => ApplicationStatusIds.Offered,
        _ => null
    };

    // Vì sao chưa sang được bước kế tiếp (báo cho nhà tuyển dụng).
    public static string GetBlockedReason(RecruitmentStage stage) => stage switch
    {
        RecruitmentStage.WaitingInvitation => "Chưa có vòng phỏng vấn nào đạt. Hãy mời ứng viên phỏng vấn trước khi gửi đề nghị nhận việc.",
        RecruitmentStage.WaitingSlot => "Ứng viên chưa chọn giờ phỏng vấn, chưa thể gửi đề nghị nhận việc.",
        RecruitmentStage.SlotsExpired => "Các khung giờ phỏng vấn đã qua. Hãy gửi khung giờ mới cho ứng viên.",
        RecruitmentStage.WaitingInterview => "Buổi phỏng vấn chưa diễn ra, chưa thể gửi đề nghị nhận việc.",
        RecruitmentStage.WaitingResult => "Hãy ghi kết quả phỏng vấn trước khi gửi đề nghị nhận việc.",
        RecruitmentStage.WaitingAnswer => "Đang chờ ứng viên trả lời đề nghị. Chỉ ứng viên mới hoàn thành được bước này.",
        RecruitmentStage.Hired => "Quy trình tuyển dụng của hồ sơ đã hoàn tất.",
        RecruitmentStage.Stopped => "Hồ sơ đã dừng, không thể chuyển bước.",
        _ => "Bước hiện tại chưa hoàn thành."
    };

    // Bước đang mở; hồ sơ đã dừng thì là bước đang mở lúc dừng (theo lịch sử trạng thái).
    public static byte GetStep(byte statusId, IEnumerable<ApplicationStatusHistory> history)
    {
        if (!IsStopped(statusId)) return Math.Clamp(statusId, FirstStep, LastStep);

        byte from = history
            .Where(item => item.ToStatusId == statusId)
            .OrderByDescending(item => item.ChangedAt)
            .Select(item => item.FromStatusId)
            .FirstOrDefault() ?? FirstStep;
        return Math.Clamp(from, FirstStep, LastStep);
    }
}
