using System.Net;                       // NetworkCredential
using System.Net.Mail;                  // SmtpClient, MailMessage, MailAddress
using System.Text;                      // Encoding.UTF8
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
    // Lưu ý: System.Net.Mail.SmtpClient dùng STARTTLS (cổng 587), không hỗ trợ SSL ngầm ở cổng 465.
    // Chưa cấu hình thì không gửi gì, email vẫn nằm trong hàng đợi (link vẫn được ghi ra log để test).
    public class EmailOutboxSender(
        IServiceScopeFactory scopeFactory,          // tạo scope riêng vì IEmailOutboxService là Scoped
        IConfiguration config,
        ILogger<EmailOutboxSender> logger) : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);   // chu kỳ quét hàng đợi
        private const int BatchSize = 20;                                       // số email mỗi lần quét
        private const int SmtpTimeoutMs = 15_000;                               // tránh 1 email treo làm kẹt cả lô

        // Vòng lặp chạy nền suốt thời gian web hoạt động. Mỗi chu kỳ: đọc cấu hình SMTP -> gửi một lô email -> chờ lượt sau.
        // Lỗi của một lượt chỉ ghi log, không làm dừng vòng lặp.
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var warnedMissingConfig = false;

            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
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
                        continue;
                    }

                    if (warnedMissingConfig)
                    {
                        logger.LogInformation("Đã có cấu hình SMTP — bắt đầu gửi email trong hàng đợi.");
                        warnedMissingConfig = false;
                    }

                    await SendBatchAsync(host.Trim(), user.Trim(), password, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;   // app đang tắt
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Lỗi khi xử lý hàng đợi email");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
        }

        // Gửi một lô email đang chờ. Mỗi email gửi xong được đánh dấu Sent, lỗi thì đánh dấu để thử lại.
        // Lỗi kết nối SMTP thì dừng cả lô, lỗi riêng một địa chỉ thì bỏ qua và gửi tiếp.
        private async Task SendBatchAsync(string host, string user, string password, CancellationToken ct)
        {
            using var scope = scopeFactory.CreateScope();
            var outbox = scope.ServiceProvider.GetRequiredService<IEmailOutboxService>();

            var queued = await outbox.GetQueuedAsync(BatchSize);
            if (queued.Count == 0) return;

            var fromRaw = string.IsNullOrWhiteSpace(config["Smtp:From"]) ? user : config["Smtp:From"]!.Trim();
            if (!MailAddress.TryCreate(fromRaw, out _))
            {
                logger.LogError("Cấu hình Smtp:From/Smtp:User ({From}) không phải địa chỉ email hợp lệ — bỏ qua lượt gửi.", fromRaw);
                return;
            }

            var port = int.TryParse(config["Smtp:Port"], out var parsedPort) && parsedPort is > 0 and <= 65535
                ? parsedPort
                : 587;

            var fromAddress = new MailAddress(fromRaw, "UEF Network", Encoding.UTF8);

            using var smtp = new SmtpClient(host, port)
            {
                EnableSsl = true,                                                   // STARTTLS
                Timeout = SmtpTimeoutMs,
                Credentials = new NetworkCredential(user, password.Replace(" ", ""))
            };

            foreach (var email in queued)
            {
                ct.ThrowIfCancellationRequested();

                var toRaw = (email.ToEmail ?? string.Empty).Trim();
                if (!MailAddress.TryCreate(toRaw, out var toAddress))
                {
                    await outbox.MarkFailedAsync(email.Id, $"Địa chỉ email người nhận không hợp lệ: {toRaw}");
                    continue;
                }

                var safeSubject = (email.Subject ?? string.Empty)
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Trim();

                try
                {
                    using var message = new MailMessage(fromAddress, toAddress)
                    {
                        Subject = safeSubject,
                        SubjectEncoding = Encoding.UTF8,
                        Body = email.BodyHtml ?? string.Empty,
                        BodyEncoding = Encoding.UTF8,
                        IsBodyHtml = true
                    };

                    using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    sendCts.CancelAfter(TimeSpan.FromMilliseconds(SmtpTimeoutMs));

                    await smtp.SendMailAsync(message, sendCts.Token);
                    await outbox.MarkSentAsync(email.Id);                           // Status = Sent
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    logger.LogError("Gửi email {EmailId} tới {To} quá thời gian chờ ({TimeoutMs}ms).", email.Id, toRaw, SmtpTimeoutMs);
                    await outbox.MarkFailedAsync(email.Id, $"Quá thời gian chờ phản hồi từ máy chủ SMTP ({SmtpTimeoutMs / 1000} giây).");
                    break;
                }
                catch (SmtpFailedRecipientException ex)
                {
                    // Lỗi riêng địa chỉ nhận -> ghi nhận và tiếp tục gửi các email khác trong lô.
                    logger.LogError(ex, "Địa chỉ nhận email {EmailId} ({To}) bị từ chối.", email.Id, toRaw);
                    await outbox.MarkFailedAsync(email.Id, ex.Message);
                }
                catch (SmtpException ex)
                {
                    // Lỗi kết nối/xác thực SMTP -> dừng lô này để không đốt lượt thử của các email còn lại.
                    logger.LogError(ex, "Lỗi SMTP khi gửi email {EmailId} tới {To}.", email.Id, toRaw);
                    await outbox.MarkFailedAsync(email.Id, ex.Message);
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Gửi email {EmailId} tới {To} thất bại.", email.Id, toRaw);
                    await outbox.MarkFailedAsync(email.Id, ex.Message);
                }
            }
        }
    }
}