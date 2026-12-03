using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ hàng đợi email: các chức năng khác chỉ "xếp hàng" email ở đây,
    /// một tác vụ chạy nền sẽ lấy email ra gửi và ghi nhận thành công / thất bại (có thử lại).
    /// </summary>
    public interface IEmailOutboxService
    {
        // Xếp một email vào hàng đợi.
        Task<EmailOutbox> EnqueueAsync(string toEmail, string subject, string? bodyHtml, string templateCode, Guid? userId);

        // Lấy các email cần gửi (cho tác vụ chạy nền).
        Task<List<EmailOutbox>> GetQueuedAsync(int take);

        // Ghi nhận gửi thành công.
        Task MarkSentAsync(Guid emailId);

        // Ghi nhận gửi thất bại. Quá số lần thử tối đa thì chuyển sang "Thất bại", không thử nữa.
        Task MarkFailedAsync(Guid emailId, string errorMessage);
    }
}
