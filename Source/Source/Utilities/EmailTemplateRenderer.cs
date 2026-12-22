using System.Net;
using Source.Constants;
using Source.Models.Entities;

namespace Source.Utilities
{
    public sealed record RenderedEmail(string Subject, string BodyHtml, string TemplateCode);

    /// <summary>
    /// Dựng nội dung email HTML responsive cho các sự kiện tuyển dụng, phỏng vấn và tin nhắn.
    /// Mọi dữ liệu động đều được HtmlEncode trước khi ghép vào HTML.
    /// </summary>
    public static class EmailTemplateRenderer
    {
        public static RenderedEmail RenderNotificationEmail(Notification notification, string? baseUrl)
        {
            EmailVisualMeta meta = GetVisualMeta(notification.Type);

            DateTime createdAtUtc = DateTime.SpecifyKind(
                notification.CreatedAt == default ? DateTime.UtcNow : notification.CreatedAt,
                DateTimeKind.Utc);
            string sentAtDisplay = VietnamTime.FromUtc(createdAtUtc).ToString("dd/MM/yyyy HH:mm");

            string rawTitle = string.IsNullOrWhiteSpace(notification.Title)
                ? meta.CategoryLabel
                : notification.Title.Trim();
            string subject = $"[UEF Network] {SanitizeSubjectLine(rawTitle)}";

            string encodedCategory = WebUtility.HtmlEncode(meta.CategoryLabel);
            string encodedTitle = WebUtility.HtmlEncode(rawTitle);
            string encodedBody = EncodeMultilineText(notification.Body);
            string encodedSentAt = WebUtility.HtmlEncode(sentAtDisplay);

            string? absoluteActionUrl = BuildSafeAbsoluteUrl(baseUrl, notification.LinkUrl);
            string ctaBlock = string.IsNullOrEmpty(absoluteActionUrl)
                ? """
                  <p style="margin:20px 0 0;font-size:13px;line-height:1.6;color:#64748b;">
                      Vui lòng đăng nhập vào hệ thống <strong>UEF Network</strong> để xem chi tiết.
                  </p>
                  """
                : $"""
                  <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:24px 0 0;">
                      <tr>
                          <td align="center" bgcolor="{meta.AccentHex}" style="border-radius:8px;">
                              <a href="{WebUtility.HtmlEncode(absoluteActionUrl)}"
                                 target="_blank"
                                 rel="noopener noreferrer"
                                 style="display:inline-block;padding:12px 22px;font-size:14px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:8px;">
                                  {WebUtility.HtmlEncode(meta.ActionText)}
                              </a>
                          </td>
                      </tr>
                  </table>
                  <p style="margin:14px 0 0;font-size:12px;line-height:1.5;color:#64748b;word-break:break-all;">
                      Nếu nút phía trên không hoạt động, hãy mở liên kết sau:
                      <a href="{WebUtility.HtmlEncode(absoluteActionUrl)}" style="color:#1F6AA2;">{WebUtility.HtmlEncode(absoluteActionUrl)}</a>
                  </p>
                  """;

            string bodyHtml = $"""
                <!DOCTYPE html>
                <html lang="vi">
                <head>
                    <meta charset="utf-8" />
                    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                    <title>{encodedTitle}</title>
                </head>
                <body style="margin:0;padding:0;background-color:#f1f5f9;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Arial,sans-serif;color:#1e293b;">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f1f5f9;padding:24px 12px;">
                        <tr>
                            <td align="center">
                                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:600px;background-color:#ffffff;border-radius:12px;overflow:hidden;border:1px solid #e2e8f0;">
                                    <tr>
                                        <td style="background-color:#1F6AA2;padding:20px 28px;">
                                            <div style="font-size:18px;font-weight:700;color:#ffffff;letter-spacing:0.2px;">UEF Network</div>
                                            <div style="font-size:12px;color:#dbeafe;margin-top:4px;">Cổng tuyển dụng &amp; thực tập</div>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding:28px;">
                                            <div style="display:inline-block;padding:4px 10px;border-radius:999px;background-color:{meta.BadgeBgHex};color:{meta.AccentHex};font-size:12px;font-weight:600;margin-bottom:14px;">
                                                {encodedCategory}
                                            </div>
                                            <h1 style="margin:0 0 12px;font-size:20px;line-height:1.4;color:#0f172a;">
                                                {encodedTitle}
                                            </h1>
                                            <div style="font-size:15px;line-height:1.65;color:#334155;">
                                                {encodedBody}
                                            </div>
                                            {ctaBlock}
                                            <p style="margin:24px 0 0;padding-top:16px;border-top:1px solid #e2e8f0;font-size:12px;color:#64748b;">
                                                Thời gian ghi nhận: {encodedSentAt} (GMT+7)
                                            </p>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="background-color:#f8fafc;padding:16px 28px;border-top:1px solid #e2e8f0;font-size:12px;line-height:1.5;color:#64748b;">
                                            Đây là email thông báo tự động từ hệ thống <strong>UEF Network</strong>. Vui lòng không trả lời trực tiếp email này.
                                        </td>
                                    </tr>
                                </table>
                            </td>
                        </tr>
                    </table>
                </body>
                </html>
                """;

            string templateCode = string.IsNullOrWhiteSpace(notification.Type)
                ? NotificationTypes.System
                : notification.Type.Trim();

            return new RenderedEmail(subject, bodyHtml, templateCode);
        }

