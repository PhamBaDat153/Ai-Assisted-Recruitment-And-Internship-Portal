using Source.Models.Entities;

namespace Source.Services;

/// <summary>Áp dụng lựa chọn chia sẻ thông tin liên hệ trước khi trả hồ sơ cho nhà tuyển dụng.</summary>
internal static class StudentProfilePrivacyHelper
{
    // Che số điện thoại, email trước khi đưa hồ sơ cho nhà tuyển dụng, theo lựa chọn riêng tư của sinh viên.
    public static void ApplyEmployerContactPreferences(StudentProfile profile, string? email)
    {
        if (!profile.ShowPhoneToEmployers)
        {
            profile.PhoneNumber = null;
        }

        // Chỉ tạo User tối giản khi sinh viên cho phép chia sẻ email; không đưa dữ liệu đăng nhập
        // như PasswordHash hoặc SecurityStamp vào kết quả mà nhà tuyển dụng có thể nhận được.
        profile.User = profile.ShowEmailToEmployers
            ? new User { Id = profile.UserId, Email = email }
            : null!;
    }
}
