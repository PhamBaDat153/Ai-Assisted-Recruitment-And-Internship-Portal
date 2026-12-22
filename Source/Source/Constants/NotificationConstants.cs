namespace Source.Constants
{
    /// <summary>
    /// Mã loại thông báo (cột Notifications.Type) — dùng chung cho tạo thông báo và chọn icon ở UI.
    /// </summary>
    public static class NotificationTypes
    {
        public const string ApplicationSubmitted = "application_submitted";
        public const string ApplicationStatusChanged = "application_status_changed";
        public const string InterviewSlotsOffered = "interview_slots_offered";
        public const string InterviewScheduled = "interview_scheduled";
        public const string InterviewRescheduled = "interview_rescheduled";
        public const string InterviewCompleted = "interview_completed";
        public const string InterviewCancelled = "interview_cancelled";
        public const string InterviewNoShow = "interview_no_show";
        public const string NewMessage = "new_message";
        public const string System = "system";
    }

    /// <summary>
    /// Tên thực thể liên quan (cột Notifications.RelatedEntityType).
    /// </summary>
    public static class NotificationEntityTypes
    {
        public const string Application = "Application";
        public const string Interview = "Interview";
        public const string Message = "Message";
        public const string JobPosting = "JobPosting";
    }

    /// <summary>
    /// Tên sự kiện SignalR dùng chung giữa server (C#) và client (JS).
    /// </summary>
    public static class RealtimeEvents
    {
        public const string ReceiveNotification = "ReceiveNotification";
        public const string NotificationCountUpdated = "NotificationCountUpdated";
        public const string ReceiveMessage = "ReceiveMessage";
        public const string MessageEdited = "MessageEdited";
        public const string MessageDeleted = "MessageDeleted";
        public const string MessagesRead = "MessagesRead";
        public const string UserTyping = "UserTyping";
    }
}