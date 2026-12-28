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

        // Kiểm tra định dạng ảnh (JPG/PNG/WEBP), dung lượng (<= 2 MB) và tải ảnh đại diện sinh viên lên Cloudinary (cắt vuông 400x400).
        Task<string> UploadAvatarAsync(IFormFile file, CancellationToken cancellationToken = default);

        // Kiểm tra định dạng ảnh (JPG/PNG/WEBP), dung lượng (<= 5 MB) và tải ảnh bìa hồ sơ lên Cloudinary (cắt 1600x400).
        Task<string> UploadCoverAsync(IFormFile file, CancellationToken cancellationToken = default);

        // Kiểm tra định dạng ảnh (JPG/PNG/WEBP), dung lượng (<= 2 MB), cắt đúng kích thước và tải ảnh quảng cáo lên Cloudinary.
        Task<string> UploadAdImageAsync(IFormFile file, int width, int height, CancellationToken cancellationToken = default);

        // Xóa tệp trên Cloudinary dựa theo SecureUrl đã lưu trong DB (bỏ qua nếu URL không hợp lệ).
        Task DeleteFileAsync(string? fileUrl);
    }
}