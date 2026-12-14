# UEF Network — giao diện người dùng (user-theme)

Giao diện dành cho sinh viên của Cổng tuyển dụng & thực tập ứng dụng AI, mang thương hiệu **UEF Network**.
Bố cục theo kiểu mạng cộng đồng + sàn việc làm: thanh tab cố định phía trên, cột menu bên trái
cố định, nội dung dạng thẻ. Đi kèm với `../dashboard-theme` (giao diện quản trị / doanh nghiệp).

- **Màu UEF:** đỏ `#EC1B30` (nhấn, logo, hạn nộp), xanh `#1F6AA2` (màu chính), trắng `#FFFFFF`
- **Font:** Be Vietnam Pro (thiết kế cho tiếng Việt, giấy phép OFL), lưu sẵn trong `assets/fonts/be-vietnam-pro`; khai báo ở đầu lớp "Hồ sơ" cuối tệp CSS. Roboto vẫn giữ làm font dự phòng
- **Logo:** `assets/images/brand/uef-logo.png`, `uef-mark.png`, `favicon.ico`
- **Phong cách:** màu phẳng, không dùng gradient
- **Nền tảng:** Bootstrap 5.3 + Bootstrap Icons
- **Ngôn ngữ:** tiếng Việt

## Các trang (`html/`)

| Trang | Nội dung |
|---|---|
| `index.html` | Bảng tin: lọc bài, 2 cột bài viết, thích/lưu, cửa sổ viết bài |
| `jobs.html` | Việc làm: tìm kiếm + 6 bộ lọc, sắp xếp, % phù hợp với CV, phân trang |
| `job-detail.html` | Chi tiết việc làm, mức độ phù hợp (AI), cửa sổ ứng tuyển, việc làm tương tự |
| `applications.html` | Theo dõi hồ sơ ứng tuyển và lịch phỏng vấn |
| `profile.html` | Hồ sơ, tải CV (kéo thả), điểm CV và gợi ý từ AI, việc làm đã lưu |
| `messages.html` | Nhắn tin với nhà tuyển dụng và đồng đội |
| `library.html` | Kho học liệu |
| `offers.html` | Ưu đãi & voucher, nút sao chép mã |
| `teammates.html` | Tìm đồng đội, bạn học và mentor |
| `login.html`, `register.html` | Đăng nhập, đăng ký (chọn Sinh viên / Doanh nghiệp) |

## Tệp

```
assets/css/user-theme.css   toàn bộ style (biến màu ở đầu tệp: --ut-red, --ut-blue, ...)
assets/css/roboto.css       khai báo font Roboto
assets/js/user-theme.js     tương tác (bộ lọc, chip, nút lưu, hộp thoại, thông báo, chat, tải CV)
```

Tên class có tiền tố `ut-` để không trùng với Bootstrap hay dashboard-theme.
Dữ liệu và việc gửi biểu mẫu chỉ là mẫu tĩnh; khi ghép vào ASP.NET Core, thay bằng Razor view và dữ liệu từ controller.
