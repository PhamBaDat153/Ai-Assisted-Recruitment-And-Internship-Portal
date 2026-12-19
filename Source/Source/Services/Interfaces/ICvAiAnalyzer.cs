using Source.Models.AI;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Gọi mô hình AI để phân tích nội dung CV. Chỉ lo phần gọi AI; việc lưu kết quả do ICvAiAnalysisService làm.
    /// </summary>
    public interface ICvAiAnalyzer
    {
        // Tên mô hình đang dùng, ghi vào CVs.ParserModelVersion và AISuggestions.ModelVersion (tối đa 50 ký tự).
        string ModelVersion { get; }

        // Phân tích chữ trong CV. skillCatalog: tên các kỹ năng trong danh mục để AI chọn đúng tên.
        // Ném CvAiAnalysisException với thông báo tiếng Việt khi gọi AI thất bại.
        Task<CvAiAnalysis> AnalyzeAsync(string cvText, IReadOnlyCollection<string> skillCatalog, CancellationToken cancellationToken = default);
    }
}
