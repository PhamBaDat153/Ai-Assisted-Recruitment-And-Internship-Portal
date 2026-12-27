using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Utilities;

namespace Source.Models.ViewModels
{
    public sealed class AdminJobListFilters
    {
        public string? Status { get; set; }
        public string? Q { get; set; }
        public int Page { get; set; } = 1;

        public Dictionary<string, string> ToRouteValues(Guid? id = null, string? lang = null)
        {
            var values = new Dictionary<string, string>
            {
                ["status"] = Status ?? "",
                ["q"] = Q ?? "",
                ["page"] = Page.ToString()
            };
            if (id.HasValue) values["id"] = id.Value.ToString();
            if (lang is not null) values["lang"] = lang;
            return values;
        }
    }

    // Dữ liệu cho trang danh sách tin tuyển dụng cần kiểm duyệt (Admin).
    public class AdminJobListViewModel
    {
        // Trạng thái đang lọc; null = tất cả (trừ nháp).
        public byte? SelectedStatus { get; set; }

        // Từ khóa tìm theo tiêu đề tin hoặc tên công ty.
        public string? Keyword { get; set; }

        // Số tin theo từng trạng thái (để hiện trên các tab lọc).
        public Dictionary<byte, int> StatusCounts { get; set; } = new Dictionary<byte, int>();

        public required PagedResult<JobPosting> Results { get; init; }
    }

    // Dữ liệu cho trang chi tiết tin tuyển dụng kèm thao tác duyệt (Admin).
    public class AdminJobDetailViewModel
    {
        public JobPosting Posting { get; set; } = null!;

        public required AdminJobListFilters ListFilters { get; init; }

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

        // Tin phải còn hạn nhận hồ sơ khi được duyệt.
        public bool IsDeadlinePassed => Posting.ApplicationDeadline < DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));

        // Công ty chưa được xác minh / đang bị đình chỉ.
        public bool IsCompanyNotApproved => !IsCompanyApproved(Posting.Company);

        public static bool IsCompanyApproved(Company? company) =>
            company is { DeletedAt: null, VerificationStatus: CompanyVerificationStatuses.Approved };
    }
}
