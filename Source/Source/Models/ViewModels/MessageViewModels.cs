namespace Source.Models.ViewModels
{
    /// <summary>
    /// Một dòng hội thoại ở cột trái trang /Messages.
    /// </summary>
    public class MessageThreadViewModel
    {
        public Guid ApplicationId { get; set; }
        public Guid JobPostingId { get; set; }
        public string JobTitle { get; set; } = string.Empty;

        public string CounterpartName { get; set; } = string.Empty;
        public string? CounterpartAvatarUrl { get; set; }
        public string CounterpartInitials { get; set; } = "U";

        public byte ApplicationStatusId { get; set; }
        public string ApplicationStatusLabel { get; set; } = string.Empty;
        public bool CanSendMessage { get; set; }
        public string? LockReason { get; set; }

        public bool HasMessages { get; set; }
        public Guid? LastMessageId { get; set; }
        public string? LastMessagePreview { get; set; }
        public Guid? LastMessageSenderUserId { get; set; }
        public DateTime? LastMessageSentAt { get; set; }
        public DateTime LastActivityAt { get; set; }

        public int UnreadCount { get; set; }
    }

    /// <summary>
    /// Một tin nhắn đã chuẩn hóa để render hoặc trả về JSON cho chat.js.
    /// </summary>
    public class MessageItemViewModel
    {
        public Guid Id { get; set; }
        public Guid ApplicationId { get; set; }
        public Guid SenderUserId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public bool IsMine { get; set; }
        public string Body { get; set; } = string.Empty;
        public string? AttachmentUrl { get; set; }
        public DateTime SentAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime? EditedAt { get; set; }
    }

    /// <summary>
    /// Dữ liệu một trang tin nhắn trong khung chat bên phải (kèm trạng thái khóa & phân trang).
    /// </summary>
    public class MessageConversationPageViewModel
    {
        public Guid ApplicationId { get; set; }
        public Guid JobPostingId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string ApplicationDetailUrl { get; set; } = string.Empty;

        public string CounterpartName { get; set; } = string.Empty;
        public string? CounterpartAvatarUrl { get; set; }
        public string CounterpartInitials { get; set; } = "U";

        public byte ApplicationStatusId { get; set; }
        public string ApplicationStatusLabel { get; set; } = string.Empty;
        public bool CanSendMessage { get; set; }
        public string? LockReason { get; set; }

        public bool HasMore { get; set; }
        public List<MessageItemViewModel> Messages { get; set; } = new();
    }
}