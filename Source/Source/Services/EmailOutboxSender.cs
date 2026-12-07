using System.Net;                       // NetworkCredential
using System.Net.Mail;                  // SmtpClient, MailMessage
using Source.Services.Interfaces;       // IEmailOutboxService

namespace Source.Services
{
    // Tác vụ chạy nền: cứ 30 giây lấy email đang chờ trong bảng EmailOutbox và gửi qua SMTP.
    // Cấu hình SMTP lưu trong User Secrets, ví dụ:
    //   dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
    //   dotnet user-secrets set "Smtp:Port" "587"
    //   dotnet user-secrets set "Smtp:User" "ten-ban@gmail.com"
    //   dotnet user-secrets set "Smtp:Password" "<app password 16 ký tự>"
    //   dotnet user-secrets set "Smtp:From" "ten-ban@gmail.com"
    // Chưa cấu hình thì không gửi gì, email vẫn nằm trong hàng đợi (link vẫn được ghi ra log để test).
    // Cấu hình được đọc lại mỗi lượt: thêm User Secrets khi app đang chạy thì lượt sau gửi luôn, không cần khởi động lại
    // (User Secrets / appsettings tự nạp lại khi file thay đổi).
    public class EmailOutboxSender(
        IServiceScopeFactory scopeFactory,          // tạo scope riêng vì IEmailOutboxService là Scoped
        IConfiguration config,
        ILogger<EmailOutboxSender> logger) : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);   // chu kỳ quét hàng đợi
        private const int BatchSize = 20;                                       // số email mỗi lần quét

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Chỉ cảnh báo một lần khi thiếu cấu hình, tránh ghi log lặp lại mỗi 30 giây.
            var warnedMissingConfig = false;

            // PeriodicTimer: chờ đúng chu kỳ, dừng gọn khi app tắt (stoppingToken bị hủy).
            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
                    // Đọc lại mỗi lượt để nhận cấu hình mới thêm vào khi app đang chạy.
                    var host = config["Smtp:Host"];
                    var user = config["Smtp:User"];
                    var password = config["Smtp:Password"];
                    if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
                    {
                        if (!warnedMissingConfig)
                        {
                            logger.LogWarning("Chưa cấu hình đủ Smtp:Host / Smtp:User / Smtp:Password — email nằm chờ trong hàng đợi, chưa gửi.");
                            warnedMissingConfig = true;
                        }
                        continue;   // chờ lượt sau
                    }
                    if (warnedMissingConfig)
                    {
                        logger.LogInformation("Đã có cấu hình SMTP — bắt đầu gửi email trong hàng đợi.");
                        warnedMissingConfig = false;
                    }

                    await SendBatchAsync(host, user, password, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;   // app đang tắt
                }
                catch (Exception ex)
                {
                    // Lỗi cả lượt (vd. mất kết nối DB) -> ghi log, lượt sau thử lại; không để tác vụ nền chết.
                    logger.LogError(ex, "Lỗi khi xử lý hàng đợi email");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
        }

        private async Task SendBatchAsync(string host, string user, string password, CancellationToken ct)
        {
            // Mỗi lượt một scope mới -> một DbContext mới, không giữ DbContext sống mãi.
            using var scope = scopeFactory.CreateScope();
            var outbox = scope.ServiceProvider.GetRequiredService<IEmailOutboxService>();

            var queued = await outbox.GetQueuedAsync(BatchSize);
            if (queued.Count == 0) return;

            using var smtp = new SmtpClient(host, int.TryParse(config["Smtp:Port"], out var port) ? port : 587)
            {
                EnableSsl = true,                                                   // STARTTLS
                // App Password của Gmail hiển thị dạng "abcd efgh ijkl mnop" -> bỏ khoảng trắng khi lỡ dán nguyên.
                Credentials = new NetworkCredential(user, password.Replace(" ", ""))
            };
            // Gmail chỉ cho gửi từ chính địa chỉ đăng nhập (hoặc alias đã xác minh); trống thì dùng Smtp:User.
            var from = string.IsNullOrWhiteSpace(config["Smtp:From"]) ? user : config["Smtp:From"]!;

            foreach (var email in queued)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var message = new MailMessage(from, email.ToEmail, email.Subject, email.BodyHtml ?? "")
                    {
                        IsBodyHtml = true
                    };
                    await smtp.SendMailAsync(message, ct);
                    await outbox.MarkSentAsync(email.Id);                           // Status = Sent
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Lỗi một email không chặn các email còn lại; service tự tăng số lần thử.
                    logger.LogError(ex, "Gửi email {EmailId} tới {To} thất bại", email.Id, email.ToEmail);
                    await outbox.MarkFailedAsync(email.Id, ex.Message);
                }
            }
        }
    }
}
