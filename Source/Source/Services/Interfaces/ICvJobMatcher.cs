using Source.Models.AI;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Gọi AI để đánh giá mức độ phù hợp giữa một CV và một tin tuyển dụng. Chỉ lo phần gọi AI.
    /// </summary>
    public interface ICvJobMatcher
    {
        // Tên mô hình, ghi vào MatchingResults.ModelVersion (tối đa 50 ký tự).
        string ModelVersion { get; }

        // Ném CvAiAnalysisException với thông báo tiếng Việt khi gọi AI thất bại.
        Task<CvJobMatchResult> MatchAsync(CvJobMatchInput input, CancellationToken cancellationToken = default);
    }
}
