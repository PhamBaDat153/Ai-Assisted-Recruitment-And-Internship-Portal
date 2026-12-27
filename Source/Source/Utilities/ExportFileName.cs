using System.Globalization;
using System.Text;

namespace Source.Utilities;

/// <summary>Tạo tên tệp xuất không dấu, an toàn trên mọi hệ điều hành. Ví dụ: ung-vien-lap-trinh-vien_20261227.xlsx</summary>
public static class ExportFileName
{
    private const int MaxNameLength = 60;

    public static string Create(string name, string extension)
    {
        var builder = new StringBuilder();
        foreach (char character in name.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;

            if (char.IsAsciiLetterOrDigit(character)) builder.Append(char.ToLowerInvariant(character));
            else if (builder.Length > 0 && builder[^1] != '-') builder.Append('-');
        }

        string slug = builder.ToString();
        if (slug.Length > MaxNameLength) slug = slug[..MaxNameLength];
        slug = slug.Trim('-');

        return $"{(slug.Length == 0 ? "bao-cao" : slug)}_{VietnamTime.FromUtc(DateTime.UtcNow):yyyyMMdd}.{extension}";
    }
}
