using Source.Models.Entities;

namespace Source.Services
{
    /// <summary>
    /// Trạng thái của một CV so với mức phù hợp AI tối thiểu mà tin yêu cầu.
    /// </summary>
    public enum CvApplyGateStatus
    {
        NotRequired,    // Tin không đặt ngưỡng
        NotEvaluated,   // Chưa có kết quả AI cho cặp CV - tin
        Stale,          // Tin hoặc CV đã thay đổi sau lần đánh giá
        BelowMinimum,   // Điểm thấp hơn ngưỡng
        Passed          // Đủ điểm để ứng tuyển
    }

    public sealed record CvApplyGate(CvApplyGateStatus Status, int? Score, byte? MinScore)
    {
        public bool CanApply => Status is CvApplyGateStatus.NotRequired or CvApplyGateStatus.Passed;
    }

    /// <summary>
    /// Luật dùng chung cho kết quả AI so sánh CV với tin: khi nào kết quả còn hiệu lực
    /// và CV có đủ mức phù hợp tối thiểu nhà tuyển dụng đặt hay không.
    /// </summary>
    public static class CvJobMatchRules
    {
        // Chỉ kết quả do AI (Gemini) chấm mới được tính cho ngưỡng; kết quả của thuật toán khác thì không.
        public static bool IsAiResult(MatchingResult result) =>
            result.ModelVersion.StartsWith(GeminiJsonClient.ModelVersionPrefix, StringComparison.Ordinal);

        // Tin được sửa hoặc CV được phân tích lại sau lần đánh giá thì kết quả cũ không còn đúng.
        public static bool IsStale(MatchingResult result, JobPosting posting, CV cv) =>
            (posting.UpdatedAt ?? posting.CreatedAt) > result.ComputedAt
            || (cv.ParsedAt.HasValue && cv.ParsedAt.Value > result.ComputedAt);

        // CV có được nộp vào tin theo điểm AI không. Thứ tự kiểm tra:
        // tin không đặt ngưỡng -> chưa được AI chấm -> kết quả đã cũ -> so điểm với ngưỡng.
        public static CvApplyGate Evaluate(JobPosting posting, CV cv, MatchingResult? latest)
        {
            if (posting.MinAiMatchScore is not byte minScore)
            {
                return new CvApplyGate(CvApplyGateStatus.NotRequired, null, null);
            }

            if (latest == null || !IsAiResult(latest))
            {
                return new CvApplyGate(CvApplyGateStatus.NotEvaluated, null, minScore);
            }

            int score = (int)Math.Round(latest.Score, MidpointRounding.AwayFromZero);
            if (IsStale(latest, posting, cv))
            {
                return new CvApplyGate(CvApplyGateStatus.Stale, score, minScore);
            }

            return latest.Score >= minScore
                ? new CvApplyGate(CvApplyGateStatus.Passed, score, minScore)
                : new CvApplyGate(CvApplyGateStatus.BelowMinimum, score, minScore);
        }
    }
}
