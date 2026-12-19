using Source.Constants;
using Source.Models.Entities;
using Source.Utilities;

namespace Source.Models.ViewModels
{
    // Dữ liệu cho trang danh sách tin tuyển dụng cần kiểm duyệt (Admin).
    public class AdminJobListViewModel
    {
        // Trạng thái đang lọc; null = tất cả (trừ nháp).
        public byte? SelectedStatus { get; set; }

        // Từ khóa tìm theo tiêu đề tin hoặc tên công ty.
        public string? Keyword { get; set; }

        // Số tin theo từng trạng thái (để hiện trên các tab lọc).
        public Dictionary<byte, int> StatusCounts { get; set; } = new Dictionary<byte, int>();

        public List<JobPosting> Postings { get; set; } = new List<JobPosting>();

        // Số dòng tối đa hiển thị.
        public int MaxRows { get; set; }
    }

    // Dữ liệu cho trang chi tiết tin tuyển dụng kèm thao tác duyệt (Admin).
    public class AdminJobDetailViewModel
    {
        public JobPosting Posting { get; set; } = null!;

        // Nội dung theo ngôn ngữ đang xem (vi / en).
        public ResolvedJobPostingContent Content { get; set; } = null!;

        public List<RecruitmentTag> Tags { get; set; } = new List<RecruitmentTag>();

        // Lịch sử kiểm duyệt, mới nhất trước.
        public List<JobPostingReview> ReviewHistory { get; set; } = new List<JobPostingReview>();

        // Tin chờ duyệt kế tiếp trong hàng đợi (để duyệt liên tục); null nếu không còn.
        public Guid? NextPendingId { get; set; }

        // Số tin còn trong hàng đợi chờ duyệt.
        public int PendingCount { get; set; }

        public bool IsPending => Posting.Status == JobPostingStatuses.PendingReview;

        // Hạn nộp đã qua: duyệt lúc này sẽ đăng một tin không còn nhận hồ sơ.
        public bool IsDeadlinePassed => Posting.ApplicationDeadline < DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));

        // Công ty chưa được xác minh / đang bị đình chỉ.
        public bool IsCompanyNotApproved =>
            Posting.Company != null && Posting.Company.VerificationStatus != CompanyVerificationStatuses.Approved;
    }
}
