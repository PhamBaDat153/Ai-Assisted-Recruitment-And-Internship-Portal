using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IMessageService.
    /// </summary>
    public class MessageService : IMessageService
    {
        private readonly IMessageRepository _messageRepository;
        private readonly IApplicationRepository _applicationRepository;
        private readonly IEmployerProfileRepository _employerProfileRepository;
        private readonly ICompanyRecruiterRepository _recruiterRepository;

        public MessageService(
            IMessageRepository messageRepository,
            IApplicationRepository applicationRepository,
            IEmployerProfileRepository employerProfileRepository,
            ICompanyRecruiterRepository recruiterRepository)
        {
            _messageRepository = messageRepository;
            _applicationRepository = applicationRepository;
            _employerProfileRepository = employerProfileRepository;
            _recruiterRepository = recruiterRepository;
        }

        // Lấy cuộc trò chuyện.
        public async Task<List<Message>> GetConversationAsync(Guid applicationId, Guid viewerUserId)
        {
            await EnsureParticipantAsync(applicationId, viewerUserId);

            List<Message> messages = await _messageRepository.GetByApplicationAsync(applicationId);
            return messages;
        }

        // Gửi tin nhắn.
        public async Task<Message> SendAsync(Guid applicationId, Guid senderUserId, string body, string? attachmentUrl)
        {
            // Bước 1: nội dung không được trống.
            if (string.IsNullOrWhiteSpace(body))
            {
                throw new ArgumentException("Nội dung tin nhắn không được để trống.");
            }

            // Bước 2: người gửi phải là một bên trong hồ sơ.
            await EnsureParticipantAsync(applicationId, senderUserId);

            // Bước 3: tạo và lưu tin nhắn. SentAt do DB tự gán.
            Message newMessage = new Message();
            newMessage.ApplicationId = applicationId;
            newMessage.SenderUserId = senderUserId;
            newMessage.Body = body.Trim();
            newMessage.AttachmentUrl = TextHelper.TrimOrNull(attachmentUrl);

            await _messageRepository.AddAsync(newMessage);
            await _messageRepository.SaveChangesAsync();
            return newMessage;
        }

        // Đánh dấu đã đọc.
        public async Task MarkAsReadAsync(Guid applicationId, Guid readerUserId)
        {
            // Bước 1: lấy các tin nhắn người khác gửi mà người đọc chưa xem.
            List<Message> unreadMessages = await _messageRepository.GetUnreadAsync(applicationId, readerUserId);
            if (unreadMessages.Count == 0)
            {
                return;
            }

            // Bước 2: ghi thời điểm đọc cho từng tin, rồi lưu một lần.
            DateTime now = DateTime.UtcNow;
            foreach (Message message in unreadMessages)
            {
                message.ReadAt = now;
            }
            await _messageRepository.SaveChangesAsync();
        }

        // Đếm số tin chưa đọc.
        public async Task<int> CountUnreadAsync(Guid applicationId, Guid readerUserId)
        {
            int count = await _messageRepository.CountUnreadAsync(applicationId, readerUserId);
            return count;
        }

        // Sửa tin nhắn.
        public async Task EditAsync(Guid messageId, Guid senderUserId, string newBody)
        {
            if (string.IsNullOrWhiteSpace(newBody))
            {
                throw new ArgumentException("Nội dung tin nhắn không được để trống.");
            }

            Message message = await GetOwnMessageAsync(messageId, senderUserId);
            message.Body = newBody.Trim();
            message.EditedAt = DateTime.UtcNow;
            await _messageRepository.SaveChangesAsync();
        }

        // Xóa mềm tin nhắn.
        public async Task DeleteAsync(Guid messageId, Guid senderUserId)
        {
            Message message = await GetOwnMessageAsync(messageId, senderUserId);
            message.DeletedAt = DateTime.UtcNow;
            await _messageRepository.SaveChangesAsync();
        }

        // ===== Các hàm phụ dùng nội bộ =====

        // Tìm tin nhắn và kiểm tra người thao tác chính là người gửi.
        private async Task<Message> GetOwnMessageAsync(Guid messageId, Guid senderUserId)
        {
            Message? message = await _messageRepository.GetByIdAsync(messageId);
            if (message == null || message.SenderUserId != senderUserId)
            {
                throw new KeyNotFoundException("Không tìm thấy tin nhắn.");
            }
            return message;
        }

        // Kiểm tra người dùng có phải một bên của hồ sơ không:
        // hoặc là sinh viên nộp hồ sơ, hoặc là nhà tuyển dụng đang thuộc công ty đăng tin.
        private async Task EnsureParticipantAsync(Guid applicationId, Guid userId)
        {
            // Bước 1: lấy hồ sơ kèm sinh viên và tin tuyển dụng.
            Application? application = await _applicationRepository.GetDetailAsync(applicationId);
            if (application == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ ứng tuyển.");
            }

            // Bước 2: là sinh viên của hồ sơ -> được phép.
            if (application.StudentProfile.UserId == userId)
            {
                return;
            }

            // Bước 3: là nhà tuyển dụng đang hoạt động trong công ty đăng tin -> được phép.
            EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(userId);
            if (employerProfile != null)
            {
                CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfile.Id);
                bool isCompanyMember = membership != null
                    && membership.CompanyId == application.JobPosting.CompanyId
                    && membership.JoinStatus == RecruiterJoinStatuses.Active;
                if (isCompanyMember)
                {
                    return;
                }
            }

            // Bước 4: không thuộc trường hợp nào ở trên -> từ chối.
            throw new UnauthorizedAccessException("Bạn không có quyền xem cuộc trò chuyện này.");
        }
    }
}
