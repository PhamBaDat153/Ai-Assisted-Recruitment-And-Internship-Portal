using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Dò kỹ năng trong nội dung chữ của CV bằng từ điển kỹ năng (bảng Skills), không gọi AI.
    /// Kết quả có cùng dạng với kết quả AI (CVParsedSkill: kỹ năng, độ tin cậy, đoạn trích dẫn)
    /// nên sau này có thể thay bằng AI mà không phải sửa bộ lọc việc làm.
    /// </summary>
    public interface ICvSkillExtractor
    {
        // Phiên bản bộ dò, ghi vào CVs.ParserModelVersion.
        string ModelVersion { get; }

        // Trả về các kỹ năng tìm thấy (chưa gán CVId), độ tin cậy cao nhất trước. Văn bản trống -> danh sách rỗng.
        Task<List<CVParsedSkill>> ExtractAsync(string? cvText);
    }
}
