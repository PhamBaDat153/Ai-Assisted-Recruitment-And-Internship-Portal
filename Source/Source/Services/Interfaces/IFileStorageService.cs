using Microsoft.AspNetCore.Http;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Kết quả trả về sau khi tải tệp lên Cloudinary thành công.
    /// Các thuộc tính khớp trực tiếp với các cột của entity CV và Company.
    /// </summary>
    public class FileUploadResult
    {
        public string FileName { get; set; } = null!;
        public string StoragePath { get; set; } = null!;
        public string ContentType { get; set; } = null!;
        public int FileSizeBytes { get; set; }
        public string FileHashSha256 { get; set; } = null!;
    }

    /// <summary>
    /// Dịch vụ lưu trữ tệp tin (CV, logo công ty) trên Cloudinary.
    /// </summary>
    public interface IFileStorageService
    {
        // Kiểm tra định dạng (PDF/DOCX), dung lượng (<= 5 MB), tính SHA-256 và tải CV lên Cloudinary.
        Task<FileUploadResult> UploadCvAsync(IFormFile file, CancellationToken cancellationToken = default);

        // Kiểm tra định dạng ảnh (JPG/PNG/WEBP), dung lượng (<= 2 MB) và tải logo công ty lên Cloudinary.
        Task<string> UploadLogoAsync(IFormFile file, CancellationToken cancellationToken = default);

        // Xóa tệp trên Cloudinary dựa theo SecureUrl đã lưu trong DB (bỏ qua nếu URL không hợp lệ).
        Task DeleteFileAsync(string? fileUrl);
    }
}