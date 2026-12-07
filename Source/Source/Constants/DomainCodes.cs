namespace Source.Constants
{
    // =====================================================================
    // Các giá trị cố định (mã trạng thái, loại, ...) lưu trong DB dưới dạng TINYINT.
    // Lấy đúng theo comment / CHECK constraint trong InitDatabase.sql.
    // Dùng hằng số có tên thay cho "số ma thuật" (0, 1, 2, ...) để code dễ đọc.
    // =====================================================================

    // Roles.Name: tên vai trò, phải khớp CHÍNH XÁC cột Name trong bảng Roles (SeedData.sql).
    // Dùng hằng số thay cho chuỗi gõ tay: gõ sai AppRoles.Admim thì compiler báo lỗi ngay,
    // còn chuỗi "Admim" thì chỉ phát hiện khi chạy (và [Authorize] chặn nhầm mọi người).
    public static class AppRoles
    {
        public const string Admin = "Admin";        // quản trị hệ thống
        public const string Employer = "Employer";  // nhà tuyển dụng
        public const string Student = "Student";    // sinh viên
    }

    // Users.AccountStatus: trạng thái tài khoản.
    public static class AccountStatuses
    {
        public const byte PendingRoleSelection = 0;
        public const byte Active = 1;
        public const byte Suspended = 2;
        public const byte Deactivated = 3;
    }

    // Skills.Category: nhóm kỹ năng.
    public static class SkillCategories
    {
        public const byte Technical = 1;
        public const byte Soft = 2;
        public const byte Language = 3;
        public const byte Tool = 4;
    }

    // ApplicationStatuses.Id: trạng thái hồ sơ ứng tuyển (khớp dữ liệu khởi tạo).
    public static class ApplicationStatusIds
    {
        public const byte Submitted = 1;
        public const byte Reviewing = 2;
        public const byte Interviewing = 3;
        public const byte Offered = 4;
        public const byte Hired = 5;
        public const byte Rejected = 6;
        public const byte Withdrawn = 7;
    }

    // UserConsents.Purpose: mục đích xử lý dữ liệu cá nhân.
    public static class ConsentPurposes
    {
        public const byte TermsOfService = 1;
        public const byte PrivacyPolicy = 2;
        public const byte AIProcessing = 3;
        public const byte ShareProfileWithEmployers = 4;
        public const byte MarketingEmail = 5;
    }

    // EmailOutbox.Status: trạng thái gửi email.
    public static class EmailStatuses
    {
        public const byte Queued = 0;
        public const byte Sent = 1;
        public const byte Failed = 2;
    }

    // AuditLogs.ActorType: ai thực hiện thao tác.
    public static class AuditActorTypes
    {
        public const byte User = 1;
        public const byte Anonymous = 2;
        public const byte System = 3;
        public const byte BackgroundJob = 4;
    }

    // AuditLogs.Category: nhóm sự kiện.
    public static class AuditCategories
    {
        public const byte Data = 1;
        public const byte Auth = 2;
        public const byte Security = 3;
        public const byte PersonalDataAccess = 4;
    }

    // Companies.VerificationStatus: trạng thái xác minh hiện tại của công ty.
    public static class CompanyVerificationStatuses
    {
        public const byte Pending = 0;
        public const byte Approved = 1;
        public const byte Rejected = 2;
        public const byte Suspended = 3;
    }

    // CompanyVerifications.Decision: quyết định trong lịch sử duyệt công ty.
    public static class CompanyVerificationDecisions
    {
        public const byte Submitted = 0;
        public const byte Approved = 1;
        public const byte Rejected = 2;
        public const byte Suspended = 3;
        public const byte Reinstated = 4;
    }

    // CompanyRecruiters.JoinStatus: trạng thái thành viên của nhà tuyển dụng trong công ty.
    public static class RecruiterJoinStatuses
    {
        public const byte Requested = 0;
        public const byte Active = 1;
        public const byte Rejected = 2;
        public const byte Left = 3;
        public const byte Removed = 4;
    }

    // JobPostings.JobType: loại công việc.
    public static class JobTypes
    {
        public const byte Internship = 1;
        public const byte FullTime = 2;
        public const byte PartTime = 3;
    }

    // JobPostings.WorkMode: hình thức làm việc.
    public static class WorkModes
    {
        public const byte OnSite = 1;
        public const byte Remote = 2;
        public const byte Hybrid = 3;
    }

    // JobPostings.Status: trạng thái tin tuyển dụng.
    public static class JobPostingStatuses
    {
        public const byte Draft = 0;
        public const byte PendingReview = 1;
        public const byte Published = 2;
        public const byte Rejected = 3;
        public const byte Closed = 4;
        public const byte Expired = 5;
    }

    // JobPostings.ClosedReason: lý do đóng tin.
    public static class JobPostingClosedReasons
    {
        public const byte Manual = 1;
        public const byte DeadlinePassed = 2;
        public const byte CompanySuspended = 3;
    }

    // JobPostingReviews.Decision: quyết định kiểm duyệt tin.
    public static class JobPostingReviewDecisions
    {
        public const byte Submitted = 0;
        public const byte Approved = 1;
        public const byte Rejected = 2;
    }

    // ExportLogs.ExportType và ExportLogs.Format.
    public static class ExportTypes
    {
        public const byte ApplicantList = 1;
        public const byte Statistics = 2;
    }

    public static class ExportFormats
    {
        public const byte Excel = 1;
        public const byte Pdf = 2;
    }

    // StudentEducations.Degree: bậc học.
    public static class Degrees
    {
        public const byte College = 1;
        public const byte Bachelor = 2;
        public const byte Master = 3;
        public const byte Other = 4;
    }

    // StudentExperiences.ExperienceType: loại kinh nghiệm.
    public static class ExperienceTypes
    {
        public const byte Job = 1;
        public const byte Internship = 2;
        public const byte Project = 3;
        public const byte Activity = 4;
    }

    // CVs.ParseStatus: trạng thái AI phân tích CV.
    public static class CVParseStatuses
    {
        public const byte Pending = 0;
        public const byte Parsed = 1;
        public const byte Failed = 2;
        public const byte Skipped = 3;
    }

    // Interviews.Mode: hình thức phỏng vấn.
    public static class InterviewModes
    {
        public const byte Online = 1;
        public const byte Onsite = 2;
        public const byte Phone = 3;
    }

    // Interviews.Status: trạng thái phỏng vấn.
    public static class InterviewStatuses
    {
        public const byte SlotsOffered = 0;
        public const byte Scheduled = 1;
        public const byte Completed = 2;
        public const byte Cancelled = 3;
        public const byte NoShow = 4;
    }

    // Interviews.Outcome: kết quả phỏng vấn.
    public static class InterviewOutcomes
    {
        public const byte Pass = 1;
        public const byte Fail = 2;
        public const byte Pending = 3;
    }

    // MatchingResults.Trigger: sự kiện kích hoạt việc tính điểm phù hợp.
    public static class MatchingTriggers
    {
        public const byte CVUploaded = 1;
        public const byte PostingPublished = 2;
        public const byte Applied = 3;
        public const byte Manual = 4;
        public const byte ModelUpgrade = 5;
    }

    // MatchingResultSkills.MatchType: loại so khớp kỹ năng.
    public static class SkillMatchTypes
    {
        public const byte Matched = 1;
        public const byte Missing = 2;
        public const byte Extra = 3;
    }

    // AISuggestions.TargetType: đối tượng AI góp ý.
    public static class AISuggestionTargets
    {
        public const byte CV = 1;
        public const byte CoverLetter = 2;
    }

    // Mã ngôn ngữ dùng cho CV và nội dung tin tuyển dụng.
    public static class LanguageCodes
    {
        public const string Vietnamese = "vi";
        public const string English = "en";
    }
}
