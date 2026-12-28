# Sql scripts

| File | Nội dung |
|---|---|
| `InitDatabase.sql` | **Xóa và tạo lại** database `RecruitmentPortal`: bảng, khóa, index, ràng buộc, quyền. Không chứa dữ liệu. |
| `SeedData.sql` | Toàn bộ dữ liệu mẫu: tỉnh / phường, danh mục, và dữ liệu demo. |
| `2026-12-14_AddStudentProfileCoverUrl.sql` | Cập nhật CSDL cũ: thêm cột ảnh bìa `StudentProfiles.CoverUrl`. |
| `2026-12-14_AddRecruitmentTags.sql` | Cập nhật CSDL cũ: thêm tag tuyển dụng (`RecruitmentTags`, `JobPostingTags`, `CVTags`), danh mục 14 tag và gắn tag cho dữ liệu demo đang có. |
| `2026-12-20_AddInterviewRowVersion.sql` | Cập nhật CSDL cũ: thêm `Interviews.RowVersion` để phát hiện các thao tác chọn, đổi và hủy lịch cùng lúc. |
| `2026-12-20_ClarifyApplicationOfferStatus.sql` | Cập nhật CSDL cũ: đổi tên hiển thị của trạng thái `OFFERED` để phân biệt với lời mời phỏng vấn. |
| `2026-12-20_AddJobPostingMinAiMatchScore.sql` | Cập nhật CSDL cũ: thêm `JobPostings.MinAiMatchScore`, mức phù hợp AI tối thiểu nhà tuyển dụng đặt để sinh viên được ứng tuyển. |
| `2026-12-28_AddAdvertisements.sql` | Cập nhật CSDL cũ: thêm quảng cáo trên các trang công khai (`AdSlots`, `Advertisements`, `AdvertisementPlacements`) và 10 vị trí mặc định. |

CSDL tạo mới từ `InitDatabase.sql` + `SeedData.sql` đã có sẵn mọi thay đổi; chỉ chạy các file cập nhật
(theo thứ tự ngày trong tên) cho CSDL tạo **trước** khi có thay đổi đó. Các file cập nhật chạy lại được.

## Cách chạy

Chạy theo thứ tự, từ thư mục `Sql scripts` (SQL Server 2019 trở lên):

```powershell
sqlcmd -S localhost\SQLEXPRESS -E -I -f 65001 -b -i InitDatabase.sql
```

```powershell
sqlcmd -S localhost\SQLEXPRESS -E -I -f 65001 -b -i SeedData.sql
```

- `-I` bật `QUOTED_IDENTIFIER` (bắt buộc: nhiều bảng có filtered index; sqlcmd mặc định tắt).
- `-f 65001` để đọc file UTF-8 (tên tiếng Việt).
- Dùng SSMS / Azure Data Studio cũng được (mặc định đã bật `QUOTED_IDENTIFIER`).

## SeedData.sql gồm 4 phần

1. **Tỉnh / thành phố và phường / xã**: mô hình 2 cấp sau sáp nhập 07/2025, ảnh chụp từ
   provinces.open-api.vn API v2 (34 tỉnh, 3.321 phường / xã). MERGE theo mã; mã không còn thì đặt `IsActive = 0`.
2. **Danh mục**: vai trò, trạng thái hồ sơ, lĩnh vực, trường đại học, ngành (mã Bộ GD&ĐT), kỹ năng, tag tuyển dụng, vị trí quảng cáo.
   MERGE theo khóa tự nhiên, Id cố định nên chạy lại không đổi Id.
3. **Dữ liệu demo**: khoảng 50 dòng mỗi bảng nghiệp vụ, sinh ngẫu nhiên nhưng **cố định theo `@Seed`**
   (cùng seed cho cùng dữ liệu; thời gian tính tương đối so với lúc chạy).
4. **Quảng cáo mẫu**: 4 quảng cáo (tiếng Anh giao tiếp, tiếng Trung, luyện thi IELTS, Highlands Coffee) ở đủ 10 vị trí,
   chạy trong 6 tháng kể từ lúc chạy script. Ảnh nằm trong `Source/Source/wwwroot/images/quang-cao`.

Chạy lại `SeedData.sql` an toàn: phần 1-2 chỉ cập nhật; phần 3 tự bỏ qua nếu đã có tài khoản `@example.com`;
phần 4 chỉ thêm quảng cáo còn thiếu, không sửa quảng cáo đã có.
Hai biến ở đầu phần 3:

| Biến | Mặc định | Ý nghĩa |
|---|---|---|
| `@Seed` | `2026` | Đổi để có bộ dữ liệu demo khác. |
| `@Reset` | `0` | `1` = **xóa toàn bộ dữ liệu nghiệp vụ** (người dùng, công ty, tin, hồ sơ, nhật ký...) rồi tạo lại; giữ danh mục. |