        private static string SanitizeSubjectLine(string text)
        {
            return text.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string EncodeMultilineText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string normalized = text.Trim().Replace("\r\n", "\n").Replace("\r", "\n");
            return WebUtility.HtmlEncode(normalized).Replace("\n", "<br />");
        }

        private static string? BuildSafeAbsoluteUrl(string? baseUrl, string? linkUrl)
        {
            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(linkUrl))
            {
                return null;
            }

            string trimmedLink = linkUrl.Trim();
            if (!trimmedLink.StartsWith('/')
                || trimmedLink.StartsWith("//", StringComparison.Ordinal)
                || trimmedLink.StartsWith("/\\", StringComparison.Ordinal))
            {
                return null;
            }

            string trimmedBase = baseUrl.Trim().TrimEnd('/');
            if (!Uri.TryCreate(trimmedBase, UriKind.Absolute, out Uri? baseUri)
                || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            return $"{trimmedBase}{trimmedLink}";
        }

        private static EmailVisualMeta GetVisualMeta(string? type)
        {
            return type switch
            {
                NotificationTypes.ApplicationSubmitted => new("Hồ sơ ứng tuyển mới", "Xem hồ sơ ứng tuyển", "#1F6AA2", "#e0f2fe"),
                NotificationTypes.ApplicationStatusChanged => new("Cập nhật trạng thái đơn", "Xem chi tiết đơn", "#0284C7", "#e0f2fe"),
                NotificationTypes.InterviewSlotsOffered => new("Lời mời phỏng vấn", "Chọn khung giờ phỏng vấn", "#15803D", "#dcfce7"),
                NotificationTypes.InterviewScheduled => new("Đã chốt lịch phỏng vấn", "Xem lịch phỏng vấn", "#15803D", "#dcfce7"),
                NotificationTypes.InterviewRescheduled => new("Thay đổi lịch phỏng vấn", "Xem lịch phỏng vấn mới", "#B45309", "#fef3c7"),
                NotificationTypes.InterviewCancelled => new("Hủy lịch phỏng vấn", "Xem chi tiết", "#DC2626", "#fee2e2"),
                NotificationTypes.InterviewCompleted => new("Kết quả phỏng vấn", "Xem kết quả chi tiết", "#475569", "#f1f5f9"),
                NotificationTypes.InterviewNoShow => new("Thông báo phỏng vấn", "Xem chi tiết", "#DC2626", "#fee2e2"),
                NotificationTypes.NewMessage => new("Tin nhắn mới", "Mở cuộc trò chuyện", "#1F6AA2", "#e0f2fe"),
                _ => new("Thông báo từ UEF Network", "Mở UEF Network", "#1F6AA2", "#e0f2fe")
            };
        }

        private readonly record struct EmailVisualMeta(
            string CategoryLabel,
            string ActionText,
            string AccentHex,
            string BadgeBgHex);
    }
}