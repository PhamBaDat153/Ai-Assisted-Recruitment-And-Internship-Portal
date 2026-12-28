namespace Source.Constants
{
    public sealed record FaqItem(string Question, string Answer);

    public sealed record FaqGroup(string Title, IReadOnlyList<FaqItem> Items);

    // Câu hỏi thường gặp: hiện ở trang /cau-hoi-thuong-gap (kèm dữ liệu FAQPage), vài câu đầu dùng lại ở trang chủ.
    public static class FaqContent
    {
        public static readonly IReadOnlyList<FaqGroup> Groups = new FaqGroup[]
        {
            new("Tìm việc và CV", new FaqItem[]
            {
                new("Sinh viên có phải trả phí để tìm việc trên UEF Network không?",
                    "Không. Bạn tìm việc, tải CV, dùng AI đánh giá CV và nộp hồ sơ miễn phí. Nếu có người nhân danh nhà tuyển dụng yêu cầu bạn đóng tiền để được nhận việc, hãy dừng lại và báo cho chúng tôi."),
                new("Chưa có kinh nghiệm làm việc thì có ứng tuyển được không?",
                    "Được. Nhiều tin dành cho thực tập sinh và người mới ra trường. Bạn có thể ghi đồ án, hoạt động ngoại khóa và kỹ năng vào hồ sơ để nhà tuyển dụng có thêm căn cứ đánh giá."),
                new("CV tải lên cần định dạng và dung lượng thế nào?",
                    "Hệ thống nhận tệp PDF hoặc Word (.docx), tối đa 5 MB. CV nên có chữ chọn được; CV chỉ gồm ảnh chụp sẽ không đọc được nội dung để phân tích."),
                new("AI đánh giá CV dựa trên điều gì?",
                    "AI đọc phần chữ trong CV, chấm điểm chất lượng từ 0 đến 100, chỉ ra điểm mạnh, góp ý chỗ cần sửa và nhận diện kỹ năng. Khi so với một tin tuyển dụng, điểm dựa trên kỹ năng, kinh nghiệm và học vấn mà tin yêu cầu. Kết quả chỉ để tham khảo."),
            }),
            new("Ứng tuyển và phỏng vấn", new FaqItem[]
            {
                new("Vì sao tôi chưa nộp được hồ sơ vào một tin?",
                    "Có ba lý do thường gặp: tin đã hết hạn nộp, CV chưa có tag ngành mà tin yêu cầu, hoặc điểm phù hợp AI của CV thấp hơn mức tối thiểu do nhà tuyển dụng đặt. Trang chi tiết việc làm ghi rõ bạn đang thiếu điều kiện nào."),
                new("Theo dõi kết quả ứng tuyển ở đâu?",
                    "Vào mục Đơn đã nộp trong tài khoản. Mỗi đơn có trạng thái hiện tại và lịch sử thay đổi. Bạn cũng nhận thông báo trên trang khi nhà tuyển dụng cập nhật hồ sơ."),
                new("Lịch phỏng vấn được chọn như thế nào?",
                    "Nhà tuyển dụng gửi các khung giờ, bạn chọn một khung giờ phù hợp ngay trong đơn ứng tuyển. Nếu lịch bị đổi hoặc hủy, bạn sẽ nhận được thông báo."),
            }),
            new("Tài khoản và quyền riêng tư", new FaqItem[]
            {
                new("Tôi không nhận được email xác nhận tài khoản thì làm gì?",
                    "Hãy kiểm tra thư mục thư rác và địa chỉ email đã nhập. Bạn cũng có thể đăng nhập bằng Google với cùng địa chỉ Gmail."),
                new("Vì sao tài khoản của tôi bị khóa tạm thời?",
                    "Nhập sai mật khẩu 5 lần liên tiếp sẽ khóa đăng nhập trong 15 phút. Sau thời gian đó bạn đăng nhập lại bình thường, hoặc dùng chức năng Quên mật khẩu."),
                new("Nhà tuyển dụng có xem được số điện thoại và email của tôi không?",
                    "Chỉ khi bạn cho phép. Bạn bật hoặc tắt việc hiển thị số điện thoại và email trong mục Cài đặt quyền riêng tư của hồ sơ."),
            }),
            new("Dành cho nhà tuyển dụng", new FaqItem[]
            {
                new("Doanh nghiệp cần làm gì trước khi đăng tin tuyển dụng?",
                    "Bạn tạo tài khoản nhà tuyển dụng, khai báo thông tin công ty kèm mã số thuế và chờ quản trị viên xác minh. Công ty được duyệt mới đăng tin và xem được ứng viên."),
                new("Tin tuyển dụng có được kiểm duyệt không?",
                    "Có. Quản trị viên xem từng tin trước khi tin hiện công khai. Tin chưa đạt sẽ được trả lại kèm lý do để bạn sửa và gửi duyệt lại."),
                new("Có thể chỉ nhận hồ sơ đạt mức phù hợp nhất định không?",
                    "Có. Khi tạo tin, bạn đặt điểm phù hợp AI tối thiểu và chọn tag ngành. Sinh viên chưa đạt sẽ thấy điều kiện còn thiếu ngay trên trang tin."),
            }),
        };

        public static IEnumerable<FaqItem> HomeItems => Groups[0].Items.Take(2).Concat(Groups[1].Items.Take(1)).Concat(Groups[3].Items.Take(1));
    }
}
