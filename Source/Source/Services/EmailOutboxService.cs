using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IEmailOutboxService.
    /// </summary>
    public class EmailOutboxService : IEmailOutboxService
    {
        // Số lần thử gửi tối đa cho một email.
        private const byte MaxAttempts = 5;

        // Giới hạn an toàn để không vượt độ dài cột LastError trong DB khi lưu ex.Message.
        private const int MaxLastErrorLength = 500;

        private readonly IEmailOutboxRepository _emailRepository;

        public EmailOutboxService(IEmailOutboxRepository emailRepository)
        {
            _emailRepository = emailRepository;
        }

        // Xếp email vào hàng đợi.
        public async Task<EmailOutbox> EnqueueAsync(string toEmail, string subject, string? bodyHtml, string templateCode, Guid? userId)
        {
            // Bước 1: địa chỉ nhận không được trống.
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                throw new ArgumentException("Địa chỉ email người nhận không được để trống.");
            }

            // Bước 2: tạo email ở trạng thái "Đang chờ gửi", chưa thử lần nào.
            EmailOutbox newEmail = new EmailOutbox();
            newEmail.UserId = userId;
            newEmail.ToEmail = toEmail.Trim();
            newEmail.Subject = (subject ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
            newEmail.BodyHtml = bodyHtml;
            newEmail.TemplateCode = string.IsNullOrWhiteSpace(templateCode) ? "general" : templateCode.Trim();
            newEmail.Status = EmailStatuses.Queued;
            newEmail.Attempts = 0;

            // Bước 3: lưu.
            await _emailRepository.AddAsync(newEmail);
            await _emailRepository.SaveChangesAsync();
            return newEmail;
        }

        // Lấy các email cần gửi.
        public async Task<List<EmailOutbox>> GetQueuedAsync(int take)
        {
            List<EmailOutbox> emails = await _emailRepository.GetQueuedAsync(MaxAttempts, take);
            return emails;
        }

        // Ghi nhận gửi thành công.
        public async Task MarkSentAsync(Guid emailId)
        {
            EmailOutbox email = await GetEmailOrThrowAsync(emailId);

            email.Status = EmailStatuses.Sent;
            if (email.Attempts < byte.MaxValue)
            {
                email.Attempts++;
            }
            email.SentAt = DateTime.UtcNow;
            email.LastError = null;
            await _emailRepository.SaveChangesAsync();
        }

        // Ghi nhận gửi thất bại.
        public async Task MarkFailedAsync(Guid emailId, string errorMessage)
        {
            // Bước 1: tăng số lần thử và ghi lỗi (cắt độ dài an toàn).
            EmailOutbox email = await GetEmailOrThrowAsync(emailId);
            if (email.Attempts < byte.MaxValue)
            {
                email.Attempts++;
            }

            string safeError = string.IsNullOrWhiteSpace(errorMessage)
                ? "Gửi email thất bại (không rõ lỗi)."
                : errorMessage.Trim();
            email.LastError = safeError.Length > MaxLastErrorLength
                ? safeError[..MaxLastErrorLength]
                : safeError;

            // Bước 2: đã thử đủ số lần tối đa thì dừng hẳn; nếu chưa thì vẫn để "Đang chờ" để lần sau thử lại.
            if (email.Attempts >= MaxAttempts)
            {
                email.Status = EmailStatuses.Failed;
            }

            await _emailRepository.SaveChangesAsync();
        }

        // Hàm phụ: tìm email; báo lỗi nếu không có.
        private async Task<EmailOutbox> GetEmailOrThrowAsync(Guid emailId)
        {
            EmailOutbox? email = await _emailRepository.GetByIdAsync(emailId);
            if (email == null)
            {
                throw new KeyNotFoundException("Không tìm thấy email.");
            }
            return email;
        }
    }
}