## Tài khoản demo

Mọi tài khoản dùng chung mật khẩu ghi trong comment đầu phần 3 của `SeedData.sql`
(hash ASP.NET Core Identity V3 đã kiểm tra khớp). Chỉ dùng cho môi trường dev / demo.

| Email | Vai trò | Ghi chú |
|---|---|---|
| `admin@example.com`, `admin2@example.com` | Admin | Đã duyệt công ty và tin tuyển dụng. |
| `employer@example.com` | Nhà tuyển dụng | Chủ công ty 1 (CNTT): tin ở mọi trạng thái, nhiều hồ sơ ứng tuyển, phỏng vấn. |
| `employer02` … `employer50@example.com` | Nhà tuyển dụng | 02-45 chủ công ty; 46-48 thành viên; 49 đang chờ duyệt gia nhập công ty 1; 50 đã rời công ty 3. |
| `student@example.com` | Sinh viên | 4 hồ sơ ứng tuyển, CV đã phân tích, gợi ý việc làm và gợi ý AI. |
| `student02` … `student50@example.com` | Sinh viên | `student50` bị đình chỉ tài khoản. |

Công ty 41-43 đang chờ duyệt, 44 bị từ chối, 45 bị đình chỉ (tin của nó bị đóng).

## Số dòng sau khi chạy (seed 2026)

| Bảng | Dòng | Bảng | Dòng |
|---|---:|---|---:|
| Provinces / Wards | 34 / 3.321 | Applications | 50 |
| Roles / ApplicationStatuses | 3 / 7 | ApplicationStatusHistory | 129 |
| Industries / Universities / Majors / Skills | 15 / 33 / 37 / 140 | Interviews / InterviewSlots | 18 / 54 |
| Users / UserRoles | 102 / 102 | Messages | 50 |
| EmployerProfiles / CompanyRecruiters | 50 / 50 | MatchingResults / MatchingResultSkills | 50 / 388 |
| Companies / CompanyVerifications | 45 / 88 | AISuggestions | 50 |
| JobPostings | 50 | Notifications / EmailOutbox | 50 / 50 |
| JobPostingTranslations / Skills / Reviews | 59 / 277 / 90 | UserConsents | 50 |
| StudentProfiles / Educations / Experiences | 50 / 50 / 50 | AuditLogs / ExportLogs | 50 / 50 |
| StudentSkills | 264 | CVs / CVParsedSkills | 50 / 187 |

**Quảng cáo**: 10 dòng `AdSlots`, 4 dòng `Advertisements`, 11 dòng `AdvertisementPlacements`.

Bảng con (lịch sử, kỹ năng, khung giờ...) nhiều hơn 50 vì đi theo bảng cha.

**Tag tuyển dụng**: 14 tag (`RecruitmentTags`), 53 dòng `JobPostingTags` (mỗi tin 1-2 tag theo mẫu tin),
100 dòng `CVTags` (mỗi CV 1-4 tag theo định hướng nghề của sinh viên). Hồ sơ ứng tuyển chỉ được ghép khi CV có
ít nhất một tag trùng với tin, nên còn **49** hồ sơ (16 buổi phỏng vấn); các bảng đi theo hồ sơ
(lịch sử trạng thái, tin nhắn, kết quả so khớp...) có thể lệch vài dòng so với bảng trên.
Lịch sử duyệt công ty / tin là append-only: một dòng "gửi duyệt" rồi một dòng quyết định.

Phân bố trạng thái: tin 30 đang đăng / 6 đã đóng / 4 hết hạn / 4 chờ duyệt / 3 nháp / 3 bị từ chối;
hồ sơ ứng tuyển đủ 7 trạng thái; phỏng vấn có buổi đã xong, vắng mặt, đã chốt lịch và đang chờ chọn giờ (trong vài ngày tới).

## Giới hạn

- File CV, giấy phép kinh doanh, tệp đính kèm chỉ có đường dẫn, **không có file thật** trong storage.
- Mã số thuế (`99xxxxxxxx`), số điện thoại (`+849000…`), email, website (`*.example.com`) và IP (dải tài liệu RFC 5737) đều là giả.
- Quảng cáo Highlands Coffee dùng tên thương hiệu thật làm ví dụ, không phải nội dung do thương hiệu cung cấp; hai trung tâm ngoại ngữ là tên giả.
- Tên công ty là thương hiệu hư cấu; trường, ngành, tỉnh / phường là dữ liệu thật.
- Danh sách phường / xã là ảnh chụp tại thời điểm tạo file; khi có thay đổi hành chính cần cập nhật lại phần 1.
