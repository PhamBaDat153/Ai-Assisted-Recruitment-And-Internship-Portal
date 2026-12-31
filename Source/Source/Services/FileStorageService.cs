using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Source.Services.Interfaces;
using System.Security.Cryptography;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IFileStorageService sử dụng Cloudinary.
    /// </summary>
    public class FileStorageService : IFileStorageService
    {
        public const int MaxCvSizeBytes = 5 * 1024 * 1024;   // 5 MB (khớp CK_CVs_FileSize trong SQL Server)
        public const int MaxLogoSizeBytes = 2 * 1024 * 1024; // 2 MB
        public const int MaxAvatarSizeBytes = 2 * 1024 * 1024; // 2 MB
        public const int MaxCoverSizeBytes = 5 * 1024 * 1024;  // 5 MB
        public const int MaxAdImageSizeBytes = 2 * 1024 * 1024; // 2 MB

        private const string PdfContentType = "application/pdf";
        private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        private static readonly HashSet<string> AllowedLogoExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private readonly IConfiguration _configuration;

        public FileStorageService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Tải tệp CV (PDF hoặc DOCX) lên Cloudinary.
        // Cách chạy: kiểm tra dung lượng, đuôi tệp và chữ ký nội dung -> tính SHA-256 -> tải lên Cloudinary bằng tên ngẫu nhiên.
        public async Task<FileUploadResult> UploadCvAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("Vui lòng chọn tệp CV để tải lên.");
            }

            if (file.Length > MaxCvSizeBytes)
            {
                throw new ArgumentException("Dung lượng tệp CV không được vượt quá 5 MB.");
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            string normalizedContentType = extension switch
            {
                ".pdf" => PdfContentType,
                ".docx" => DocxContentType,
                _ => throw new ArgumentException("Chỉ chấp nhận tệp CV định dạng PDF (.pdf) hoặc Word (.docx).")
            };

            if (!await HasValidCvSignatureAsync(file, extension, cancellationToken))
            {
                throw new ArgumentException("Nội dung tệp không khớp với định dạng PDF hoặc DOCX.");
            }

            // Tính mã băm SHA-256 (64 ký tự hex) khớp cột FileHashSha256 của bảng CVs.
            string sha256Hex;
            await using (Stream hashStream = file.OpenReadStream())
            {
                byte[] hashBytes = await SHA256.HashDataAsync(hashStream, cancellationToken);
                sha256Hex = Convert.ToHexString(hashBytes).ToLowerInvariant();
            }

            Cloudinary cloudinary = CreateCloudinaryClient();
            string safeOriginalName = Path.GetFileName(file.FileName);
            string publicId = $"{Guid.CreateVersion7():N}{extension}";

            await using Stream uploadStream = file.OpenReadStream();
            var uploadParams = new RawUploadParams
            {
                File = new FileDescription(safeOriginalName, uploadStream),
                Folder = "recruitment-portal/cvs",
                PublicId = publicId,
                Overwrite = false
            };

            RawUploadResult uploadResult = await cloudinary.UploadAsync(uploadParams,"raw", cancellationToken);
            if (uploadResult.Error != null)
            {
                throw new InvalidOperationException($"Tải CV lên Cloudinary thất bại: {uploadResult.Error.Message}");
            }

            string? secureUrl = uploadResult.SecureUrl?.ToString();
            if (string.IsNullOrWhiteSpace(secureUrl))
            {
                throw new InvalidOperationException("Cloudinary không trả về đường dẫn tệp CV.");
            }

            return new FileUploadResult
            {
                FileName = safeOriginalName,
                StoragePath = secureUrl,
                ContentType = normalizedContentType,
                FileSizeBytes = (int)file.Length,
                FileHashSha256 = sha256Hex
            };
        }

        // Tải logo công ty lên Cloudinary.
        public Task<string> UploadLogoAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            return UploadImageAsync(file, "recruitment-portal/logos", MaxLogoSizeBytes, "logo công ty", null, cancellationToken);
        }

        // Tải ảnh đại diện sinh viên lên Cloudinary, cắt vuông 400x400 quanh khuôn mặt.
        public Task<string> UploadAvatarAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            Transformation squareFace = new Transformation().Width(400).Height(400).Crop("fill").Gravity("face");
            return UploadImageAsync(file, "recruitment-portal/avatars", MaxAvatarSizeBytes, "ảnh đại diện", squareFace, cancellationToken);
        }

        // Tải ảnh bìa hồ sơ sinh viên lên Cloudinary, cắt ngang 1600x400 (tỷ lệ 4:1).
        public Task<string> UploadCoverAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            Transformation wideCrop = new Transformation().Width(1600).Height(400).Crop("fill").Gravity("auto");
            return UploadImageAsync(file, "recruitment-portal/covers", MaxCoverSizeBytes, "ảnh bìa", wideCrop, cancellationToken);
        }

        // Tải ảnh quảng cáo lên Cloudinary, cắt quanh tâm ảnh cho đúng tỉ lệ của vị trí hiển thị.
        public Task<string> UploadAdImageAsync(IFormFile file, int width, int height, CancellationToken cancellationToken = default)
        {
            Transformation crop = new Transformation().Width(width).Height(height).Crop("fill").Gravity("center");
            return UploadImageAsync(file, "recruitment-portal/ads", MaxAdImageSizeBytes, "ảnh quảng cáo", crop, cancellationToken);
        }

        // Dùng chung cho logo, ảnh đại diện, ảnh bìa và ảnh quảng cáo: kiểm tra định dạng, dung lượng, magic bytes rồi tải lên.
        // Cách chạy: kiểm tra dung lượng, đuôi tệp, chữ ký ảnh -> tải lên thư mục chỉ định (kèm cắt / thu nhỏ) -> trả đường dẫn https.
        private async Task<string> UploadImageAsync(
            IFormFile file,
            string folder,
            int maxSizeBytes,
            string label,
            Transformation? transformation,
            CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException($"Vui lòng chọn tệp {label} để tải lên.");
            }

            if (file.Length > maxSizeBytes)
            {
                throw new ArgumentException($"Dung lượng {label} không được vượt quá {maxSizeBytes / (1024 * 1024)} MB.");
            }

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedLogoExtensions.Contains(extension))
            {
                throw new ArgumentException($"{char.ToUpper(label[0])}{label[1..]} chỉ chấp nhận định dạng ảnh JPG, JPEG, PNG hoặc WEBP.");
            }

            if (!await HasValidImageSignatureAsync(file, extension, cancellationToken))
            {
                throw new ArgumentException("Tệp tải lên không phải là hình ảnh hợp lệ.");
            }

            Cloudinary cloudinary = CreateCloudinaryClient();
            string safeOriginalName = Path.GetFileName(file.FileName);
            string publicId = $"{Guid.CreateVersion7():N}";

            await using Stream uploadStream = file.OpenReadStream();
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(safeOriginalName, uploadStream),
                Folder = folder,
                PublicId = publicId,
                Overwrite = false
            };
            if (transformation != null)
            {
                uploadParams.Transformation = transformation;
            }

            ImageUploadResult uploadResult = await cloudinary.UploadAsync(uploadParams, cancellationToken);
            if (uploadResult.Error != null)
            {
                throw new InvalidOperationException($"Tải {label} lên Cloudinary thất bại: {uploadResult.Error.Message}");
            }

            string? secureUrl = uploadResult.SecureUrl?.ToString();
            if (string.IsNullOrWhiteSpace(secureUrl))
            {
                throw new InvalidOperationException($"Cloudinary không trả về đường dẫn {label}.");
            }

            return secureUrl;
        }

        // Xóa tệp trên Cloudinary từ SecureUrl.
        public async Task DeleteFileAsync(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
            {
                return;
            }

            if (!TryParseCloudinaryUrl(fileUrl, out string publicId, out ResourceType resourceType))
            {
                return;
            }

            Cloudinary cloudinary = CreateCloudinaryClient();
            var deletionParams = new DeletionParams(publicId)
            {
                ResourceType = resourceType
            };

            await cloudinary.DestroyAsync(deletionParams);
        }

        // ===== Các hàm phụ dùng nội bộ =====

        private Cloudinary CreateCloudinaryClient()
        {
            string? cloudName = _configuration["Cloudinary:CloudName"];
            string? apiKey = _configuration["Cloudinary:ApiKey"];
            string? apiSecret = _configuration["Cloudinary:ApiSecret"];

            if (string.IsNullOrWhiteSpace(cloudName)
                || string.IsNullOrWhiteSpace(apiKey)
                || string.IsNullOrWhiteSpace(apiSecret))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình đầy đủ Cloudinary (CloudName, ApiKey, ApiSecret) trong User Secrets hoặc appsettings.json.");
            }

            Account account = new Account(cloudName.Trim(), apiKey.Trim(), apiSecret.Trim());
            var cloudinary = new Cloudinary(account);
            cloudinary.Api.Secure = true;
            return cloudinary;
        }

        // Kiểm tra magic bytes đầu tệp CV để chống đổi đuôi tệp giả mạo.
        private static async Task<bool> HasValidCvSignatureAsync(IFormFile file, string extension, CancellationToken cancellationToken)
        {
            byte[] header = new byte[4];
            await using Stream stream = file.OpenReadStream();
            int bytesRead = await stream.ReadAsync(header.AsMemory(0, 4), cancellationToken);
            if (bytesRead < 4)
            {
                return false;
            }

            // PDF bắt đầu bằng "%PDF" (0x25 0x50 0x44 0x46)
            if (extension == ".pdf")
            {
                return header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46;
            }

            // DOCX là tệp nén ZIP bắt đầu bằng "PK\x03\x04" (0x50 0x4B 0x03 0x04)
            if (extension == ".docx")
            {
                return header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04;
            }

            return false;
        }

        // Kiểm tra magic bytes đầu tệp ảnh (JPG, PNG, WEBP).
        // Cách chạy: đọc 12 byte đầu và so với dấu hiệu của JPG, PNG, WEBP, không tin vào đuôi tệp.
        private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string extension, CancellationToken cancellationToken)
        {
            byte[] header = new byte[12];
            await using Stream stream = file.OpenReadStream();
            int bytesRead = await stream.ReadAsync(header.AsMemory(0, 12), cancellationToken);
            if (bytesRead < 4)
            {
                return false;
            }

            if (extension is ".jpg" or ".jpeg")
            {
                return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
            }

            if (extension == ".webp")
            {
                return bytesRead >= 12
                    && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                    && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
            }

            return false;
        }

        // Tách PublicId và ResourceType từ SecureUrl của Cloudinary.
        private static bool TryParseCloudinaryUrl(string fileUrl, out string publicId, out ResourceType resourceType)
        {
            publicId = string.Empty;
            resourceType = ResourceType.Image;

            if (!Uri.TryCreate(fileUrl, UriKind.Absolute, out Uri? uri)
                || !uri.Host.Contains("cloudinary.com", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            int uploadIndex = Array.IndexOf(segments, "upload");
            if (uploadIndex < 1 || uploadIndex >= segments.Length - 1)
            {
                return false;
            }

            string typeSegment = segments[uploadIndex - 1].ToLowerInvariant();
            resourceType = typeSegment == "raw" ? ResourceType.Raw : ResourceType.Image;

            int startIndex = uploadIndex + 1;
            // Bỏ qua segment phiên bản dạng "v1712345678" nếu có
            if (segments[startIndex].Length > 1
                && segments[startIndex][0] == 'v'
                && segments[startIndex].Skip(1).All(char.IsDigit))
            {
                startIndex++;
            }

            if (startIndex >= segments.Length)
            {
                return false;
            }

            string joinedPath = string.Join('/', segments.Skip(startIndex));
            // Với image trên Cloudinary, PublicId không bao gồm phần mở rộng (.png, .jpg); với raw thì giữ nguyên (.pdf, .docx)
            if (resourceType == ResourceType.Image)
            {
                string ext = Path.GetExtension(joinedPath);
                if (!string.IsNullOrEmpty(ext))
                {
                    joinedPath = joinedPath[..^ext.Length];
                }
            }

            publicId = joinedPath;
            return !string.IsNullOrWhiteSpace(publicId);
        }
    }
}