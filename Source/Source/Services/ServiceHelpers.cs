using System.Text.RegularExpressions;

namespace Source.Services
{
    /// <summary>
    /// Các hàm phụ dùng chung cho nhiều service xử lý chuỗi.
    /// </summary>
    public static class TextHelper
    {
        // Bỏ khoảng trắng thừa; chuỗi rỗng hoặc chỉ có khoảng trắng thì trả về null (để lưu NULL vào DB).
        public static string? TrimOrNull(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            return value.Trim();
        }
    }

    /// <summary>
    /// Chuẩn hóa số điện thoại Việt Nam theo đúng định dạng DB yêu cầu: "+84" theo sau là các chữ số.
    /// </summary>
    public static class PhoneNumberHelper
    {
        // Chuẩn hóa số điện thoại bắt buộc. Báo lỗi nếu sai định dạng.
        // Ví dụ: "0912 345 678" -> "+84912345678"; "+84 912345678" -> "+84912345678".
        public static string Normalize(string phoneNumber)
        {
            // Bước 1: bỏ khoảng trắng, dấu chấm, dấu gạch ngang.
            string digits = phoneNumber.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");

            // Bước 2: đổi số bắt đầu bằng 0 sang dạng +84.
            if (digits.StartsWith("0"))
            {
                digits = "+84" + digits.Substring(1);
            }

            // Bước 3: kiểm tra: "+84" và 9-10 chữ số phía sau.
            if (!Regex.IsMatch(digits, "^\\+84[0-9]{9,10}$"))
            {
                throw new ArgumentException("Số điện thoại không hợp lệ.");
            }
            return digits;
        }

        // Giống Normalize nhưng cho phép để trống (trả về null).
        public static string? NormalizeOptional(string? phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                return null;
            }
            return Normalize(phoneNumber);
        }
    }
}
