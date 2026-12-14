using Microsoft.AspNetCore.Http;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Đọc nội dung chữ từ tệp CV (PDF hoặc DOCX) để lưu vào CVs.ParsedText cho bước AI phân tích sau.
    /// Chạy ngay trên máy chủ, không gửi tệp đi đâu.
    /// </summary>
    public interface ICvTextExtractor
    {
        // Trả về văn bản đã chuẩn hóa, hoặc null nếu tệp không có chữ đọc được
        // (ví dụ PDF chỉ gồm ảnh scan) hay tệp hỏng/bị đặt mật khẩu. Không ném lỗi.
        Task<string?> ExtractAsync(IFormFile file, string contentType, CancellationToken cancellationToken = default);
    }
}
