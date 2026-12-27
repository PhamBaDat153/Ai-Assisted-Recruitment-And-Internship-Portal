using Source.Models.Entities;

namespace Source.Models.ViewModels
{
    // Dữ liệu cho trang danh sách công ty cần xác minh (Admin).
    public class AdminCompanyListViewModel
    {
        // Trạng thái đang lọc; null = tất cả.
        public byte? SelectedStatus { get; set; }

        // Từ khóa tìm theo tên / mã số thuế.
        public string? Keyword { get; set; }

        // Số công ty theo từng trạng thái xác minh (để hiện trên các tab lọc).
        public Dictionary<byte, int> StatusCounts { get; set; } = new Dictionary<byte, int>();

        public List<Company> Companies { get; set; } = new List<Company>();

        // Số dòng tối đa hiển thị.
        public int MaxRows { get; set; }
    }

    // Dữ liệu cho trang chi tiết công ty (Admin).
    public class AdminCompanyDetailViewModel
    {
        public Company Company { get; set; } = null!;

        // Lịch sử xác minh, mới nhất trước.
        public List<CompanyVerification> History { get; set; } = new List<CompanyVerification>();

        // Các giấy tờ xác minh nhà tuyển dụng đã gửi (lấy từ lịch sử), mới nhất trước.
        public List<CompanyVerification> Documents { get; set; } = new List<CompanyVerification>();

        public List<CompanyRecruiter> Recruiters { get; set; } = [];
    }
}
