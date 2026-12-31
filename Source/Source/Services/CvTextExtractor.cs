using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Http;
using Source.Services.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using Word = DocumentFormat.OpenXml.Wordprocessing;

namespace Source.Services
{
    /// <summary>
    /// Trích xuất chữ từ CV: PDF dùng PdfPig, DOCX dùng Open XML SDK.
    /// </summary>
    public partial class CvTextExtractor(ILogger<CvTextExtractor> logger) : ICvTextExtractor
    {
        private const string PdfContentType = "application/pdf";
        private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        // CV thật hiếm khi quá vài nghìn ký tự; chặn trên để không lưu văn bản rác khổng lồ
        private const int MaxTextLength = 100_000;

        // Chặn tệp DOCX "bom nén": tệp 5 MB có thể giải nén ra rất lớn
        private const long MaxDocxPartCharacters = 20_000_000;

        // PDF dưới ngưỡng này coi như không có lớp chữ (thường là ảnh scan)
        private const int MinUsefulCharacters = 20;

        // Đọc chữ từ tệp PDF / DOCX. Trả null nếu là ảnh scan hoặc đọc lỗi, để việc tải CV vẫn thành công.
        public async Task<string?> ExtractAsync(IFormFile file, string contentType, CancellationToken cancellationToken = default)
        {
            try
            {
                // Chép vào bộ nhớ: cả hai thư viện cần stream tua lại được; tệp đã được giới hạn 5 MB
                using var buffer = new MemoryStream();
                await using (Stream source = file.OpenReadStream())
                {
                    await source.CopyToAsync(buffer, cancellationToken);
                }
                buffer.Position = 0;

                string raw = contentType switch
                {
                    PdfContentType => ExtractPdf(buffer, cancellationToken),
                    DocxContentType => ExtractDocx(buffer),
                    _ => string.Empty
                };

                string text = Normalize(raw);
                if (text.Count(char.IsLetterOrDigit) < MinUsefulCharacters)
                {
                    logger.LogInformation("CV {FileName} không có lớp chữ đọc được (có thể là ảnh scan)", file.FileName);
                    return null;
                }

                return text.Length > MaxTextLength ? text[..MaxTextLength] : text;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Không đọc được chữ thì vẫn cho lưu CV; chỉ ghi log
                logger.LogWarning(ex, "Không trích xuất được chữ từ CV {FileName}", file.FileName);
                return null;
            }
        }

        // Đọc chữ lần lượt từng trang PDF.
        private static string ExtractPdf(Stream stream, CancellationToken cancellationToken)
        {
            var text = new StringBuilder();
            using PdfDocument document = PdfDocument.Open(stream);
            foreach (var page in document.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                // ContentOrderTextExtractor giữ thứ tự đọc và xuống dòng tốt hơn page.Text (CV hay chia cột)
                text.AppendLine(ContentOrderTextExtractor.GetText(page));
                text.AppendLine();
            }
            return text.ToString();
        }

        // Đọc chữ lần lượt từng đoạn văn của tệp Word.
        private static string ExtractDocx(Stream stream)
        {
            var settings = new OpenSettings { MaxCharactersInPart = MaxDocxPartCharacters };
            using WordprocessingDocument document = WordprocessingDocument.Open(stream, false, settings);
            Word.Body? body = document.MainDocumentPart?.Document?.Body;
            if (body is null)
            {
                return string.Empty;
            }

            var text = new StringBuilder();
            // Mỗi đoạn văn (kể cả trong bảng, text box) một dòng; giữ dấu tab và ngắt dòng mềm.
            // Text box có bản dự phòng (mc:Fallback) chép lại cùng nội dung: bỏ qua để không lặp chữ.
            foreach (Word.Paragraph paragraph in body.Descendants<Word.Paragraph>())
            {
                if (paragraph.Ancestors<AlternateContentFallback>().Any())
                {
                    continue;
                }

                foreach (var element in paragraph.Descendants())
                {
                    // Chữ của đoạn văn lồng bên trong (text box) được đọc khi tới chính đoạn đó
                    if (element.Ancestors<Word.Paragraph>().FirstOrDefault() != paragraph)
                    {
                        continue;
                    }

                    switch (element)
                    {
                        case Word.Text t:
                            text.Append(t.Text);
                            break;
                        case Word.TabChar:
                            text.Append('\t');
                            break;
                        case Word.Break:
                        case Word.CarriageReturn:
                            text.Append('\n');
                            break;
                    }
                }
                text.Append('\n');
            }
            return text.ToString();
        }

        // Gộp khoảng trắng thừa, bỏ ký tự điều khiển, tối đa một dòng trống liên tiếp
        private static string Normalize(string raw)
        {
            string text = raw.Replace("\r\n", "\n").Replace('\r', '\n').Normalize(NormalizationForm.FormC);
            text = ControlChars().Replace(text, string.Empty);
            text = InlineSpaces().Replace(text, " ");
            text = string.Join('\n', text.Split('\n').Select(line => line.Trim()));
            text = BlankLines().Replace(text, "\n\n");
            return text.Trim();
        }

        // Biểu thức tìm ký tự điều khiển không hiển thị.
        [GeneratedRegex(@"[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]")]
        private static partial Regex ControlChars();

        // Biểu thức tìm nhiều khoảng trắng liền nhau trên một dòng.
        [GeneratedRegex(@"[ \t ]+")]
        private static partial Regex InlineSpaces();

        // Biểu thức tìm từ ba lần xuống dòng liên tiếp.
        [GeneratedRegex(@"\n{3,}")]
        private static partial Regex BlankLines();
    }
}
