namespace Source.Models.ViewModels;

/// <summary>Tệp đã tạo xong, sẵn sàng trả về cho trình duyệt.</summary>
public sealed record ExportFile(byte[] Content, string ContentType, string FileName);

/// <summary>
/// Một ứng viên trong tệp xuất. Email / PhoneNumber chỉ có giá trị khi sinh viên cho phép chia sẻ
/// (EmailShared / PhoneShared), giống như trên trang chi tiết hồ sơ.
/// </summary>
public sealed record ExportApplicant(
    string Name, string JobTitle, bool EmailShared, string? Email, bool PhoneShared, string? PhoneNumber,
    string CvTitle, int? Score, bool IsAiScore, string Status, DateTime SubmittedAtUtc, int? Rank = null);
