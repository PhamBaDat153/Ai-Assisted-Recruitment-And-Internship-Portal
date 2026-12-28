/* =====================================================================
   SeedData.sql - TOÀN BỘ dữ liệu mẫu của hệ thống. Chạy ngay sau InitDatabase.sql
   (InitDatabase.sql chỉ tạo bảng):
       sqlcmd -S <server> -E -I -f 65001 -i InitDatabase.sql
       sqlcmd -S <server> -E -I -f 65001 -i SeedData.sql
   (-I bật QUOTED_IDENTIFIER, bắt buộc vì có filtered index; -f 65001 đọc file UTF-8)

   Phần 1. Tỉnh / thành phố (34) và phường / xã (3321) - mô hình 2 cấp sau 07/2025,
           ảnh chụp từ provinces.open-api.vn API v2.
   Phần 2. Danh mục: Roles (3), ApplicationStatuses (7), Industries (15),
           Universities (33), Majors (37), Skills (140), RecruitmentTags (14), AdSlots (10).
   Phần 3. Dữ liệu demo: khoảng 50 dòng mỗi bảng nghiệp vụ (tài khoản, công ty,
           tin tuyển dụng, sinh viên, CV, ứng tuyển, phỏng vấn, tin nhắn, AI, nhật ký...).
   Phần 4. Quảng cáo mẫu (4) trên các trang công khai.

   Chạy lại được: phần 1-2 dùng MERGE (cập nhật, không xóa); phần 3 bỏ qua nếu đã có
   tài khoản @example.com, trừ khi đặt @Reset = 1 ở đầu phần 3; phần 4 chỉ thêm quảng cáo còn thiếu.
   ===================================================================== */

USE RecruitmentPortal;
GO

/* =====================================================================
   PHẦN 1. TỈNH / THÀNH PHỐ VÀ PHƯỜNG / XÃ
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

CREATE TABLE #Provinces (Code INT PRIMARY KEY, Name NVARCHAR(100), Codename VARCHAR(100), DivisionType NVARCHAR(50), PhoneCode SMALLINT NULL);
CREATE TABLE #Wards (Code INT PRIMARY KEY, ProvinceCode INT, Name NVARCHAR(150), Codename VARCHAR(150), DivisionType NVARCHAR(50));

INSERT INTO #Provinces (Code, Name, Codename, DivisionType, PhoneCode) VALUES
 (1, N'Thành phố Hà Nội', 'ha_noi', N'thành phố trung ương', 24),
 (4, N'Tỉnh Cao Bằng', 'cao_bang', N'tỉnh', 206),
 (8, N'Tỉnh Tuyên Quang', 'tuyen_quang', N'tỉnh', 207),
 (11, N'Tỉnh Điện Biên', 'dien_bien', N'tỉnh', 215),
 (12, N'Tỉnh Lai Châu', 'lai_chau', N'tỉnh', 213),
 (14, N'Tỉnh Sơn La', 'son_la', N'tỉnh', 212),
 (15, N'Tỉnh Lào Cai', 'lao_cai', N'tỉnh', 214),
 (19, N'Tỉnh Thái Nguyên', 'thai_nguyen', N'tỉnh', 208),
 (20, N'Tỉnh Lạng Sơn', 'lang_son', N'tỉnh', 205),
 (22, N'Thành phố Quảng Ninh', 'quang_ninh', N'thành phố trung ương', 203),
 (24, N'Thành phố Bắc Ninh', 'bac_ninh', N'thành phố trung ương', 222),
 (25, N'Tỉnh Phú Thọ', 'phu_tho', N'tỉnh', 210),
 (31, N'Thành phố Hải Phòng', 'hai_phong', N'thành phố trung ương', 225),
 (33, N'Tỉnh Hưng Yên', 'hung_yen', N'tỉnh', 221),
 (37, N'Tỉnh Ninh Bình', 'ninh_binh', N'tỉnh', 229),
 (38, N'Tỉnh Thanh Hóa', 'thanh_hoa', N'tỉnh', 237),
 (40, N'Tỉnh Nghệ An', 'nghe_an', N'tỉnh', 238),
 (42, N'Tỉnh Hà Tĩnh', 'ha_tinh', N'tỉnh', 239),
 (44, N'Tỉnh Quảng Trị', 'quang_tri', N'tỉnh', 233),
 (46, N'Thành phố Huế', 'hue', N'thành phố trung ương', 234),
 (48, N'Thành phố Đà Nẵng', 'da_nang', N'thành phố trung ương', 236),
 (51, N'Tỉnh Quảng Ngãi', 'quang_ngai', N'tỉnh', 255),
 (52, N'Tỉnh Gia Lai', 'gia_lai', N'tỉnh', 269),
 (56, N'Tỉnh Khánh Hòa', 'khanh_hoa', N'tỉnh', 258),
 (66, N'Tỉnh Đắk Lắk', 'dak_lak', N'tỉnh', 262),
 (68, N'Tỉnh Lâm Đồng', 'lam_dong', N'tỉnh', 263),
 (75, N'Thành phố Đồng Nai', 'dong_nai', N'thành phố trung ương', 251),
 (79, N'Thành phố Hồ Chí Minh', 'ho_chi_minh', N'thành phố trung ương', 28),
 (80, N'Tỉnh Tây Ninh', 'tay_ninh', N'tỉnh', 276),
 (82, N'Tỉnh Đồng Tháp', 'dong_thap', N'tỉnh', 277),
 (86, N'Tỉnh Vĩnh Long', 'vinh_long', N'tỉnh', 270),
 (91, N'Tỉnh An Giang', 'an_giang', N'tỉnh', 296),
 (92, N'Thành phố Cần Thơ', 'can_tho', N'thành phố trung ương', 292),
 (96, N'Tỉnh Cà Mau', 'ca_mau', N'tỉnh', 290);

INSERT INTO #Wards (Code, ProvinceCode, Name, Codename, DivisionType) VALUES
 (4, 1, N'Phường Ba Đình', 'phuong_ba_dinh', N'phường'),
 (8, 1, N'Phường Ngọc Hà', 'phuong_ngoc_ha', N'phường'),
 (25, 1, N'Phường Giảng Võ', 'phuong_giang_vo', N'phường'),
 (70, 1, N'Phường Hoàn Kiếm', 'phuong_hoan_kiem', N'phường'),
 (82, 1, N'Phường Cửa Nam', 'phuong_cua_nam', N'phường'),
 (91, 1, N'Phường Phú Thượng', 'phuong_phu_thuong', N'phường'),
 (97, 1, N'Phường Hồng Hà', 'phuong_hong_ha', N'phường'),
 (103, 1, N'Phường Tây Hồ', 'phuong_tay_ho', N'phường'),
 (118, 1, N'Phường Bồ Đề', 'phuong_bo_de', N'phường'),
 (127, 1, N'Phường Việt Hưng', 'phuong_viet_hung', N'phường'),
 (136, 1, N'Phường Phúc Lợi', 'phuong_phuc_loi', N'phường'),
 (145, 1, N'Phường Long Biên', 'phuong_long_bien', N'phường'),
 (160, 1, N'Phường Nghĩa Đô', 'phuong_nghia_do', N'phường'),
 (166, 1, N'Phường Cầu Giấy', 'phuong_cau_giay', N'phường'),
 (175, 1, N'Phường Yên Hòa', 'phuong_yen_hoa', N'phường'),
 (190, 1, N'Phường Ô Chợ Dừa', 'phuong_o_cho_dua', N'phường'),
 (199, 1, N'Phường Láng', 'phuong_lang', N'phường'),
 (226, 1, N'Phường Văn Miếu - Quốc Tử Giám', 'phuong_van_mieu_quoc_tu_giam', N'phường'),
 (229, 1, N'Phường Kim Liên', 'phuong_kim_lien', N'phường'),
 (235, 1, N'Phường Đống Đa', 'phuong_dong_da', N'phường'),
 (256, 1, N'Phường Hai Bà Trưng', 'phuong_hai_ba_trung', N'phường'),
 (283, 1, N'Phường Vĩnh Tuy', 'phuong_vinh_tuy', N'phường'),
 (292, 1, N'Phường Bạch Mai', 'phuong_bach_mai', N'phường'),
 (301, 1, N'Phường Vĩnh Hưng', 'phuong_vinh_hung', N'phường'),
 (316, 1, N'Phường Định Công', 'phuong_dinh_cong', N'phường'),
 (322, 1, N'Phường Tương Mai', 'phuong_tuong_mai', N'phường'),
 (328, 1, N'Phường Lĩnh Nam', 'phuong_linh_nam', N'phường'),
 (331, 1, N'Phường Hoàng Mai', 'phuong_hoang_mai', N'phường'),
 (337, 1, N'Phường Hoàng Liệt', 'phuong_hoang_liet', N'phường'),
 (340, 1, N'Phường Yên Sở', 'phuong_yen_so', N'phường'),
 (352, 1, N'Phường Phương Liệt', 'phuong_phuong_liet', N'phường'),
 (364, 1, N'Phường Khương Đình', 'phuong_khuong_dinh', N'phường'),
 (367, 1, N'Phường Thanh Xuân', 'phuong_thanh_xuan', N'phường'),
 (376, 1, N'Xã Sóc Sơn', 'xa_soc_son', N'xã'),
 (382, 1, N'Xã Kim Anh', 'xa_kim_anh', N'xã'),
 (385, 1, N'Xã Trung Giã', 'xa_trung_gia', N'xã'),
 (430, 1, N'Xã Đa Phúc', 'xa_da_phuc', N'xã'),
 (433, 1, N'Xã Nội Bài', 'xa_noi_bai', N'xã'),
 (454, 1, N'Xã Đông Anh', 'xa_dong_anh', N'xã'),
 (466, 1, N'Xã Phúc Thịnh', 'xa_phuc_thinh', N'xã'),
 (475, 1, N'Xã Thư Lâm', 'xa_thu_lam', N'xã'),
 (493, 1, N'Xã Thiên Lộc', 'xa_thien_loc', N'xã'),
 (508, 1, N'Xã Vĩnh Thanh', 'xa_vinh_thanh', N'xã'),
 (541, 1, N'Xã Phù Đổng', 'xa_phu_dong', N'xã'),
 (562, 1, N'Xã Thuận An', 'xa_thuan_an', N'xã'),
 (565, 1, N'Xã Gia Lâm', 'xa_gia_lam', N'xã'),
 (577, 1, N'Xã Bát Tràng', 'xa_bat_trang', N'xã'),
 (592, 1, N'Phường Từ Liêm', 'phuong_tu_liem', N'phường'),
 (598, 1, N'Phường Thượng Cát', 'phuong_thuong_cat', N'phường'),
 (602, 1, N'Phường Đông Ngạc', 'phuong_dong_ngac', N'phường'),
 (611, 1, N'Phường Xuân Đỉnh', 'phuong_xuan_dinh', N'phường'),
 (613, 1, N'Phường Tây Tựu', 'phuong_tay_tuu', N'phường'),
 (619, 1, N'Phường Phú Diễn', 'phuong_phu_dien', N'phường'),
 (622, 1, N'Phường Xuân Phương', 'phuong_xuan_phuong', N'phường'),
 (634, 1, N'Phường Tây Mỗ', 'phuong_tay_mo', N'phường'),
 (637, 1, N'Phường Đại Mỗ', 'phuong_dai_mo', N'phường'),
 (640, 1, N'Xã Thanh Trì', 'xa_thanh_tri', N'xã'),
 (643, 1, N'Phường Thanh Liệt', 'phuong_thanh_liet', N'phường'),
 (664, 1, N'Xã Đại Thanh', 'xa_dai_thanh', N'xã'),
 (679, 1, N'Xã Ngọc Hồi', 'xa_ngoc_hoi', N'xã'),
 (685, 1, N'Xã Nam Phù', 'xa_nam_phu', N'xã'),
 (691, 8, N'Phường Hà Giang 2', 'phuong_ha_giang_2', N'phường'),
 (694, 8, N'Phường Hà Giang 1', 'phuong_ha_giang_1', N'phường'),
 (700, 8, N'Xã Ngọc Đường', 'xa_ngoc_duong', N'xã'),
 (706, 8, N'Xã Phú Linh', 'xa_phu_linh', N'xã'),
 (715, 8, N'Xã Lũng Cú', 'xa_lung_cu', N'xã'),
 (721, 8, N'Xã Đồng Văn', 'xa_dong_van', N'xã'),
 (733, 8, N'Xã Sà Phìn', 'xa_sa_phin', N'xã'),
 (745, 8, N'Xã Phố Bảng', 'xa_pho_bang', N'xã'),
 (763, 8, N'Xã Lũng Phìn', 'xa_lung_phin', N'xã'),
 (769, 8, N'Xã Mèo Vạc', 'xa_meo_vac', N'xã'),
 (778, 8, N'Xã Sơn Vĩ', 'xa_son_vi', N'xã'),
 (787, 8, N'Xã Sủng Máng', 'xa_sung_mang', N'xã'),
 (802, 8, N'Xã Khâu Vai', 'xa_khau_vai', N'xã'),
 (808, 8, N'Xã Tát Ngà', 'xa_tat_nga', N'xã'),
 (817, 8, N'Xã Niêm Sơn', 'xa_niem_son', N'xã'),
 (820, 8, N'Xã Yên Minh', 'xa_yen_minh', N'xã'),
 (829, 8, N'Xã Thắng Mố', 'xa_thang_mo', N'xã'),
 (832, 8, N'Xã Bạch Đích', 'xa_bach_dich', N'xã'),
 (847, 8, N'Xã Mậu Duệ', 'xa_mau_due', N'xã'),
 (859, 8, N'Xã Ngọc Long', 'xa_ngoc_long', N'xã'),
 (865, 8, N'Xã Đường Thượng', 'xa_duong_thuong', N'xã'),
 (871, 8, N'Xã Du Già', 'xa_du_gia', N'xã'),
 (874, 8, N'Xã Quản Bạ', 'xa_quan_ba', N'xã'),
 (883, 8, N'Xã Cán Tỷ', 'xa_can_ty', N'xã'),
 (889, 8, N'Xã Nghĩa Thuận', 'xa_nghia_thuan', N'xã'),
 (892, 8, N'Xã Tùng Vài', 'xa_tung_vai', N'xã'),
 (901, 8, N'Xã Lùng Tám', 'xa_lung_tam', N'xã'),
 (913, 8, N'Xã Vị Xuyên', 'xa_vi_xuyen', N'xã'),
 (919, 8, N'Xã Minh Tân', 'xa_minh_tan', N'xã'),
 (922, 8, N'Xã Thuận Hoà', 'xa_thuan_hoa', N'xã'),
 (925, 8, N'Xã Tùng Bá', 'xa_tung_ba', N'xã'),
 (928, 8, N'Xã Thanh Thủy', 'xa_thanh_thuy', N'xã'),
 (937, 8, N'Xã Lao Chải', 'xa_lao_chai', N'xã'),
 (952, 8, N'Xã Cao Bồ', 'xa_cao_bo', N'xã'),
 (958, 8, N'Xã Thượng Sơn', 'xa_thuong_son', N'xã'),
 (967, 8, N'Xã Việt Lâm', 'xa_viet_lam', N'xã'),
 (970, 8, N'Xã Linh Hồ', 'xa_linh_ho', N'xã'),
 (976, 8, N'Xã Bạch Ngọc', 'xa_bach_ngoc', N'xã'),
 (982, 8, N'Xã Minh Sơn', 'xa_minh_son', N'xã'),
 (985, 8, N'Xã Giáp Trung', 'xa_giap_trung', N'xã'),
 (991, 8, N'Xã Bắc Mê', 'xa_bac_me', N'xã'),
 (994, 8, N'Xã Minh Ngọc', 'xa_minh_ngoc', N'xã'),
 (1006, 8, N'Xã Yên Cường', 'xa_yen_cuong', N'xã'),
 (1012, 8, N'Xã Đường Hồng', 'xa_duong_hong', N'xã'),
 (1021, 8, N'Xã Hoàng Su Phì', 'xa_hoang_su_phi', N'xã'),
 (1024, 8, N'Xã Bản Máy', 'xa_ban_may', N'xã'),
 (1033, 8, N'Xã Thàng Tín', 'xa_thang_tin', N'xã'),
 (1051, 8, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (1057, 8, N'Xã Pờ Ly Ngài', 'xa_po_ly_ngai', N'xã'),
 (1075, 8, N'Xã Nậm Dịch', 'xa_nam_dich', N'xã'),
 (1084, 8, N'Xã Hồ Thầu', 'xa_ho_thau', N'xã'),
 (1090, 8, N'Xã Thông Nguyên', 'xa_thong_nguyen', N'xã'),
 (1096, 8, N'Xã Pà Vầy Sủ', 'xa_pa_vay_su', N'xã'),
 (1108, 8, N'Xã Xín Mần', 'xa_xin_man', N'xã'),
 (1117, 8, N'Xã Trung Thịnh', 'xa_trung_thinh', N'xã'),
 (1141, 8, N'Xã Nấm Dẩn', 'xa_nam_dan', N'xã'),
 (1144, 8, N'Xã Quảng Nguyên', 'xa_quang_nguyen', N'xã'),
 (1147, 8, N'Xã Khuôn Lùng', 'xa_khuon_lung', N'xã'),
 (1153, 8, N'Xã Bắc Quang', 'xa_bac_quang', N'xã'),
 (1156, 8, N'Xã Vĩnh Tuy', 'xa_vinh_tuy', N'xã'),
 (1165, 8, N'Xã Đồng Tâm', 'xa_dong_tam', N'xã'),
 (1171, 8, N'Xã Tân Quang', 'xa_tan_quang', N'xã'),
 (1180, 8, N'Xã Bằng Hành', 'xa_bang_hanh', N'xã'),
 (1192, 8, N'Xã Liên Hiệp', 'xa_lien_hiep', N'xã'),
 (1201, 8, N'Xã Hùng An', 'xa_hung_an', N'xã'),
 (1216, 8, N'Xã Đồng Yên', 'xa_dong_yen', N'xã'),
 (1225, 8, N'Xã Tiên Nguyên', 'xa_tien_nguyen', N'xã'),
 (1234, 8, N'Xã Yên Thành', 'xa_yen_thanh', N'xã'),
 (1237, 8, N'Xã Quang Bình', 'xa_quang_binh', N'xã'),
 (1243, 8, N'Xã Tân Trịnh', 'xa_tan_trinh', N'xã'),
 (1246, 8, N'Xã Bằng Lang', 'xa_bang_lang', N'xã'),
 (1255, 8, N'Xã Xuân Giang', 'xa_xuan_giang', N'xã'),
 (1261, 8, N'Xã Tiên Yên', 'xa_tien_yen', N'xã'),
 (1273, 4, N'Phường Thục Phán', 'phuong_thuc_phan', N'phường'),
 (1279, 4, N'Phường Nùng Trí Cao', 'phuong_nung_tri_cao', N'phường'),
 (1288, 4, N'Phường Tân Giang', 'phuong_tan_giang', N'phường'),
 (1290, 4, N'Xã Bảo Lâm', 'xa_bao_lam', N'xã'),
 (1294, 4, N'Xã Lý Bôn', 'xa_ly_bon', N'xã'),
 (1297, 4, N'Xã Nam Quang', 'xa_nam_quang', N'xã'),
 (1304, 4, N'Xã Quảng Lâm', 'xa_quang_lam', N'xã'),
 (1318, 4, N'Xã Yên Thổ', 'xa_yen_tho', N'xã'),
 (1321, 4, N'Xã Bảo Lạc', 'xa_bao_lac', N'xã'),
 (1324, 4, N'Xã Cốc Pàng', 'xa_coc_pang', N'xã'),
 (1327, 4, N'Xã Cô Ba', 'xa_co_ba', N'xã'),
 (1336, 4, N'Xã Khánh Xuân', 'xa_khanh_xuan', N'xã'),
 (1339, 4, N'Xã Xuân Trường', 'xa_xuan_truong', N'xã'),
 (1351, 4, N'Xã Hưng Đạo', 'xa_hung_dao', N'xã'),
 (1354, 4, N'Xã Huy Giáp', 'xa_huy_giap', N'xã'),
 (1360, 4, N'Xã Sơn Lộ', 'xa_son_lo', N'xã'),
 (1363, 4, N'Xã Thông Nông', 'xa_thong_nong', N'xã'),
 (1366, 4, N'Xã Cần Yên', 'xa_can_yen', N'xã'),
 (1387, 4, N'Xã Thanh Long', 'xa_thanh_long', N'xã'),
 (1392, 4, N'Xã Trường Hà', 'xa_truong_ha', N'xã'),
 (1393, 4, N'Xã Lũng Nặm', 'xa_lung_nam', N'xã'),
 (1414, 4, N'Xã Tổng Cọt', 'xa_tong_cot', N'xã'),
 (1438, 4, N'Xã Hà Quảng', 'xa_ha_quang', N'xã'),
 (1447, 4, N'Xã Trà Lĩnh', 'xa_tra_linh', N'xã'),
 (1456, 4, N'Xã Quang Hán', 'xa_quang_han', N'xã'),
 (1465, 4, N'Xã Quang Trung', 'xa_quang_trung', N'xã'),
 (1477, 4, N'Xã Trùng Khánh', 'xa_trung_khanh', N'xã'),
 (1489, 4, N'Xã Đình Phong', 'xa_dinh_phong', N'xã'),
 (1501, 4, N'Xã Đàm Thủy', 'xa_dam_thuy', N'xã'),
 (1525, 4, N'Xã Đoài Dương', 'xa_doai_duong', N'xã'),
 (1537, 4, N'Xã Lý Quốc', 'xa_ly_quoc', N'xã'),
 (1552, 4, N'Xã Quang Long', 'xa_quang_long', N'xã'),
 (1558, 4, N'Xã Hạ Lang', 'xa_ha_lang', N'xã'),
 (1561, 4, N'Xã Vinh Quý', 'xa_vinh_quy', N'xã'),
 (1576, 4, N'Xã Quảng Uyên', 'xa_quang_uyen', N'xã'),
 (1594, 4, N'Xã Độc Lập', 'xa_doc_lap', N'xã'),
 (1618, 4, N'Xã Hạnh Phúc', 'xa_hanh_phuc', N'xã'),
 (1636, 4, N'Xã Bế Văn Đàn', 'xa_be_van_dan', N'xã'),
 (1648, 4, N'Xã Phục Hòa', 'xa_phuc_hoa', N'xã'),
 (1654, 4, N'Xã Hòa An', 'xa_hoa_an', N'xã'),
 (1660, 4, N'Xã Nam Tuấn', 'xa_nam_tuan', N'xã'),
 (1699, 4, N'Xã Nguyễn Huệ', 'xa_nguyen_hue', N'xã'),
 (1708, 4, N'Xã Bạch Đằng', 'xa_bach_dang', N'xã'),
 (1726, 4, N'Xã Nguyên Bình', 'xa_nguyen_binh', N'xã'),
 (1729, 4, N'Xã Tĩnh Túc', 'xa_tinh_tuc', N'xã'),
 (1738, 4, N'Xã Ca Thành', 'xa_ca_thanh', N'xã'),
 (1747, 4, N'Xã Minh Tâm', 'xa_minh_tam', N'xã'),
 (1768, 4, N'Xã Phan Thanh', 'xa_phan_thanh', N'xã'),
 (1774, 4, N'Xã Tam Kim', 'xa_tam_kim', N'xã'),
 (1777, 4, N'Xã Thành Công', 'xa_thanh_cong', N'xã'),
 (1786, 4, N'Xã Đông Khê', 'xa_dong_khe', N'xã'),
 (1789, 4, N'Xã Canh Tân', 'xa_canh_tan', N'xã'),
 (1792, 4, N'Xã Kim Đồng', 'xa_kim_dong', N'xã'),
 (1795, 4, N'Xã Minh Khai', 'xa_minh_khai', N'xã'),
 (1807, 4, N'Xã Thạch An', 'xa_thach_an', N'xã'),
 (1822, 4, N'Xã Đức Long', 'xa_duc_long', N'xã'),
 (1840, 19, N'Phường Đức Xuân', 'phuong_duc_xuan', N'phường'),
 (1843, 19, N'Phường Bắc Kạn', 'phuong_bac_kan', N'phường'),
 (1849, 19, N'Xã Phong Quang', 'xa_phong_quang', N'xã'),
 (1864, 19, N'Xã Bằng Thành', 'xa_bang_thanh', N'xã'),
 (1879, 19, N'Xã Cao Minh', 'xa_cao_minh', N'xã'),
 (1882, 19, N'Xã Nghiên Loan', 'xa_nghien_loan', N'xã'),
 (1894, 19, N'Xã Phúc Lộc', 'xa_phuc_loc', N'xã'),
 (1906, 19, N'Xã Ba Bể', 'xa_ba_be', N'xã'),
 (1912, 19, N'Xã Chợ Rã', 'xa_cho_ra', N'xã'),
 (1921, 19, N'Xã Thượng Minh', 'xa_thuong_minh', N'xã'),
 (1933, 19, N'Xã Đồng Phúc', 'xa_dong_phuc', N'xã'),
 (1936, 19, N'Xã Nà Phặc', 'xa_na_phac', N'xã'),
 (1942, 19, N'Xã Bằng Vân', 'xa_bang_van', N'xã'),
 (1954, 19, N'Xã Ngân Sơn', 'xa_ngan_son', N'xã'),
 (1957, 19, N'Xã Thượng Quan', 'xa_thuong_quan', N'xã'),
 (1960, 19, N'Xã Hiệp Lực', 'xa_hiep_luc', N'xã'),
 (1969, 19, N'Xã Phủ Thông', 'xa_phu_thong', N'xã'),
 (1981, 19, N'Xã Vĩnh Thông', 'xa_vinh_thong', N'xã'),
 (2008, 19, N'Xã Cẩm Giàng', 'xa_cam_giang', N'xã'),
 (2014, 19, N'Xã Bạch Thông', 'xa_bach_thong', N'xã'),
 (2020, 19, N'Xã Chợ Đồn', 'xa_cho_don', N'xã'),
 (2026, 19, N'Xã Nam Cường', 'xa_nam_cuong', N'xã'),
 (2038, 19, N'Xã Quảng Bạch', 'xa_quang_bach', N'xã'),
 (2044, 19, N'Xã Yên Thịnh', 'xa_yen_thinh', N'xã'),
 (2071, 19, N'Xã Nghĩa Tá', 'xa_nghia_ta', N'xã'),
 (2083, 19, N'Xã Yên Phong', 'xa_yen_phong', N'xã'),
 (2086, 19, N'Xã Chợ Mới', 'xa_cho_moi', N'xã'),
 (2101, 19, N'Xã Thanh Mai', 'xa_thanh_mai', N'xã'),
 (2104, 19, N'Xã Tân Kỳ', 'xa_tan_ky', N'xã'),
 (2107, 19, N'Xã Thanh Thịnh', 'xa_thanh_thinh', N'xã'),
 (2116, 19, N'Xã Yên Bình', 'xa_yen_binh', N'xã'),
 (2143, 19, N'Xã Văn Lang', 'xa_van_lang', N'xã'),
 (2152, 19, N'Xã Cường Lợi', 'xa_cuong_loi', N'xã'),
 (2155, 19, N'Xã Na Rì', 'xa_na_ri', N'xã'),
 (2176, 19, N'Xã Trần Phú', 'xa_tran_phu', N'xã'),
 (2185, 19, N'Xã Côn Minh', 'xa_con_minh', N'xã'),
 (2191, 19, N'Xã Xuân Dương', 'xa_xuan_duong', N'xã'),
 (2212, 8, N'Phường Nông Tiến', 'phuong_nong_tien', N'phường'),
 (2215, 8, N'Phường Minh Xuân', 'phuong_minh_xuan', N'phường'),
 (2221, 8, N'Xã Nà Hang', 'xa_na_hang', N'xã'),
 (2239, 8, N'Xã Thượng Nông', 'xa_thuong_nong', N'xã'),
 (2245, 8, N'Xã Côn Lôn', 'xa_con_lon', N'xã'),
 (2248, 8, N'Xã Yên Hoa', 'xa_yen_hoa', N'xã'),
 (2260, 8, N'Xã Hồng Thái', 'xa_hong_thai', N'xã'),
 (2266, 8, N'Xã Lâm Bình', 'xa_lam_binh', N'xã'),
 (2269, 8, N'Xã Thượng Lâm', 'xa_thuong_lam', N'xã'),
 (2287, 8, N'Xã Chiêm Hoá', 'xa_chiem_hoa', N'xã'),
 (2296, 8, N'Xã Bình An', 'xa_binh_an', N'xã'),
 (2302, 8, N'Xã Minh Quang', 'xa_minh_quang', N'xã'),
 (2305, 8, N'Xã Trung Hà', 'xa_trung_ha', N'xã'),
 (2308, 8, N'Xã Tân Mỹ', 'xa_tan_my', N'xã'),
 (2317, 8, N'Xã Yên Lập', 'xa_yen_lap', N'xã'),
 (2320, 8, N'Xã Tân An', 'xa_tan_an', N'xã'),
 (2332, 8, N'Xã Kiên Đài', 'xa_kien_dai', N'xã'),
 (2350, 8, N'Xã Kim Bình', 'xa_kim_binh', N'xã'),
 (2353, 8, N'Xã Hoà An', 'xa_hoa_an', N'xã'),
 (2359, 8, N'Xã Tri Phú', 'xa_tri_phu', N'xã'),
 (2365, 8, N'Xã Yên Nguyên', 'xa_yen_nguyen', N'xã'),
 (2374, 8, N'Xã Hàm Yên', 'xa_ham_yen', N'xã'),
 (2380, 8, N'Xã Bạch Xa', 'xa_bach_xa', N'xã'),
 (2392, 8, N'Xã Phù Lưu', 'xa_phu_luu', N'xã'),
 (2398, 8, N'Xã Yên Phú', 'xa_yen_phu', N'xã'),
 (2404, 8, N'Xã Bình Xa', 'xa_binh_xa', N'xã'),
 (2407, 8, N'Xã Thái Sơn', 'xa_thai_son', N'xã'),
 (2419, 8, N'Xã Thái Hoà', 'xa_thai_hoa', N'xã'),
 (2425, 8, N'Xã Hùng Đức', 'xa_hung_duc', N'xã'),
 (2434, 8, N'Xã Lực Hành', 'xa_luc_hanh', N'xã'),
 (2437, 8, N'Xã Kiến Thiết', 'xa_kien_thiet', N'xã'),
 (2449, 8, N'Xã Xuân Vân', 'xa_xuan_van', N'xã'),
 (2455, 8, N'Xã Hùng Lợi', 'xa_hung_loi', N'xã'),
 (2458, 8, N'Xã Trung Sơn', 'xa_trung_son', N'xã'),
 (2470, 8, N'Xã Tân Long', 'xa_tan_long', N'xã'),
 (2473, 8, N'Xã Yên Sơn', 'xa_yen_son', N'xã'),
 (2494, 8, N'Xã Thái Bình', 'xa_thai_binh', N'xã'),
 (2509, 8, N'Phường Mỹ Lâm', 'phuong_my_lam', N'phường'),
 (2512, 8, N'Phường An Tường', 'phuong_an_tuong', N'phường'),
 (2524, 8, N'Phường Bình Thuận', 'phuong_binh_thuan', N'phường'),
 (2530, 8, N'Xã Nhữ Khê', 'xa_nhu_khe', N'xã'),
 (2536, 8, N'Xã Sơn Dương', 'xa_son_duong', N'xã'),
 (2545, 8, N'Xã Tân Trào', 'xa_tan_trao', N'xã'),
 (2548, 8, N'Xã Bình Ca', 'xa_binh_ca', N'xã'),
 (2554, 8, N'Xã Minh Thanh', 'xa_minh_thanh', N'xã'),
 (2572, 8, N'Xã Đông Thọ', 'xa_dong_tho', N'xã'),
 (2578, 8, N'Xã Tân Thanh', 'xa_tan_thanh', N'xã'),
 (2608, 8, N'Xã Hồng Sơn', 'xa_hong_son', N'xã'),
 (2611, 8, N'Xã Phú Lương', 'xa_phu_luong', N'xã'),
 (2620, 8, N'Xã Sơn Thuỷ', 'xa_son_thuy', N'xã'),
 (2623, 8, N'Xã Trường Sinh', 'xa_truong_sinh', N'xã'),
 (2647, 15, N'Phường Lào Cai', 'phuong_lao_cai', N'phường'),
 (2671, 15, N'Phường Cam Đường', 'phuong_cam_duong', N'phường'),
 (2680, 15, N'Xã Hợp Thành', 'xa_hop_thanh', N'xã'),
 (2683, 15, N'Xã Bát Xát', 'xa_bat_xat', N'xã'),
 (2686, 15, N'Xã A Mú Sung', 'xa_a_mu_sung', N'xã'),
 (2695, 15, N'Xã Trịnh Tường', 'xa_trinh_tuong', N'xã'),
 (2701, 15, N'Xã Y Tý', 'xa_y_ty', N'xã'),
 (2707, 15, N'Xã Dền Sáng', 'xa_den_sang', N'xã'),
 (2725, 15, N'Xã Bản Xèo', 'xa_ban_xeo', N'xã'),
 (2728, 15, N'Xã Mường Hum', 'xa_muong_hum', N'xã'),
 (2746, 15, N'Xã Cốc San', 'xa_coc_san', N'xã'),
 (2752, 15, N'Xã Pha Long', 'xa_pha_long', N'xã'),
 (2761, 15, N'Xã Mường Khương', 'xa_muong_khuong', N'xã'),
 (2782, 15, N'Xã Cao Sơn', 'xa_cao_son', N'xã'),
 (2788, 15, N'Xã Bản Lầu', 'xa_ban_lau', N'xã'),
 (2809, 15, N'Xã Si Ma Cai', 'xa_si_ma_cai', N'xã'),
 (2824, 15, N'Xã Sín Chéng', 'xa_sin_cheng', N'xã'),
 (2839, 15, N'Xã Bắc Hà', 'xa_bac_ha', N'xã'),
 (2842, 15, N'Xã Tả Củ Tỷ', 'xa_ta_cu_ty', N'xã'),
 (2848, 15, N'Xã Lùng Phình', 'xa_lung_phinh', N'xã'),
 (2869, 15, N'Xã Bản Liền', 'xa_ban_lien', N'xã'),
 (2890, 15, N'Xã Bảo Nhai', 'xa_bao_nhai', N'xã'),
 (2896, 15, N'Xã Cốc Lầu', 'xa_coc_lau', N'xã'),
 (2902, 15, N'Xã Phong Hải', 'xa_phong_hai', N'xã'),
 (2905, 15, N'Xã Bảo Thắng', 'xa_bao_thang', N'xã'),
 (2908, 15, N'Xã Tằng Loỏng', 'xa_tang_loong', N'xã'),
 (2923, 15, N'Xã Gia Phú', 'xa_gia_phu', N'xã'),
 (2926, 15, N'Xã Xuân Quang', 'xa_xuan_quang', N'xã'),
 (2947, 15, N'Xã Bảo Yên', 'xa_bao_yen', N'xã'),
 (2953, 15, N'Xã Nghĩa Đô', 'xa_nghia_do', N'xã'),
 (2962, 15, N'Xã Xuân Hòa', 'xa_xuan_hoa', N'xã'),
 (2968, 15, N'Xã Thượng Hà', 'xa_thuong_ha', N'xã'),
 (2989, 15, N'Xã Bảo Hà', 'xa_bao_ha', N'xã'),
 (2998, 15, N'Xã Phúc Khánh', 'xa_phuc_khanh', N'xã'),
 (3004, 15, N'Xã Ngũ Chỉ Sơn', 'xa_ngu_chi_son', N'xã'),
 (3006, 15, N'Phường Sa Pa', 'phuong_sa_pa', N'phường'),
 (3013, 15, N'Xã Tả Phìn', 'xa_ta_phin', N'xã'),
 (3037, 15, N'Xã Tả Van', 'xa_ta_van', N'xã'),
 (3043, 15, N'Xã Mường Bo', 'xa_muong_bo', N'xã'),
 (3046, 15, N'Xã Bản Hồ', 'xa_ban_ho', N'xã'),
 (3061, 15, N'Xã Võ Lao', 'xa_vo_lao', N'xã'),
 (3076, 15, N'Xã Nậm Chày', 'xa_nam_chay', N'xã'),
 (3082, 15, N'Xã Văn Bàn', 'xa_van_ban', N'xã'),
 (3085, 15, N'Xã Nậm Xé', 'xa_nam_xe', N'xã'),
 (3091, 15, N'Xã Chiềng Ken', 'xa_chieng_ken', N'xã'),
 (3103, 15, N'Xã Khánh Yên', 'xa_khanh_yen', N'xã'),
 (3106, 15, N'Xã Dương Quỳ', 'xa_duong_quy', N'xã'),
 (3121, 15, N'Xã Minh Lương', 'xa_minh_luong', N'xã'),
 (3127, 11, N'Phường Điện Biên Phủ', 'phuong_dien_bien_phu', N'phường'),
 (3151, 11, N'Phường Mường Lay', 'phuong_muong_lay', N'phường'),
 (3158, 11, N'Xã Sín Thầu', 'xa_sin_thau', N'xã'),
 (3160, 11, N'Xã Mường Nhé', 'xa_muong_nhe', N'xã'),
 (3162, 11, N'Xã Nậm Kè', 'xa_nam_ke', N'xã'),
 (3163, 11, N'Xã Mường Toong', 'xa_muong_toong', N'xã'),
 (3164, 11, N'Xã Quảng Lâm', 'xa_quang_lam', N'xã'),
 (3166, 11, N'Xã Mường Chà', 'xa_muong_cha', N'xã'),
 (3169, 11, N'Xã Nà Hỳ', 'xa_na_hy', N'xã'),
 (3172, 11, N'Xã Na Sang', 'xa_na_sang', N'xã'),
 (3175, 11, N'Xã Chà Tở', 'xa_cha_to', N'xã'),
 (3176, 11, N'Xã Nà Bủng', 'xa_na_bung', N'xã'),
 (3181, 11, N'Xã Mường Tùng', 'xa_muong_tung', N'xã'),
 (3193, 11, N'Xã Pa Ham', 'xa_pa_ham', N'xã'),
 (3194, 11, N'Xã Nậm Nèn', 'xa_nam_nen', N'xã'),
 (3199, 11, N'Xã Si Pa Phìn', 'xa_si_pa_phin', N'xã'),
 (3202, 11, N'Xã Mường Pồn', 'xa_muong_pon', N'xã'),
 (3203, 11, N'Xã Na Son', 'xa_na_son', N'xã'),
 (3208, 11, N'Xã Xa Dung', 'xa_xa_dung', N'xã'),
 (3214, 11, N'Xã Mường Luân', 'xa_muong_luan', N'xã'),
 (3217, 11, N'Xã Tủa Chùa', 'xa_tua_chua', N'xã'),
 (3220, 11, N'Xã Tủa Thàng', 'xa_tua_thang', N'xã'),
 (3226, 11, N'Xã Sín Chải', 'xa_sin_chai', N'xã'),
 (3241, 11, N'Xã Sính Phình', 'xa_sinh_phinh', N'xã'),
 (3244, 11, N'Xã Sáng Nhè', 'xa_sang_nhe', N'xã'),
 (3253, 11, N'Xã Tuần Giáo', 'xa_tuan_giao', N'xã'),
 (3256, 11, N'Xã Mường Ảng', 'xa_muong_ang', N'xã'),
 (3260, 11, N'Xã Pú Nhung', 'xa_pu_nhung', N'xã'),
 (3268, 11, N'Xã Mường Mùn', 'xa_muong_mun', N'xã'),
 (3283, 11, N'Xã Chiềng Sinh', 'xa_chieng_sinh', N'xã'),
 (3295, 11, N'Xã Quài Tở', 'xa_quai_to', N'xã'),
 (3301, 11, N'Xã Búng Lao', 'xa_bung_lao', N'xã'),
 (3313, 11, N'Xã Mường Lạn', 'xa_muong_lan', N'xã'),
 (3316, 11, N'Xã Nà Tấu', 'xa_na_tau', N'xã'),
 (3325, 11, N'Xã Mường Phăng', 'xa_muong_phang', N'xã'),
 (3328, 11, N'Xã Thanh Nưa', 'xa_thanh_nua', N'xã'),
 (3334, 11, N'Phường Mường Thanh', 'phuong_muong_thanh', N'phường'),
 (3349, 11, N'Xã Thanh Yên', 'xa_thanh_yen', N'xã'),
 (3352, 11, N'Xã Thanh An', 'xa_thanh_an', N'xã'),
 (3356, 11, N'Xã Sam Mứn', 'xa_sam_mun', N'xã'),
 (3358, 11, N'Xã Núa Ngam', 'xa_nua_ngam', N'xã'),
 (3368, 11, N'Xã Mường Nhà', 'xa_muong_nha', N'xã'),
 (3370, 11, N'Xã Pu Nhi', 'xa_pu_nhi', N'xã'),
 (3382, 11, N'Xã Phình Giàng', 'xa_phinh_giang', N'xã'),
 (3385, 11, N'Xã Tìa Dình', 'xa_tia_dinh', N'xã'),
 (3388, 12, N'Phường Đoàn Kết', 'phuong_doan_ket', N'phường'),
 (3390, 12, N'Xã Bình Lư', 'xa_binh_lu', N'xã'),
 (3394, 12, N'Xã Sin Suối Hồ', 'xa_sin_suoi_ho', N'xã'),
 (3405, 12, N'Xã Tả Lèng', 'xa_ta_leng', N'xã'),
 (3408, 12, N'Phường Tân Phong', 'phuong_tan_phong', N'phường'),
 (3424, 12, N'Xã Bản Bo', 'xa_ban_bo', N'xã'),
 (3430, 12, N'Xã Khun Há', 'xa_khun_ha', N'xã'),
 (3433, 12, N'Xã Bum Tở', 'xa_bum_to', N'xã'),
 (3434, 12, N'Xã Nậm Hàng', 'xa_nam_hang', N'xã'),
 (3439, 12, N'Xã Thu Lũm', 'xa_thu_lum', N'xã'),
 (3442, 12, N'Xã Pa Ủ', 'xa_pa_u', N'xã'),
 (3445, 12, N'Xã Mường Tè', 'xa_muong_te', N'xã'),
 (3451, 12, N'Xã Mù Cả', 'xa_mu_ca', N'xã'),
 (3460, 12, N'Xã Hua Bum', 'xa_hua_bum', N'xã'),
 (3463, 12, N'Xã Tà Tổng', 'xa_ta_tong', N'xã'),
 (3466, 12, N'Xã Bum Nưa', 'xa_bum_nua', N'xã'),
 (3472, 12, N'Xã Mường Mô', 'xa_muong_mo', N'xã'),
 (3478, 12, N'Xã Sìn Hồ', 'xa_sin_ho', N'xã'),
 (3487, 12, N'Xã Lê Lợi', 'xa_le_loi', N'xã'),
 (3503, 12, N'Xã Pa Tần', 'xa_pa_tan', N'xã'),
 (3508, 12, N'Xã Hồng Thu', 'xa_hong_thu', N'xã'),
 (3517, 12, N'Xã Nậm Tăm', 'xa_nam_tam', N'xã'),
 (3529, 12, N'Xã Tủa Sín Chải', 'xa_tua_sin_chai', N'xã'),
 (3532, 12, N'Xã Pu Sam Cáp', 'xa_pu_sam_cap', N'xã'),
 (3538, 12, N'Xã Nậm Mạ', 'xa_nam_ma', N'xã'),
 (3544, 12, N'Xã Nậm Cuổi', 'xa_nam_cuoi', N'xã'),
 (3549, 12, N'Xã Phong Thổ', 'xa_phong_tho', N'xã'),
 (3562, 12, N'Xã Sì Lở Lầu', 'xa_si_lo_lau', N'xã'),
 (3571, 12, N'Xã Dào San', 'xa_dao_san', N'xã'),
 (3583, 12, N'Xã Khổng Lào', 'xa_khong_lao', N'xã'),
 (3595, 12, N'Xã Than Uyên', 'xa_than_uyen', N'xã'),
 (3598, 12, N'Xã Tân Uyên', 'xa_tan_uyen', N'xã'),
 (3601, 12, N'Xã Mường Khoa', 'xa_muong_khoa', N'xã'),
 (3613, 12, N'Xã Nậm Sỏ', 'xa_nam_so', N'xã'),
 (3616, 12, N'Xã Pắc Ta', 'xa_pac_ta', N'xã'),
 (3618, 12, N'Xã Mường Than', 'xa_muong_than', N'xã'),
 (3637, 12, N'Xã Mường Kim', 'xa_muong_kim', N'xã'),
 (3640, 12, N'Xã Khoen On', 'xa_khoen_on', N'xã'),
 (3646, 14, N'Phường Tô Hiệu', 'phuong_to_hieu', N'phường'),
 (3664, 14, N'Phường Chiềng An', 'phuong_chieng_an', N'phường'),
 (3670, 14, N'Phường Chiềng Cơi', 'phuong_chieng_coi', N'phường'),
 (3679, 14, N'Phường Chiềng Sinh', 'phuong_chieng_sinh', N'phường'),
 (3688, 14, N'Xã Mường Chiên', 'xa_muong_chien', N'xã'),
 (3694, 14, N'Xã Mường Giôn', 'xa_muong_gion', N'xã'),
 (3703, 14, N'Xã Quỳnh Nhai', 'xa_quynh_nhai', N'xã'),
 (3712, 14, N'Xã Mường Sại', 'xa_muong_sai', N'xã'),
 (3721, 14, N'Xã Thuận Châu', 'xa_thuan_chau', N'xã'),
 (3724, 14, N'Xã Bình Thuận', 'xa_binh_thuan', N'xã'),
 (3727, 14, N'Xã Mường É', 'xa_muong_e', N'xã'),
 (3754, 14, N'Xã Chiềng La', 'xa_chieng_la', N'xã'),
 (3757, 14, N'Xã Mường Khiêng', 'xa_muong_khieng', N'xã'),
 (3760, 14, N'Xã Mường Bám', 'xa_muong_bam', N'xã'),
 (3763, 14, N'Xã Long Hẹ', 'xa_long_he', N'xã'),
 (3781, 14, N'Xã Co Mạ', 'xa_co_ma', N'xã'),
 (3784, 14, N'Xã Nậm Lầu', 'xa_nam_lau', N'xã'),
 (3799, 14, N'Xã Muổi Nọi', 'xa_muoi_noi', N'xã'),
 (3808, 14, N'Xã Mường La', 'xa_muong_la', N'xã'),
 (3814, 14, N'Xã Chiềng Lao', 'xa_chieng_lao', N'xã'),
 (3820, 14, N'Xã Ngọc Chiến', 'xa_ngoc_chien', N'xã'),
 (3847, 14, N'Xã Mường Bú', 'xa_muong_bu', N'xã'),
 (3850, 14, N'Xã Chiềng Hoa', 'xa_chieng_hoa', N'xã'),
 (3856, 14, N'Xã Bắc Yên', 'xa_bac_yen', N'xã'),
 (3862, 14, N'Xã Xím Vàng', 'xa_xim_vang', N'xã'),
 (3868, 14, N'Xã Tà Xùa', 'xa_ta_xua', N'xã'),
 (3871, 14, N'Xã Pắc Ngà', 'xa_pac_nga', N'xã'),
 (3880, 14, N'Xã Tạ Khoa', 'xa_ta_khoa', N'xã'),
 (3892, 14, N'Xã Chiềng Sại', 'xa_chieng_sai', N'xã'),
 (3901, 14, N'Xã Suối Tọ', 'xa_suoi_to', N'xã'),
 (3907, 14, N'Xã Mường Cơi', 'xa_muong_coi', N'xã'),
 (3910, 14, N'Xã Phù Yên', 'xa_phu_yen', N'xã'),
 (3922, 14, N'Xã Gia Phù', 'xa_gia_phu', N'xã'),
 (3943, 14, N'Xã Mường Bang', 'xa_muong_bang', N'xã'),
 (3958, 14, N'Xã Tường Hạ', 'xa_tuong_ha', N'xã'),
 (3961, 14, N'Xã Kim Bon', 'xa_kim_bon', N'xã'),
 (3970, 14, N'Xã Tân Phong', 'xa_tan_phong', N'xã'),
 (3979, 14, N'Phường Mộc Sơn', 'phuong_moc_son', N'phường'),
 (3980, 14, N'Phường Mộc Châu', 'phuong_moc_chau', N'phường'),
 (3982, 14, N'Phường Thảo Nguyên', 'phuong_thao_nguyen', N'phường'),
 (3985, 14, N'Xã Chiềng Sơn', 'xa_chieng_son', N'xã'),
 (3997, 14, N'Xã Tân Yên', 'xa_tan_yen', N'xã'),
 (4000, 14, N'Xã Đoàn Kết', 'xa_doan_ket', N'xã'),
 (4006, 14, N'Xã Song Khủa', 'xa_song_khua', N'xã'),
 (4018, 14, N'Xã Tô Múa', 'xa_to_mua', N'xã'),
 (4033, 14, N'Phường Vân Sơn', 'phuong_van_son', N'phường'),
 (4045, 14, N'Xã Lóng Sập', 'xa_long_sap', N'xã'),
 (4048, 14, N'Xã Vân Hồ', 'xa_van_ho', N'xã'),
 (4057, 14, N'Xã Xuân Nha', 'xa_xuan_nha', N'xã'),
 (4075, 14, N'Xã Yên Châu', 'xa_yen_chau', N'xã'),
 (4078, 14, N'Xã Chiềng Hặc', 'xa_chieng_hac', N'xã'),
 (4087, 14, N'Xã Yên Sơn', 'xa_yen_son', N'xã'),
 (4096, 14, N'Xã Lóng Phiêng', 'xa_long_phieng', N'xã'),
 (4099, 14, N'Xã Phiêng Khoài', 'xa_phieng_khoai', N'xã'),
 (4105, 14, N'Xã Mai Sơn', 'xa_mai_son', N'xã'),
 (4108, 14, N'Xã Chiềng Sung', 'xa_chieng_sung', N'xã'),
 (4117, 14, N'Xã Mường Chanh', 'xa_muong_chanh', N'xã'),
 (4123, 14, N'Xã Chiềng Mung', 'xa_chieng_mung', N'xã'),
 (4132, 14, N'Xã Chiềng Mai', 'xa_chieng_mai', N'xã'),
 (4136, 14, N'Xã Tà Hộc', 'xa_ta_hoc', N'xã'),
 (4144, 14, N'Xã Phiêng Cằm', 'xa_phieng_cam', N'xã'),
 (4159, 14, N'Xã Phiêng Pằn', 'xa_phieng_pan', N'xã'),
 (4168, 14, N'Xã Sông Mã', 'xa_song_ma', N'xã'),
 (4171, 14, N'Xã Bó Sinh', 'xa_bo_sinh', N'xã'),
 (4183, 14, N'Xã Mường Lầm', 'xa_muong_lam', N'xã'),
 (4186, 14, N'Xã Nậm Ty', 'xa_nam_ty', N'xã'),
 (4195, 14, N'Xã Chiềng Sơ', 'xa_chieng_so', N'xã'),
 (4204, 14, N'Xã Chiềng Khoong', 'xa_chieng_khoong', N'xã'),
 (4210, 14, N'Xã Huổi Một', 'xa_huoi_mot', N'xã'),
 (4219, 14, N'Xã Mường Hung', 'xa_muong_hung', N'xã'),
 (4222, 14, N'Xã Chiềng Khương', 'xa_chieng_khuong', N'xã'),
 (4228, 14, N'Xã Púng Bánh', 'xa_pung_banh', N'xã'),
 (4231, 14, N'Xã Sốp Cộp', 'xa_sop_cop', N'xã'),
 (4240, 14, N'Xã Mường Lèo', 'xa_muong_leo', N'xã'),
 (4246, 14, N'Xã Mường Lạn', 'xa_muong_lan', N'xã'),
 (4252, 15, N'Phường Yên Bái', 'phuong_yen_bai', N'phường'),
 (4273, 15, N'Phường Nam Cường', 'phuong_nam_cuong', N'phường'),
 (4279, 15, N'Phường Văn Phú', 'phuong_van_phu', N'phường'),
 (4288, 15, N'Phường Nghĩa Lộ', 'phuong_nghia_lo', N'phường'),
 (4303, 15, N'Xã Lục Yên', 'xa_luc_yen', N'xã'),
 (4309, 15, N'Xã Lâm Thượng', 'xa_lam_thuong', N'xã'),
 (4336, 15, N'Xã Tân Lĩnh', 'xa_tan_linh', N'xã'),
 (4342, 15, N'Xã Khánh Hòa', 'xa_khanh_hoa', N'xã'),
 (4345, 15, N'Xã Mường Lai', 'xa_muong_lai', N'xã'),
 (4363, 15, N'Xã Phúc Lợi', 'xa_phuc_loi', N'xã'),
 (4375, 15, N'Xã Mậu A', 'xa_mau_a', N'xã'),
 (4381, 15, N'Xã Lâm Giang', 'xa_lam_giang', N'xã'),
 (4387, 15, N'Xã Châu Quế', 'xa_chau_que', N'xã'),
 (4399, 15, N'Xã Đông Cuông', 'xa_dong_cuong', N'xã'),
 (4402, 15, N'Xã Phong Dụ Hạ', 'xa_phong_du_ha', N'xã'),
 (4423, 15, N'Xã Phong Dụ Thượng', 'xa_phong_du_thuong', N'xã'),
 (4429, 15, N'Xã Tân Hợp', 'xa_tan_hop', N'xã'),
 (4441, 15, N'Xã Xuân Ái', 'xa_xuan_ai', N'xã'),
 (4450, 15, N'Xã Mỏ Vàng', 'xa_mo_vang', N'xã'),
 (4456, 15, N'Xã Mù Cang Chải', 'xa_mu_cang_chai', N'xã'),
 (4462, 15, N'Xã Nậm Có', 'xa_nam_co', N'xã'),
 (4465, 15, N'Xã Khao Mang', 'xa_khao_mang', N'xã'),
 (4474, 15, N'Xã Lao Chải', 'xa_lao_chai', N'xã'),
 (4489, 15, N'Xã Chế Tạo', 'xa_che_tao', N'xã'),
 (4492, 15, N'Xã Púng Luông', 'xa_pung_luong', N'xã'),
 (4498, 15, N'Xã Trấn Yên', 'xa_tran_yen', N'xã'),
 (4531, 15, N'Xã Quy Mông', 'xa_quy_mong', N'xã'),
 (4537, 15, N'Xã Lương Thịnh', 'xa_luong_thinh', N'xã'),
 (4543, 15, N'Phường Âu Lâu', 'phuong_au_lau', N'phường'),
 (4564, 15, N'Xã Việt Hồng', 'xa_viet_hong', N'xã'),
 (4576, 15, N'Xã Hưng Khánh', 'xa_hung_khanh', N'xã'),
 (4585, 15, N'Xã Hạnh Phúc', 'xa_hanh_phuc', N'xã'),
 (4603, 15, N'Xã Tà Xi Láng', 'xa_ta_xi_lang', N'xã'),
 (4606, 15, N'Xã Trạm Tấu', 'xa_tram_tau', N'xã'),
 (4609, 15, N'Xã Phình Hồ', 'xa_phinh_ho', N'xã'),
 (4630, 15, N'Xã Tú Lệ', 'xa_tu_le', N'xã'),
 (4636, 15, N'Xã Gia Hội', 'xa_gia_hoi', N'xã'),
 (4651, 15, N'Xã Sơn Lương', 'xa_son_luong', N'xã'),
 (4660, 15, N'Xã Liên Sơn', 'xa_lien_son', N'xã'),
 (4663, 15, N'Phường Trung Tâm', 'phuong_trung_tam', N'phường'),
 (4672, 15, N'Xã Văn Chấn', 'xa_van_chan', N'xã'),
 (4681, 15, N'Phường Cầu Thia', 'phuong_cau_thia', N'phường'),
 (4693, 15, N'Xã Cát Thịnh', 'xa_cat_thinh', N'xã'),
 (4699, 15, N'Xã Chấn Thịnh', 'xa_chan_thinh', N'xã'),
 (4705, 15, N'Xã Thượng Bằng La', 'xa_thuong_bang_la', N'xã'),
 (4711, 15, N'Xã Nghĩa Tâm', 'xa_nghia_tam', N'xã'),
 (4714, 15, N'Xã Yên Bình', 'xa_yen_binh', N'xã'),
 (4717, 15, N'Xã Thác Bà', 'xa_thac_ba', N'xã'),
 (4726, 15, N'Xã Cảm Nhân', 'xa_cam_nhan', N'xã'),
 (4744, 15, N'Xã Yên Thành', 'xa_yen_thanh', N'xã'),
 (4750, 15, N'Xã Bảo Ái', 'xa_bao_ai', N'xã'),
 (4792, 25, N'Phường Tân Hòa', 'phuong_tan_hoa', N'phường'),
 (4795, 25, N'Phường Hòa Bình', 'phuong_hoa_binh', N'phường'),
 (4828, 25, N'Phường Thống Nhất', 'phuong_thong_nhat', N'phường'),
 (4831, 25, N'Xã Đà Bắc', 'xa_da_bac', N'xã'),
 (4846, 25, N'Xã Đức Nhàn', 'xa_duc_nhan', N'xã'),
 (4849, 25, N'Xã Tân Pheo', 'xa_tan_pheo', N'xã'),
 (4873, 25, N'Xã Quy Đức', 'xa_quy_duc', N'xã'),
 (4876, 25, N'Xã Cao Sơn', 'xa_cao_son', N'xã'),
 (4891, 25, N'Xã Tiền Phong', 'xa_tien_phong', N'xã'),
 (4894, 25, N'Phường Kỳ Sơn', 'phuong_ky_son', N'phường'),
 (4897, 25, N'Xã Thịnh Minh', 'xa_thinh_minh', N'xã'),
 (4924, 25, N'Xã Lương Sơn', 'xa_luong_son', N'xã'),
 (4930, 1, N'Xã Yên Xuân', 'xa_yen_xuan', N'xã'),
 (4960, 25, N'Xã Liên Sơn', 'xa_lien_son', N'xã'),
 (4978, 25, N'Xã Kim Bôi', 'xa_kim_boi', N'xã'),
 (4990, 25, N'Xã Nật Sơn', 'xa_nat_son', N'xã'),
 (5014, 25, N'Xã Mường Động', 'xa_muong_dong', N'xã'),
 (5047, 25, N'Xã Cao Dương', 'xa_cao_duong', N'xã'),
 (5068, 25, N'Xã Hợp Kim', 'xa_hop_kim', N'xã'),
 (5086, 25, N'Xã Dũng Tiến', 'xa_dung_tien', N'xã'),
 (5089, 25, N'Xã Cao Phong', 'xa_cao_phong', N'xã'),
 (5092, 25, N'Xã Thung Nai', 'xa_thung_nai', N'xã'),
 (5116, 25, N'Xã Mường Thàng', 'xa_muong_thang', N'xã'),
 (5128, 25, N'Xã Tân Lạc', 'xa_tan_lac', N'xã'),
 (5134, 25, N'Xã Mường Hoa', 'xa_muong_hoa', N'xã'),
 (5152, 25, N'Xã Vân Sơn', 'xa_van_son', N'xã'),
 (5158, 25, N'Xã Mường Bi', 'xa_muong_bi', N'xã'),
 (5191, 25, N'Xã Toàn Thắng', 'xa_toan_thang', N'xã'),
 (5200, 25, N'Xã Mai Châu', 'xa_mai_chau', N'xã'),
 (5206, 25, N'Xã Tân Mai', 'xa_tan_mai', N'xã'),
 (5212, 25, N'Xã Pà Cò', 'xa_pa_co', N'xã'),
 (5245, 25, N'Xã Bao La', 'xa_bao_la', N'xã'),
 (5251, 25, N'Xã Mai Hạ', 'xa_mai_ha', N'xã'),
 (5266, 25, N'Xã Lạc Sơn', 'xa_lac_son', N'xã'),
 (5287, 25, N'Xã Mường Vang', 'xa_muong_vang', N'xã'),
 (5290, 25, N'Xã Nhân Nghĩa', 'xa_nhan_nghia', N'xã'),
 (5293, 25, N'Xã Thượng Cốc', 'xa_thuong_coc', N'xã'),
 (5305, 25, N'Xã Yên Phú', 'xa_yen_phu', N'xã'),
 (5323, 25, N'Xã Quyết Thắng', 'xa_quyet_thang', N'xã'),
 (5329, 25, N'Xã Ngọc Sơn', 'xa_ngoc_son', N'xã'),
 (5347, 25, N'Xã Đại Đồng', 'xa_dai_dong', N'xã'),
 (5353, 25, N'Xã Yên Thủy', 'xa_yen_thuy', N'xã'),
 (5362, 25, N'Xã Lạc Lương', 'xa_lac_luong', N'xã'),
 (5386, 25, N'Xã Yên Trị', 'xa_yen_tri', N'xã'),
 (5392, 25, N'Xã Lạc Thủy', 'xa_lac_thuy', N'xã'),
 (5395, 25, N'Xã An Nghĩa', 'xa_an_nghia', N'xã'),
 (5425, 25, N'Xã An Bình', 'xa_an_binh', N'xã'),
 (5443, 19, N'Phường Phan Đình Phùng', 'phuong_phan_dinh_phung', N'phường'),
 (5455, 19, N'Phường Quyết Thắng', 'phuong_quyet_thang', N'phường'),
 (5467, 19, N'Phường Gia Sàng', 'phuong_gia_sang', N'phường'),
 (5482, 19, N'Phường Quan Triều', 'phuong_quan_trieu', N'phường'),
 (5488, 19, N'Xã Đại Phúc', 'xa_dai_phuc', N'xã'),
 (5500, 19, N'Phường Tích Lương', 'phuong_tich_luong', N'phường'),
 (5503, 19, N'Xã Tân Cương', 'xa_tan_cuong', N'xã'),
 (5518, 19, N'Phường Sông Công', 'phuong_song_cong', N'phường'),
 (5528, 19, N'Phường Bách Quang', 'phuong_bach_quang', N'phường'),
 (5533, 19, N'Phường Bá Xuyên', 'phuong_ba_xuyen', N'phường'),
 (5542, 19, N'Xã Lam Vỹ', 'xa_lam_vy', N'xã'),
 (5551, 19, N'Xã Kim Phượng', 'xa_kim_phuong', N'xã'),
 (5563, 19, N'Xã Phượng Tiến', 'xa_phuong_tien', N'xã'),
 (5569, 19, N'Xã Định Hóa', 'xa_dinh_hoa', N'xã'),
 (5581, 19, N'Xã Trung Hội', 'xa_trung_hoi', N'xã'),
 (5587, 19, N'Xã Bình Yên', 'xa_binh_yen', N'xã'),
 (5602, 19, N'Xã Phú Đình', 'xa_phu_dinh', N'xã'),
 (5605, 19, N'Xã Bình Thành', 'xa_binh_thanh', N'xã'),
 (5611, 19, N'Xã Phú Lương', 'xa_phu_luong', N'xã'),
 (5620, 19, N'Xã Yên Trạch', 'xa_yen_trach', N'xã'),
 (5632, 19, N'Xã Hợp Thành', 'xa_hop_thanh', N'xã'),
 (5641, 19, N'Xã Vô Tranh', 'xa_vo_tranh', N'xã'),
 (5662, 19, N'Xã Trại Cau', 'xa_trai_cau', N'xã'),
 (5665, 19, N'Xã Văn Lăng', 'xa_van_lang', N'xã'),
 (5674, 19, N'Xã Quang Sơn', 'xa_quang_son', N'xã'),
 (5680, 19, N'Xã Văn Hán', 'xa_van_han', N'xã'),
 (5692, 19, N'Xã Đồng Hỷ', 'xa_dong_hy', N'xã'),
 (5707, 19, N'Xã Nam Hòa', 'xa_nam_hoa', N'xã'),
 (5710, 19, N'Phường Linh Sơn', 'phuong_linh_son', N'phường'),
 (5716, 19, N'Xã Võ Nhai', 'xa_vo_nhai', N'xã'),
 (5719, 19, N'Xã Sảng Mộc', 'xa_sang_moc', N'xã'),
 (5722, 19, N'Xã Nghinh Tường', 'xa_nghinh_tuong', N'xã'),
 (5725, 19, N'Xã Thần Sa', 'xa_than_sa', N'xã'),
 (5740, 19, N'Xã La Hiên', 'xa_la_hien', N'xã'),
 (5746, 19, N'Xã Tràng Xá', 'xa_trang_xa', N'xã'),
 (5755, 19, N'Xã Dân Tiến', 'xa_dan_tien', N'xã'),
 (5773, 19, N'Xã Phú Xuyên', 'xa_phu_xuyen', N'xã'),
 (5776, 19, N'Xã Đức Lương', 'xa_duc_luong', N'xã'),
 (5788, 19, N'Xã Phú Lạc', 'xa_phu_lac', N'xã'),
 (5800, 19, N'Xã Phú Thịnh', 'xa_phu_thinh', N'xã'),
 (5809, 19, N'Xã An Khánh', 'xa_an_khanh', N'xã'),
 (5818, 19, N'Xã La Bằng', 'xa_la_bang', N'xã'),
 (5830, 19, N'Xã Đại Từ', 'xa_dai_tu', N'xã'),
 (5845, 19, N'Xã Vạn Phú', 'xa_van_phu', N'xã'),
 (5851, 19, N'Xã Quân Chu', 'xa_quan_chu', N'xã'),
 (5857, 19, N'Phường Phúc Thuận', 'phuong_phuc_thuan', N'phường'),
 (5860, 19, N'Phường Phổ Yên', 'phuong_pho_yen', N'phường'),
 (5881, 19, N'Xã Thành Công', 'xa_thanh_cong', N'xã'),
 (5890, 19, N'Phường Vạn Xuân', 'phuong_van_xuan', N'phường'),
 (5899, 19, N'Phường Trung Thành', 'phuong_trung_thanh', N'phường'),
 (5908, 19, N'Xã Phú Bình', 'xa_phu_binh', N'xã'),
 (5917, 19, N'Xã Tân Khánh', 'xa_tan_khanh', N'xã'),
 (5923, 19, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (5941, 19, N'Xã Điềm Thụy', 'xa_diem_thuy', N'xã'),
 (5953, 19, N'Xã Kha Sơn', 'xa_kha_son', N'xã'),
 (5977, 20, N'Phường Đông Kinh', 'phuong_dong_kinh', N'phường'),
 (5983, 20, N'Phường Lương Văn Tri', 'phuong_luong_van_tri', N'phường'),
 (5986, 20, N'Phường Tam Thanh', 'phuong_tam_thanh', N'phường'),
 (6001, 20, N'Xã Đoàn Kết', 'xa_doan_ket', N'xã'),
 (6004, 20, N'Xã Quốc Khánh', 'xa_quoc_khanh', N'xã'),
 (6019, 20, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (6037, 20, N'Xã Kháng Chiến', 'xa_khang_chien', N'xã'),
 (6040, 20, N'Xã Thất Khê', 'xa_that_khe', N'xã'),
 (6046, 20, N'Xã Tràng Định', 'xa_trang_dinh', N'xã'),
 (6058, 20, N'Xã Quốc Việt', 'xa_quoc_viet', N'xã'),
 (6073, 20, N'Xã Hoa Thám', 'xa_hoa_tham', N'xã'),
 (6076, 20, N'Xã Quý Hòa', 'xa_quy_hoa', N'xã'),
 (6079, 20, N'Xã Hồng Phong', 'xa_hong_phong', N'xã'),
 (6085, 20, N'Xã Thiện Hòa', 'xa_thien_hoa', N'xã'),
 (6091, 20, N'Xã Thiện Thuật', 'xa_thien_thuat', N'xã'),
 (6103, 20, N'Xã Thiện Long', 'xa_thien_long', N'xã'),
 (6112, 20, N'Xã Bình Gia', 'xa_binh_gia', N'xã'),
 (6115, 20, N'Xã Tân Văn', 'xa_tan_van', N'xã'),
 (6124, 20, N'Xã Na Sầm', 'xa_na_sam', N'xã'),
 (6148, 20, N'Xã Thụy Hùng', 'xa_thuy_hung', N'xã'),
 (6151, 20, N'Xã Hội Hoan', 'xa_hoi_hoan', N'xã'),
 (6154, 20, N'Xã Văn Lãng', 'xa_van_lang', N'xã'),
 (6172, 20, N'Xã Hoàng Văn Thụ', 'xa_hoang_van_thu', N'xã'),
 (6184, 20, N'Xã Đồng Đăng', 'xa_dong_dang', N'xã'),
 (6187, 20, N'Phường Kỳ Lừa', 'phuong_ky_lua', N'phường'),
 (6196, 20, N'Xã Ba Sơn', 'xa_ba_son', N'xã'),
 (6211, 20, N'Xã Cao Lộc', 'xa_cao_loc', N'xã'),
 (6220, 20, N'Xã Công Sơn', 'xa_cong_son', N'xã'),
 (6253, 20, N'Xã Văn Quan', 'xa_van_quan', N'xã'),
 (6280, 20, N'Xã Điềm He', 'xa_diem_he', N'xã'),
 (6286, 20, N'Xã Khánh Khê', 'xa_khanh_khe', N'xã'),
 (6298, 20, N'Xã Yên Phúc', 'xa_yen_phuc', N'xã'),
 (6313, 20, N'Xã Tri Lễ', 'xa_tri_le', N'xã'),
 (6316, 20, N'Xã Tân Đoàn', 'xa_tan_doan', N'xã'),
 (6325, 20, N'xã Bắc Sơn', 'xa_bac_son', N'xã'),
 (6337, 20, N'Xã Tân Tri', 'xa_tan_tri', N'xã'),
 (6349, 20, N'Xã Hưng Vũ', 'xa_hung_vu', N'xã'),
 (6364, 20, N'Xã Vũ Lễ', 'xa_vu_le', N'xã'),
 (6367, 20, N'Xã Vũ Lăng', 'xa_vu_lang', N'xã'),
 (6376, 20, N'Xã Nhất Hòa', 'xa_nhat_hoa', N'xã'),
 (6385, 20, N'Xã Hữu Lũng', 'xa_huu_lung', N'xã'),
 (6391, 20, N'Xã Yên Bình', 'xa_yen_binh', N'xã'),
 (6400, 20, N'Xã Hữu Liên', 'xa_huu_lien', N'xã'),
 (6415, 20, N'Xã Vân Nham', 'xa_van_nham', N'xã'),
 (6427, 20, N'Xã Cai Kinh', 'xa_cai_kinh', N'xã'),
 (6436, 20, N'Xã Thiện Tân', 'xa_thien_tan', N'xã'),
 (6445, 20, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (6457, 20, N'Xã Tuấn Sơn', 'xa_tuan_son', N'xã'),
 (6463, 20, N'Xã Chi Lăng', 'xa_chi_lang', N'xã'),
 (6475, 20, N'Xã Bằng Mạc', 'xa_bang_mac', N'xã'),
 (6481, 20, N'Xã Chiến Thắng', 'xa_chien_thang', N'xã'),
 (6496, 20, N'Xã Nhân Lý', 'xa_nhan_ly', N'xã'),
 (6505, 20, N'Xã Vạn Linh', 'xa_van_linh', N'xã'),
 (6517, 20, N'Xã Quan Sơn', 'xa_quan_son', N'xã'),
 (6526, 20, N'Xã Na Dương', 'xa_na_duong', N'xã'),
 (6529, 20, N'Xã Lộc Bình', 'xa_loc_binh', N'xã'),
 (6541, 20, N'Xã Mẫu Sơn', 'xa_mau_son', N'xã'),
 (6565, 20, N'Xã Khuất Xá', 'xa_khuat_xa', N'xã'),
 (6577, 20, N'Xã Thống Nhất', 'xa_thong_nhat', N'xã'),
 (6601, 20, N'Xã Lợi Bác', 'xa_loi_bac', N'xã'),
 (6607, 20, N'Xã Xuân Dương', 'xa_xuan_duong', N'xã'),
 (6613, 20, N'Xã Đình Lập', 'xa_dinh_lap', N'xã'),
 (6616, 20, N'Xã Thái Bình', 'xa_thai_binh', N'xã'),
 (6625, 20, N'Xã Kiên Mộc', 'xa_kien_moc', N'xã'),
 (6637, 20, N'Xã Châu Sơn', 'xa_chau_son', N'xã'),
 (6652, 22, N'Phường Hà Tu', 'phuong_ha_tu', N'phường'),
 (6658, 22, N'Phường Cao Xanh', 'phuong_cao_xanh', N'phường'),
 (6661, 22, N'Phường Việt Hưng', 'phuong_viet_hung', N'phường'),
 (6673, 22, N'Phường Bãi Cháy', 'phuong_bai_chay', N'phường'),
 (6676, 22, N'Phường Hà Lầm', 'phuong_ha_lam', N'phường'),
 (6685, 22, N'Phường Hồng Gai', 'phuong_hong_gai', N'phường'),
 (6688, 22, N'Phường Hạ Long', 'phuong_ha_long', N'phường'),
 (6706, 22, N'Phường Tuần Châu', 'phuong_tuan_chau', N'phường'),
 (6709, 22, N'Phường Móng Cái 2', 'phuong_mong_cai_2', N'phường'),
 (6712, 22, N'Phường Móng Cái 1', 'phuong_mong_cai_1', N'phường'),
 (6724, 22, N'Xã Hải Sơn', 'xa_hai_son', N'xã'),
 (6733, 22, N'Xã Hải Ninh', 'xa_hai_ninh', N'xã'),
 (6736, 22, N'Phường Móng Cái 3', 'phuong_mong_cai_3', N'phường'),
 (6757, 22, N'Xã Vĩnh Thực', 'xa_vinh_thuc', N'xã'),
 (6760, 22, N'Phường Mông Dương', 'phuong_mong_duong', N'phường'),
 (6778, 22, N'Phường Quang Hanh', 'phuong_quang_hanh', N'phường'),
 (6781, 22, N'Phường Cửa Ông', 'phuong_cua_ong', N'phường'),
 (6793, 22, N'Phường Cẩm Phả', 'phuong_cam_pha', N'phường'),
 (6799, 22, N'Xã Hải Hòa', 'xa_hai_hoa', N'xã'),
 (6811, 22, N'Phường Uông Bí', 'phuong_uong_bi', N'phường'),
 (6820, 22, N'Phường Vàng Danh', 'phuong_vang_danh', N'phường'),
 (6832, 22, N'Phường Yên Tử', 'phuong_yen_tu', N'phường'),
 (6838, 22, N'Xã Bình Liêu', 'xa_binh_lieu', N'xã'),
 (6841, 22, N'Xã Hoành Mô', 'xa_hoanh_mo', N'xã'),
 (6856, 22, N'Xã Lục Hồn', 'xa_luc_hon', N'xã'),
 (6862, 22, N'Xã Tiên Yên', 'xa_tien_yen', N'xã'),
 (6874, 22, N'Xã Điền Xá', 'xa_dien_xa', N'xã'),
 (6877, 22, N'Xã Đông Ngũ', 'xa_dong_ngu', N'xã'),
 (6886, 22, N'Xã Hải Lạng', 'xa_hai_lang', N'xã'),
 (6895, 22, N'Xã Đầm Hà', 'xa_dam_ha', N'xã'),
 (6913, 22, N'Xã Quảng Tân', 'xa_quang_tan', N'xã'),
 (6922, 22, N'Xã Quảng Hà', 'xa_quang_ha', N'xã'),
 (6931, 22, N'Xã Quảng Đức', 'xa_quang_duc', N'xã'),
 (6946, 22, N'Xã Đường Hoa', 'xa_duong_hoa', N'xã'),
 (6967, 22, N'Xã Cái Chiên', 'xa_cai_chien', N'xã'),
 (6970, 22, N'Xã Ba Chẽ', 'xa_ba_che', N'xã'),
 (6979, 22, N'Xã Kỳ Thượng', 'xa_ky_thuong', N'xã'),
 (6985, 22, N'Xã Lương Minh', 'xa_luong_minh', N'xã'),
 (6994, 22, N'Đặc khu Vân Đồn', 'dac_khu_van_don', N'đặc khu'),
 (7030, 22, N'Phường Hoành Bồ', 'phuong_hoanh_bo', N'phường'),
 (7054, 22, N'Xã Quảng La', 'xa_quang_la', N'xã'),
 (7060, 22, N'Xã Thống Nhất', 'xa_thong_nhat', N'xã'),
 (7069, 22, N'Phường Mạo Khê', 'phuong_mao_khe', N'phường'),
 (7081, 22, N'Phường Bình Khê', 'phuong_binh_khe', N'phường'),
 (7090, 22, N'Phường An Sinh', 'phuong_an_sinh', N'phường'),
 (7093, 22, N'Phường Đông Triều', 'phuong_dong_trieu', N'phường'),
 (7114, 22, N'Phường Hoàng Quế', 'phuong_hoang_que', N'phường'),
 (7132, 22, N'Phường Quảng Yên', 'phuong_quang_yen', N'phường'),
 (7135, 22, N'Phường Đông Mai', 'phuong_dong_mai', N'phường'),
 (7147, 22, N'Phường Hiệp Hòa', 'phuong_hiep_hoa', N'phường'),
 (7168, 22, N'Phường Hà An', 'phuong_ha_an', N'phường'),
 (7180, 22, N'Phường Liên Hòa', 'phuong_lien_hoa', N'phường'),
 (7183, 22, N'Phường Phong Cốc', 'phuong_phong_coc', N'phường'),
 (7192, 22, N'Đặc khu Cô Tô', 'dac_khu_co_to', N'đặc khu'),
 (7210, 24, N'Phường Bắc Giang', 'phuong_bac_giang', N'phường'),
 (7228, 24, N'Phường Đa Mai', 'phuong_da_mai', N'phường'),
 (7246, 24, N'Xã Xuân Lương', 'xa_xuan_luong', N'xã'),
 (7264, 24, N'Xã Tam Tiến', 'xa_tam_tien', N'xã'),
 (7282, 24, N'Xã Đồng Kỳ', 'xa_dong_ky', N'xã'),
 (7288, 24, N'Xã Yên Thế', 'xa_yen_the', N'xã'),
 (7294, 24, N'Xã Bố Hạ', 'xa_bo_ha', N'xã'),
 (7306, 24, N'Xã Nhã Nam', 'xa_nha_nam', N'xã'),
 (7330, 24, N'Xã Phúc Hòa', 'xa_phuc_hoa', N'xã'),
 (7333, 24, N'Xã Quang Trung', 'xa_quang_trung', N'xã'),
 (7339, 24, N'Xã Tân Yên', 'xa_tan_yen', N'xã'),
 (7351, 24, N'Xã Ngọc Thiện', 'xa_ngoc_thien', N'xã'),
 (7375, 24, N'Xã Lạng Giang', 'xa_lang_giang', N'xã'),
 (7381, 24, N'Xã Tiên Lục', 'xa_tien_luc', N'xã'),
 (7399, 24, N'Xã Kép', 'xa_kep', N'xã'),
 (7420, 24, N'Xã Mỹ Thái', 'xa_my_thai', N'xã'),
 (7432, 24, N'Xã Tân Dĩnh', 'xa_tan_dinh', N'xã'),
 (7444, 24, N'Xã Lục Nam', 'xa_luc_nam', N'xã'),
 (7450, 24, N'Xã Đông Phú', 'xa_dong_phu', N'xã'),
 (7462, 24, N'Xã Bảo Đài', 'xa_bao_dai', N'xã'),
 (7486, 24, N'Xã Nghĩa Phương', 'xa_nghia_phuong', N'xã'),
 (7489, 24, N'Xã Trường Sơn', 'xa_truong_son', N'xã'),
 (7492, 24, N'Xã Lục Sơn', 'xa_luc_son', N'xã'),
 (7498, 24, N'Xã Bắc Lũng', 'xa_bac_lung', N'xã'),
 (7519, 24, N'Xã Cẩm Lý', 'xa_cam_ly', N'xã'),
 (7525, 24, N'Phường Chũ', 'phuong_chu', N'phường'),
 (7531, 24, N'Xã Tân Sơn', 'xa_tan_son', N'xã'),
 (7534, 24, N'Xã Sa Lý', 'xa_sa_ly', N'xã'),
 (7537, 24, N'Xã Biên Sơn', 'xa_bien_son', N'xã'),
 (7543, 24, N'Xã Sơn Hải', 'xa_son_hai', N'xã'),
 (7552, 24, N'Xã Kiên Lao', 'xa_kien_lao', N'xã'),
 (7573, 24, N'Xã Biển Động', 'xa_bien_dong', N'xã'),
 (7582, 24, N'Xã Lục Ngạn', 'xa_luc_ngan', N'xã'),
 (7594, 24, N'Xã Đèo Gia', 'xa_deo_gia', N'xã'),
 (7603, 24, N'Xã Nam Dương', 'xa_nam_duong', N'xã'),
 (7612, 24, N'Phường Phượng Sơn', 'phuong_phuong_son', N'phường'),
 (7615, 24, N'Xã Sơn Động', 'xa_son_dong', N'xã'),
 (7616, 24, N'Xã Tây Yên Tử', 'xa_tay_yen_tu', N'xã'),
 (7621, 24, N'Xã Vân Sơn', 'xa_van_son', N'xã'),
 (7627, 24, N'Xã Đại Sơn', 'xa_dai_son', N'xã'),
 (7642, 24, N'Xã Yên Định', 'xa_yen_dinh', N'xã'),
 (7654, 24, N'Xã An Lạc', 'xa_an_lac', N'xã'),
 (7663, 24, N'Xã Tuấn Đạo', 'xa_tuan_dao', N'xã'),
 (7672, 24, N'Xã Dương Hưu', 'xa_duong_huu', N'xã'),
 (7681, 24, N'Phường Yên Dũng', 'phuong_yen_dung', N'phường'),
 (7682, 24, N'Phường Tân An', 'phuong_tan_an', N'phường'),
 (7696, 24, N'Phường Tiền Phong', 'phuong_tien_phong', N'phường'),
 (7699, 24, N'Phường Tân Tiến', 'phuong_tan_tien', N'phường'),
 (7735, 24, N'Xã Đồng Việt', 'xa_dong_viet', N'xã'),
 (7738, 24, N'Phường Cảnh Thụy', 'phuong_canh_thuy', N'phường'),
 (7774, 24, N'Phường Tự Lạn', 'phuong_tu_lan', N'phường'),
 (7777, 24, N'Phường Việt Yên', 'phuong_viet_yen', N'phường'),
 (7795, 24, N'Phường Nếnh', 'phuong_nenh', N'phường'),
 (7798, 24, N'Phường Vân Hà', 'phuong_van_ha', N'phường'),
 (7822, 24, N'Xã Hoàng Vân', 'xa_hoang_van', N'xã'),
 (7840, 24, N'Xã Hiệp Hoà', 'xa_hiep_hoa', N'xã'),
 (7864, 24, N'Xã Hợp Thịnh', 'xa_hop_thinh', N'xã'),
 (7870, 24, N'Xã Xuân Cẩm', 'xa_xuan_cam', N'xã'),
 (7894, 25, N'Phường Nông Trang', 'phuong_nong_trang', N'phường'),
 (7900, 25, N'Phường Việt Trì', 'phuong_viet_tri', N'phường'),
 (7909, 25, N'Phường Thanh Miếu', 'phuong_thanh_mieu', N'phường'),
 (7918, 25, N'Phường Vân Phú', 'phuong_van_phu', N'phường'),
 (7942, 25, N'Phường Phú Thọ', 'phuong_phu_tho', N'phường'),
 (7948, 25, N'Phường Âu Cơ', 'phuong_au_co', N'phường'),
 (7954, 25, N'Phường Phong Châu', 'phuong_phong_chau', N'phường'),
 (7969, 25, N'Xã Đoan Hùng', 'xa_doan_hung', N'xã'),
 (7996, 25, N'Xã Bằng Luân', 'xa_bang_luan', N'xã'),
 (7999, 25, N'Xã Chí Đám', 'xa_chi_dam', N'xã'),
 (8023, 25, N'Xã Tây Cốc', 'xa_tay_coc', N'xã'),
 (8038, 25, N'Xã Chân Mộng', 'xa_chan_mong', N'xã'),
 (8053, 25, N'Xã Hạ Hòa', 'xa_ha_hoa', N'xã'),
 (8071, 25, N'Xã Đan Thượng', 'xa_dan_thuong', N'xã'),
 (8110, 25, N'Xã Hiền Lương', 'xa_hien_luong', N'xã'),
 (8113, 25, N'Xã Yên Kỳ', 'xa_yen_ky', N'xã'),
 (8134, 25, N'Xã Văn Lang', 'xa_van_lang', N'xã'),
 (8143, 25, N'Xã Vĩnh Chân', 'xa_vinh_chan', N'xã'),
 (8152, 25, N'Xã Thanh Ba', 'xa_thanh_ba', N'xã'),
 (8173, 25, N'Xã Quảng Yên', 'xa_quang_yen', N'xã'),
 (8203, 25, N'Xã Hoàng Cương', 'xa_hoang_cuong', N'xã'),
 (8209, 25, N'Xã Đông Thành', 'xa_dong_thanh', N'xã'),
 (8218, 25, N'Xã Chí Tiên', 'xa_chi_tien', N'xã'),
 (8227, 25, N'Xã Liên Minh', 'xa_lien_minh', N'xã'),
 (8230, 25, N'Xã Phù Ninh', 'xa_phu_ninh', N'xã'),
 (8236, 25, N'Xã Phú Mỹ', 'xa_phu_my', N'xã'),
 (8245, 25, N'Xã Trạm Thản', 'xa_tram_than', N'xã'),
 (8254, 25, N'Xã Dân Chủ', 'xa_dan_chu', N'xã'),
 (8275, 25, N'Xã Bình Phú', 'xa_binh_phu', N'xã'),
 (8290, 25, N'Xã Yên Lập', 'xa_yen_lap', N'xã'),
 (8296, 25, N'Xã Sơn Lương', 'xa_son_luong', N'xã'),
 (8305, 25, N'Xã Xuân Viên', 'xa_xuan_vien', N'xã'),
 (8311, 25, N'Xã Trung Sơn', 'xa_trung_son', N'xã'),
 (8323, 25, N'Xã Thượng Long', 'xa_thuong_long', N'xã'),
 (8338, 25, N'Xã Minh Hòa', 'xa_minh_hoa', N'xã'),
 (8341, 25, N'Xã Cẩm Khê', 'xa_cam_khe', N'xã'),
 (8344, 25, N'Xã Tiên Lương', 'xa_tien_luong', N'xã'),
 (8377, 25, N'Xã Vân Bán', 'xa_van_ban', N'xã'),
 (8398, 25, N'Xã Phú Khê', 'xa_phu_khe', N'xã'),
 (8416, 25, N'Xã Hùng Việt', 'xa_hung_viet', N'xã'),
 (8431, 25, N'Xã Đồng Lương', 'xa_dong_luong', N'xã'),
 (8434, 25, N'Xã Tam Nông', 'xa_tam_nong', N'xã'),
 (8443, 25, N'Xã Hiền Quan', 'xa_hien_quan', N'xã'),
 (8467, 25, N'Xã Vạn Xuân', 'xa_van_xuan', N'xã'),
 (8479, 25, N'Xã Thọ Văn', 'xa_tho_van', N'xã'),
 (8494, 25, N'Xã Lâm Thao', 'xa_lam_thao', N'xã'),
 (8500, 25, N'Xã Xuân Lũng', 'xa_xuan_lung', N'xã'),
 (8515, 25, N'Xã Hy Cương', 'xa_hy_cuong', N'xã'),
 (8521, 25, N'Xã Phùng Nguyên', 'xa_phung_nguyen', N'xã'),
 (8527, 25, N'Xã Bản Nguyên', 'xa_ban_nguyen', N'xã'),
 (8542, 25, N'Xã Thanh Sơn', 'xa_thanh_son', N'xã'),
 (8545, 25, N'Xã Thu Cúc', 'xa_thu_cuc', N'xã'),
 (8560, 25, N'Xã Lai Đồng', 'xa_lai_dong', N'xã'),
 (8566, 25, N'Xã Tân Sơn', 'xa_tan_son', N'xã'),
 (8584, 25, N'Xã Võ Miếu', 'xa_vo_mieu', N'xã'),
 (8590, 25, N'Xã Xuân Đài', 'xa_xuan_dai', N'xã'),
 (8593, 25, N'Xã Minh Đài', 'xa_minh_dai', N'xã'),
 (8611, 25, N'Xã Văn Miếu', 'xa_van_mieu', N'xã'),
 (8614, 25, N'Xã Cự Đồng', 'xa_cu_dong', N'xã'),
 (8620, 25, N'Xã Long Cốc', 'xa_long_coc', N'xã'),
 (8632, 25, N'Xã Hương Cần', 'xa_huong_can', N'xã'),
 (8635, 25, N'Xã Khả Cửu', 'xa_kha_cuu', N'xã'),
 (8656, 25, N'Xã Yên Sơn', 'xa_yen_son', N'xã'),
 (8662, 25, N'Xã Đào Xá', 'xa_dao_xa', N'xã'),
 (8674, 25, N'Xã Thanh Thủy', 'xa_thanh_thuy', N'xã'),
 (8686, 25, N'Xã Tu Vũ', 'xa_tu_vu', N'xã'),
 (8707, 25, N'Phường Vĩnh Yên', 'phuong_vinh_yen', N'phường'),
 (8716, 25, N'Phường Vĩnh Phúc', 'phuong_vinh_phuc', N'phường'),
 (8740, 25, N'Phường Phúc Yên', 'phuong_phuc_yen', N'phường'),
 (8746, 25, N'Phường Xuân Hòa', 'phuong_xuan_hoa', N'phường'),
 (8761, 25, N'Xã Lập Thạch', 'xa_lap_thach', N'xã'),
 (8770, 25, N'Xã Hợp Lý', 'xa_hop_ly', N'xã'),
 (8773, 25, N'Xã Yên Lãng', 'xa_yen_lang', N'xã'),
 (8782, 25, N'Xã Hải Lựu', 'xa_hai_luu', N'xã'),
 (8788, 25, N'Xã Thái Hòa', 'xa_thai_hoa', N'xã'),
 (8812, 25, N'Xã Liên Hòa', 'xa_lien_hoa', N'xã'),
 (8824, 25, N'Xã Tam Sơn', 'xa_tam_son', N'xã'),
 (8842, 25, N'Xã Tiên Lữ', 'xa_tien_lu', N'xã'),
 (8848, 25, N'Xã Sông Lô', 'xa_song_lo', N'xã'),
 (8866, 25, N'Xã Sơn Đông', 'xa_son_dong', N'xã'),
 (8869, 25, N'Xã Tam Dương', 'xa_tam_duong', N'xã'),
 (8872, 25, N'Xã Tam Dương Bắc', 'xa_tam_duong_bac', N'xã'),
 (8896, 25, N'Xã Hoàng An', 'xa_hoang_an', N'xã'),
 (8905, 25, N'Xã Hội Thịnh', 'xa_hoi_thinh', N'xã'),
 (8911, 25, N'Xã Tam Đảo', 'xa_tam_dao', N'xã'),
 (8914, 25, N'Xã Đạo Trù', 'xa_dao_tru', N'xã');

INSERT INTO #Wards (Code, ProvinceCode, Name, Codename, DivisionType) VALUES
 (8923, 25, N'Xã Đại Đình', 'xa_dai_dinh', N'xã'),
 (8935, 25, N'Xã Bình Nguyên', 'xa_binh_nguyen', N'xã'),
 (8944, 25, N'Xã Bình Tuyền', 'xa_binh_tuyen', N'xã'),
 (8950, 25, N'Xã Bình Xuyên', 'xa_binh_xuyen', N'xã'),
 (8971, 25, N'Xã Xuân Lãng', 'xa_xuan_lang', N'xã'),
 (8974, 1, N'Xã Quang Minh', 'xa_quang_minh', N'xã'),
 (8980, 1, N'Xã Yên Lãng', 'xa_yen_lang', N'xã'),
 (8995, 1, N'Xã Tiến Thắng', 'xa_tien_thang', N'xã'),
 (9022, 1, N'Xã Mê Linh', 'xa_me_linh', N'xã'),
 (9025, 25, N'Xã Yên Lạc', 'xa_yen_lac', N'xã'),
 (9040, 25, N'Xã Tề Lỗ', 'xa_te_lo', N'xã'),
 (9043, 25, N'Xã Tam Hồng', 'xa_tam_hong', N'xã'),
 (9052, 25, N'Xã Nguyệt Đức', 'xa_nguyet_duc', N'xã'),
 (9064, 25, N'Xã Liên Châu', 'xa_lien_chau', N'xã'),
 (9076, 25, N'Xã Vĩnh Tường', 'xa_vinh_tuong', N'xã'),
 (9079, 25, N'Xã Vĩnh An', 'xa_vinh_an', N'xã'),
 (9100, 25, N'Xã Vĩnh Hưng', 'xa_vinh_hung', N'xã'),
 (9106, 25, N'Xã Vĩnh Thành', 'xa_vinh_thanh', N'xã'),
 (9112, 25, N'Xã Thổ Tang', 'xa_tho_tang', N'xã'),
 (9154, 25, N'Xã Vĩnh Phú', 'xa_vinh_phu', N'xã'),
 (9169, 24, N'Phường Vũ Ninh', 'phuong_vu_ninh', N'phường'),
 (9187, 24, N'Phường Kinh Bắc', 'phuong_kinh_bac', N'phường'),
 (9190, 24, N'Phường Võ Cường', 'phuong_vo_cuong', N'phường'),
 (9193, 24, N'Xã Yên Phong', 'xa_yen_phong', N'xã'),
 (9202, 24, N'Xã Tam Giang', 'xa_tam_giang', N'xã'),
 (9205, 24, N'Xã Yên Trung', 'xa_yen_trung', N'xã'),
 (9208, 24, N'Xã Tam Đa', 'xa_tam_da', N'xã'),
 (9238, 24, N'Xã Văn Môn', 'xa_van_mon', N'xã'),
 (9247, 24, N'Phường Quế Võ', 'phuong_que_vo', N'phường'),
 (9253, 24, N'Phường Nhân Hòa', 'phuong_nhan_hoa', N'phường'),
 (9265, 24, N'Phường Phương Liễu', 'phuong_phuong_lieu', N'phường'),
 (9286, 24, N'Phường Nam Sơn', 'phuong_nam_son', N'phường'),
 (9292, 24, N'Xã Phù Lãng', 'xa_phu_lang', N'xã'),
 (9295, 24, N'Phường Bồng Lai', 'phuong_bong_lai', N'phường'),
 (9301, 24, N'Phường Đào Viên', 'phuong_dao_vien', N'phường'),
 (9313, 24, N'Xã Chi Lăng', 'xa_chi_lang', N'xã'),
 (9319, 24, N'Xã Tiên Du', 'xa_tien_du', N'xã'),
 (9325, 24, N'Phường Hạp Lĩnh', 'phuong_hap_linh', N'phường'),
 (9334, 24, N'Xã Liên Bão', 'xa_lien_bao', N'xã'),
 (9340, 24, N'Xã Đại Đồng', 'xa_dai_dong', N'xã'),
 (9343, 24, N'Xã Tân Chi', 'xa_tan_chi', N'xã'),
 (9349, 24, N'Xã Phật Tích', 'xa_phat_tich', N'xã'),
 (9367, 24, N'Phường Từ Sơn', 'phuong_tu_son', N'phường'),
 (9370, 24, N'Phường Tam Sơn', 'phuong_tam_son', N'phường'),
 (9379, 24, N'Phường Phù Khê', 'phuong_phu_khe', N'phường'),
 (9385, 24, N'Phường Đồng Nguyên', 'phuong_dong_nguyen', N'phường'),
 (9400, 24, N'Phường Thuận Thành', 'phuong_thuan_thanh', N'phường'),
 (9409, 24, N'Phường Mão Điền', 'phuong_mao_dien', N'phường'),
 (9427, 24, N'Phường Trí Quả', 'phuong_tri_qua', N'phường'),
 (9430, 24, N'Phường Trạm Lộ', 'phuong_tram_lo', N'phường'),
 (9433, 24, N'Phường Song Liễu', 'phuong_song_lieu', N'phường'),
 (9445, 24, N'Phường Ninh Xá', 'phuong_ninh_xa', N'phường'),
 (9454, 24, N'Xã Gia Bình', 'xa_gia_binh', N'xã'),
 (9466, 24, N'Xã Cao Đức', 'xa_cao_duc', N'xã'),
 (9469, 24, N'Xã Đại Lai', 'xa_dai_lai', N'xã'),
 (9475, 24, N'Xã Nhân Thắng', 'xa_nhan_thang', N'xã'),
 (9487, 24, N'Xã Đông Cứu', 'xa_dong_cuu', N'xã'),
 (9496, 24, N'Xã Lương Tài', 'xa_luong_tai', N'xã'),
 (9499, 24, N'Xã Trung Kênh', 'xa_trung_kenh', N'xã'),
 (9523, 24, N'Xã Trung Chính', 'xa_trung_chinh', N'xã'),
 (9529, 24, N'Xã Lâm Thao', 'xa_lam_thao', N'xã'),
 (9552, 1, N'Phường Kiến Hưng', 'phuong_kien_hung', N'phường'),
 (9556, 1, N'Phường Hà Đông', 'phuong_ha_dong', N'phường'),
 (9562, 1, N'Phường Yên Nghĩa', 'phuong_yen_nghia', N'phường'),
 (9568, 1, N'Phường Phú Lương', 'phuong_phu_luong', N'phường'),
 (9574, 1, N'Phường Sơn Tây', 'phuong_son_tay', N'phường'),
 (9604, 1, N'Phường Tùng Thiện', 'phuong_tung_thien', N'phường'),
 (9616, 1, N'Xã Đoài Phương', 'xa_doai_phuong', N'xã'),
 (9619, 1, N'Xã Quảng Oai', 'xa_quang_oai', N'xã'),
 (9634, 1, N'Xã Cổ Đô', 'xa_co_do', N'xã'),
 (9661, 1, N'Xã Minh Châu', 'xa_minh_chau', N'xã'),
 (9664, 1, N'Xã Vật Lại', 'xa_vat_lai', N'xã'),
 (9676, 1, N'Xã Bất Bạt', 'xa_bat_bat', N'xã'),
 (9694, 1, N'Xã Suối Hai', 'xa_suoi_hai', N'xã'),
 (9700, 1, N'Xã Ba Vì', 'xa_ba_vi', N'xã'),
 (9706, 1, N'Xã Yên Bài', 'xa_yen_bai', N'xã'),
 (9715, 1, N'Xã Phúc Thọ', 'xa_phuc_tho', N'xã'),
 (9739, 1, N'Xã Phúc Lộc', 'xa_phuc_loc', N'xã'),
 (9772, 1, N'Xã Hát Môn', 'xa_hat_mon', N'xã'),
 (9784, 1, N'Xã Đan Phượng', 'xa_dan_phuong', N'xã'),
 (9787, 1, N'Xã Liên Minh', 'xa_lien_minh', N'xã'),
 (9817, 1, N'Xã Ô Diên', 'xa_o_dien', N'xã'),
 (9832, 1, N'Xã Hoài Đức', 'xa_hoai_duc', N'xã'),
 (9856, 1, N'Xã Dương Hòa', 'xa_duong_hoa', N'xã'),
 (9871, 1, N'Xã Sơn Đồng', 'xa_son_dong', N'xã'),
 (9877, 1, N'Xã An Khánh', 'xa_an_khanh', N'xã'),
 (9886, 1, N'Phường Dương Nội', 'phuong_duong_noi', N'phường'),
 (9895, 1, N'Xã Quốc Oai', 'xa_quoc_oai', N'xã'),
 (9910, 1, N'Xã Kiều Phú', 'xa_kieu_phu', N'xã'),
 (9931, 1, N'Xã Hưng Đạo', 'xa_hung_dao', N'xã'),
 (9952, 1, N'Xã Phú Cát', 'xa_phu_cat', N'xã'),
 (9955, 1, N'Xã Thạch Thất', 'xa_thach_that', N'xã'),
 (9982, 1, N'Xã Hạ Bằng', 'xa_ha_bang', N'xã'),
 (9988, 1, N'Xã Hòa Lạc', 'xa_hoa_lac', N'xã'),
 (10003, 1, N'Xã Tây Phương', 'xa_tay_phuong', N'xã'),
 (10015, 1, N'Phường Chương Mỹ', 'phuong_chuong_my', N'phường'),
 (10030, 1, N'Xã Phú Nghĩa', 'xa_phu_nghia', N'xã'),
 (10045, 1, N'Xã Xuân Mai', 'xa_xuan_mai', N'xã'),
 (10072, 1, N'Xã Quảng Bị', 'xa_quang_bi', N'xã'),
 (10081, 1, N'Xã Trần Phú', 'xa_tran_phu', N'xã'),
 (10096, 1, N'Xã Hòa Phú', 'xa_hoa_phu', N'xã'),
 (10114, 1, N'Xã Thanh Oai', 'xa_thanh_oai', N'xã'),
 (10126, 1, N'Xã Bình Minh', 'xa_binh_minh', N'xã'),
 (10144, 1, N'Xã Tam Hưng', 'xa_tam_hung', N'xã'),
 (10180, 1, N'Xã Dân Hòa', 'xa_dan_hoa', N'xã'),
 (10183, 1, N'Xã Thường Tín', 'xa_thuong_tin', N'xã'),
 (10210, 1, N'Xã Hồng Vân', 'xa_hong_van', N'xã'),
 (10231, 1, N'Xã Thượng Phúc', 'xa_thuong_phuc', N'xã'),
 (10237, 1, N'Xã Chương Dương', 'xa_chuong_duong', N'xã'),
 (10273, 1, N'Xã Phú Xuyên', 'xa_phu_xuyen', N'xã'),
 (10279, 1, N'Xã Phượng Dực', 'xa_phuong_duc', N'xã'),
 (10330, 1, N'Xã Chuyên Mỹ', 'xa_chuyen_my', N'xã'),
 (10342, 1, N'Xã Đại Xuyên', 'xa_dai_xuyen', N'xã'),
 (10354, 1, N'Xã Vân Đình', 'xa_van_dinh', N'xã'),
 (10369, 1, N'Xã Ứng Thiên', 'xa_ung_thien', N'xã'),
 (10402, 1, N'Xã Ứng Hòa', 'xa_ung_hoa', N'xã'),
 (10417, 1, N'Xã Hòa Xá', 'xa_hoa_xa', N'xã'),
 (10441, 1, N'Xã Mỹ Đức', 'xa_my_duc', N'xã'),
 (10459, 1, N'Xã Phúc Sơn', 'xa_phuc_son', N'xã'),
 (10465, 1, N'Xã Hồng Sơn', 'xa_hong_son', N'xã'),
 (10489, 1, N'Xã Hương Sơn', 'xa_huong_son', N'xã'),
 (10507, 31, N'Phường Thành Đông', 'phuong_thanh_dong', N'phường'),
 (10525, 31, N'Phường Hải Dương', 'phuong_hai_duong', N'phường'),
 (10532, 31, N'Phường Lê Thanh Nghị', 'phuong_le_thanh_nghi', N'phường'),
 (10537, 31, N'Phường Tân Hưng', 'phuong_tan_hung', N'phường'),
 (10543, 31, N'Phường Việt Hòa', 'phuong_viet_hoa', N'phường'),
 (10546, 31, N'Phường Chí Linh', 'phuong_chi_linh', N'phường'),
 (10549, 31, N'Phường Chu Văn An', 'phuong_chu_van_an', N'phường'),
 (10552, 31, N'Phường Nguyễn Trãi', 'phuong_nguyen_trai', N'phường'),
 (10570, 31, N'Phường Trần Hưng Đạo', 'phuong_tran_hung_dao', N'phường'),
 (10573, 31, N'Phường Trần Nhân Tông', 'phuong_tran_nhan_tong', N'phường'),
 (10603, 31, N'Phường Lê Đại Hành', 'phuong_le_dai_hanh', N'phường'),
 (10606, 31, N'Xã Nam Sách', 'xa_nam_sach', N'xã'),
 (10615, 31, N'Xã Hợp Tiến', 'xa_hop_tien', N'xã'),
 (10633, 31, N'Xã Trần Phú', 'xa_tran_phu', N'xã'),
 (10642, 31, N'Xã Thái Tân', 'xa_thai_tan', N'xã'),
 (10645, 31, N'Xã An Phú', 'xa_an_phu', N'xã'),
 (10660, 31, N'Phường Ái Quốc', 'phuong_ai_quoc', N'phường'),
 (10675, 31, N'Phường Kinh Môn', 'phuong_kinh_mon', N'phường'),
 (10678, 31, N'Phường Bắc An Phụ', 'phuong_bac_an_phu', N'phường'),
 (10705, 31, N'Xã Nam An Phụ', 'xa_nam_an_phu', N'xã'),
 (10714, 31, N'Phường Nhị Chiểu', 'phuong_nhi_chieu', N'phường'),
 (10726, 31, N'Phường Phạm Sư Mạnh', 'phuong_pham_su_manh', N'phường'),
 (10729, 31, N'Phường Trần Liễu', 'phuong_tran_lieu', N'phường'),
 (10744, 31, N'Phường Nguyễn Đại Năng', 'phuong_nguyen_dai_nang', N'phường'),
 (10750, 31, N'Xã Phú Thái', 'xa_phu_thai', N'xã'),
 (10756, 31, N'Xã Lai Khê', 'xa_lai_khe', N'xã'),
 (10792, 31, N'Xã An Thành', 'xa_an_thanh', N'xã'),
 (10804, 31, N'Xã Kim Thành', 'xa_kim_thanh', N'xã'),
 (10813, 31, N'Xã Thanh Hà', 'xa_thanh_ha', N'xã'),
 (10816, 31, N'Xã Hà Bắc', 'xa_ha_bac', N'xã'),
 (10837, 31, N'Phường Nam Đồng', 'phuong_nam_dong', N'phường'),
 (10843, 31, N'Xã Hà Nam', 'xa_ha_nam', N'xã'),
 (10846, 31, N'Xã Hà Tây', 'xa_ha_tay', N'xã'),
 (10882, 31, N'Xã Hà Đông', 'xa_ha_dong', N'xã'),
 (10888, 31, N'Xã Cẩm Giang', 'xa_cam_giang', N'xã'),
 (10891, 31, N'Phường Tứ Minh', 'phuong_tu_minh', N'phường'),
 (10903, 31, N'Xã Cẩm Giàng', 'xa_cam_giang', N'xã'),
 (10909, 31, N'Xã Tuệ Tĩnh', 'xa_tue_tinh', N'xã'),
 (10930, 31, N'Xã Mao Điền', 'xa_mao_dien', N'xã'),
 (10945, 31, N'Xã Kẻ Sặt', 'xa_ke_sat', N'xã'),
 (10966, 31, N'Xã Bình Giang', 'xa_binh_giang', N'xã'),
 (10972, 31, N'Xã Đường An', 'xa_duong_an', N'xã'),
 (10993, 31, N'Xã Thượng Hồng', 'xa_thuong_hong', N'xã'),
 (10999, 31, N'Xã Gia Lộc', 'xa_gia_loc', N'xã'),
 (11002, 31, N'Phường Thạch Khôi', 'phuong_thach_khoi', N'phường'),
 (11020, 31, N'Xã Yết Kiêu', 'xa_yet_kieu', N'xã'),
 (11050, 31, N'Xã Gia Phúc', 'xa_gia_phuc', N'xã'),
 (11065, 31, N'Xã Trường Tân', 'xa_truong_tan', N'xã'),
 (11074, 31, N'Xã Tứ Kỳ', 'xa_tu_ky', N'xã'),
 (11086, 31, N'Xã Đại Sơn', 'xa_dai_son', N'xã'),
 (11113, 31, N'Xã Tân Kỳ', 'xa_tan_ky', N'xã'),
 (11131, 31, N'Xã Chí Minh', 'xa_chi_minh', N'xã'),
 (11140, 31, N'Xã Lạc Phượng', 'xa_lac_phuong', N'xã'),
 (11146, 31, N'Xã Nguyên Giáp', 'xa_nguyen_giap', N'xã'),
 (11164, 31, N'Xã Vĩnh Lại', 'xa_vinh_lai', N'xã'),
 (11167, 31, N'Xã Tân An', 'xa_tan_an', N'xã'),
 (11203, 31, N'Xã Ninh Giang', 'xa_ninh_giang', N'xã'),
 (11218, 31, N'Xã Hồng Châu', 'xa_hong_chau', N'xã'),
 (11224, 31, N'Xã Khúc Thừa Dụ', 'xa_khuc_thua_du', N'xã'),
 (11239, 31, N'Xã Thanh Miện', 'xa_thanh_mien', N'xã'),
 (11242, 31, N'Xã Nguyễn Lương Bằng', 'xa_nguyen_luong_bang', N'xã'),
 (11254, 31, N'Xã Bắc Thanh Miện', 'xa_bac_thanh_mien', N'xã'),
 (11257, 31, N'Xã Hải Hưng', 'xa_hai_hung', N'xã'),
 (11284, 31, N'Xã Nam Thanh Miện', 'xa_nam_thanh_mien', N'xã'),
 (11311, 31, N'Phường Hồng Bàng', 'phuong_hong_bang', N'phường'),
 (11329, 31, N'Phường Ngô Quyền', 'phuong_ngo_quyen', N'phường'),
 (11359, 31, N'Phường Gia Viên', 'phuong_gia_vien', N'phường'),
 (11383, 31, N'Phường Lê Chân', 'phuong_le_chan', N'phường'),
 (11407, 31, N'Phường An Biên', 'phuong_an_bien', N'phường'),
 (11411, 31, N'Phường Đông Hải', 'phuong_dong_hai', N'phường'),
 (11413, 31, N'Phường Hải An', 'phuong_hai_an', N'phường'),
 (11443, 31, N'Phường Kiến An', 'phuong_kien_an', N'phường'),
 (11446, 31, N'Phường Phù Liễn', 'phuong_phu_lien', N'phường'),
 (11455, 31, N'Phường Đồ Sơn', 'phuong_do_son', N'phường'),
 (11473, 31, N'Phường Bạch Đằng', 'phuong_bach_dang', N'phường'),
 (11488, 31, N'Phường Lưu Kiếm', 'phuong_luu_kiem', N'phường'),
 (11503, 31, N'Xã Việt Khê', 'xa_viet_khe', N'xã'),
 (11506, 31, N'Phường Lê Ích Mộc', 'phuong_le_ich_moc', N'phường'),
 (11533, 31, N'Phường Hòa Bình', 'phuong_hoa_binh', N'phường'),
 (11542, 31, N'Phường Nam Triệu', 'phuong_nam_trieu', N'phường'),
 (11557, 31, N'Phường Thiên Hương', 'phuong_thien_huong', N'phường'),
 (11560, 31, N'Phường Thủy Nguyên', 'phuong_thuy_nguyen', N'phường'),
 (11581, 31, N'Phường An Dương', 'phuong_an_duong', N'phường'),
 (11593, 31, N'Phường An Phong', 'phuong_an_phong', N'phường'),
 (11602, 31, N'Phường Hồng An', 'phuong_hong_an', N'phường'),
 (11617, 31, N'Phường An Hải', 'phuong_an_hai', N'phường'),
 (11629, 31, N'Xã An Lão', 'xa_an_lao', N'xã'),
 (11635, 31, N'Xã An Trường', 'xa_an_truong', N'xã'),
 (11647, 31, N'Xã An Quang', 'xa_an_quang', N'xã'),
 (11668, 31, N'Xã An Khánh', 'xa_an_khanh', N'xã'),
 (11674, 31, N'Xã An Hưng', 'xa_an_hung', N'xã'),
 (11680, 31, N'Xã Kiến Thụy', 'xa_kien_thuy', N'xã'),
 (11689, 31, N'Phường Hưng Đạo', 'phuong_hung_dao', N'phường'),
 (11692, 31, N'Phường Dương Kinh', 'phuong_duong_kinh', N'phường'),
 (11713, 31, N'Xã Nghi Dương', 'xa_nghi_duong', N'xã'),
 (11725, 31, N'Xã Kiến Minh', 'xa_kien_minh', N'xã'),
 (11728, 31, N'Xã Kiến Hưng', 'xa_kien_hung', N'xã'),
 (11737, 31, N'Phường Nam Đồ Sơn', 'phuong_nam_do_son', N'phường'),
 (11749, 31, N'Xã Kiến Hải', 'xa_kien_hai', N'xã'),
 (11755, 31, N'Xã Tiên Lãng', 'xa_tien_lang', N'xã'),
 (11761, 31, N'Xã Quyết Thắng', 'xa_quyet_thang', N'xã'),
 (11779, 31, N'Xã Tân Minh', 'xa_tan_minh', N'xã'),
 (11791, 31, N'Xã Tiên Minh', 'xa_tien_minh', N'xã'),
 (11806, 31, N'Xã Chấn Hưng', 'xa_chan_hung', N'xã'),
 (11809, 31, N'Xã Hùng Thắng', 'xa_hung_thang', N'xã'),
 (11824, 31, N'Xã Vĩnh Bảo', 'xa_vinh_bao', N'xã'),
 (11836, 31, N'Xã Vĩnh Thịnh', 'xa_vinh_thinh', N'xã'),
 (11842, 31, N'Xã Vĩnh Thuận', 'xa_vinh_thuan', N'xã'),
 (11848, 31, N'Xã Vĩnh Hòa', 'xa_vinh_hoa', N'xã'),
 (11875, 31, N'Xã Vĩnh Hải', 'xa_vinh_hai', N'xã'),
 (11887, 31, N'Xã Vĩnh Am', 'xa_vinh_am', N'xã'),
 (11911, 31, N'Xã Nguyễn Bỉnh Khiêm', 'xa_nguyen_binh_khiem', N'xã'),
 (11914, 31, N'Đặc khu Cát Hải', 'dac_khu_cat_hai', N'đặc khu'),
 (11948, 31, N'Đặc khu Bạch Long Vĩ', 'dac_khu_bach_long_vi', N'đặc khu'),
 (11953, 33, N'Phường Phố Hiến', 'phuong_pho_hien', N'phường'),
 (11977, 33, N'Xã Tân Hưng', 'xa_tan_hung', N'xã'),
 (11980, 33, N'Phường Hồng Châu', 'phuong_hong_chau', N'phường'),
 (11983, 33, N'Phường Sơn Nam', 'phuong_son_nam', N'phường'),
 (11992, 33, N'Xã Lạc Đạo', 'xa_lac_dao', N'xã'),
 (11995, 33, N'Xã Đại Đồng', 'xa_dai_dong', N'xã'),
 (12004, 33, N'Xã Như Quỳnh', 'xa_nhu_quynh', N'xã'),
 (12019, 33, N'Xã Văn Giang', 'xa_van_giang', N'xã'),
 (12025, 33, N'Xã Phụng Công', 'xa_phung_cong', N'xã'),
 (12031, 33, N'Xã Nghĩa Trụ', 'xa_nghia_tru', N'xã'),
 (12049, 33, N'Xã Mễ Sở', 'xa_me_so', N'xã'),
 (12064, 33, N'Xã Nguyễn Văn Linh', 'xa_nguyen_van_linh', N'xã'),
 (12070, 33, N'Xã Hoàn Long', 'xa_hoan_long', N'xã'),
 (12073, 33, N'Xã Yên Mỹ', 'xa_yen_my', N'xã'),
 (12091, 33, N'Xã Việt Yên', 'xa_viet_yen', N'xã'),
 (12103, 33, N'Phường Mỹ Hào', 'phuong_my_hao', N'phường'),
 (12127, 33, N'Phường Thượng Hồng', 'phuong_thuong_hong', N'phường'),
 (12133, 33, N'Phường Đường Hào', 'phuong_duong_hao', N'phường'),
 (12142, 33, N'Xã Ân Thi', 'xa_an_thi', N'xã'),
 (12148, 33, N'Xã Phạm Ngũ Lão', 'xa_pham_ngu_lao', N'xã'),
 (12166, 33, N'Xã Xuân Trúc', 'xa_xuan_truc', N'xã'),
 (12184, 33, N'Xã Nguyễn Trãi', 'xa_nguyen_trai', N'xã'),
 (12196, 33, N'Xã Hồng Quang', 'xa_hong_quang', N'xã'),
 (12205, 33, N'Xã Khoái Châu', 'xa_khoai_chau', N'xã'),
 (12223, 33, N'Xã Triệu Việt Vương', 'xa_trieu_viet_vuong', N'xã'),
 (12238, 33, N'Xã Việt Tiến', 'xa_viet_tien', N'xã'),
 (12247, 33, N'Xã Châu Ninh', 'xa_chau_ninh', N'xã'),
 (12271, 33, N'Xã Chí Minh', 'xa_chi_minh', N'xã'),
 (12280, 33, N'Xã Lương Bằng', 'xa_luong_bang', N'xã'),
 (12286, 33, N'Xã Nghĩa Dân', 'xa_nghia_dan', N'xã'),
 (12313, 33, N'Xã Đức Hợp', 'xa_duc_hop', N'xã'),
 (12322, 33, N'Xã Hiệp Cường', 'xa_hiep_cuong', N'xã'),
 (12337, 33, N'Xã Hoàng Hoa Thám', 'xa_hoang_hoa_tham', N'xã'),
 (12361, 33, N'Xã Tiên Hoa', 'xa_tien_hoa', N'xã'),
 (12364, 33, N'Xã Tiên Lữ', 'xa_tien_lu', N'xã'),
 (12391, 33, N'Xã Quang Hưng', 'xa_quang_hung', N'xã'),
 (12406, 33, N'Xã Đoàn Đào', 'xa_doan_dao', N'xã'),
 (12424, 33, N'Xã Tiên Tiến', 'xa_tien_tien', N'xã'),
 (12427, 33, N'Xã Tống Trân', 'xa_tong_tran', N'xã'),
 (12452, 33, N'Phường Trần Hưng Đạo', 'phuong_tran_hung_dao', N'phường'),
 (12454, 33, N'Phường Trần Lãm', 'phuong_tran_lam', N'phường'),
 (12466, 33, N'Phường Vũ Phúc', 'phuong_vu_phuc', N'phường'),
 (12472, 33, N'Xã Quỳnh Phụ', 'xa_quynh_phu', N'xã'),
 (12499, 33, N'Xã A Sào', 'xa_a_sao', N'xã'),
 (12511, 33, N'Xã Minh Thọ', 'xa_minh_tho', N'xã'),
 (12517, 33, N'Xã Ngọc Lâm', 'xa_ngoc_lam', N'xã'),
 (12523, 33, N'Xã Phụ Dực', 'xa_phu_duc', N'xã'),
 (12526, 33, N'Xã Đồng Bằng', 'xa_dong_bang', N'xã'),
 (12532, 33, N'Xã Nguyễn Du', 'xa_nguyen_du', N'xã'),
 (12577, 33, N'Xã Quỳnh An', 'xa_quynh_an', N'xã'),
 (12583, 33, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (12586, 33, N'Xã Hưng Hà', 'xa_hung_ha', N'xã'),
 (12595, 33, N'Xã Ngự Thiên', 'xa_ngu_thien', N'xã'),
 (12613, 33, N'Xã Long Hưng', 'xa_long_hung', N'xã'),
 (12619, 33, N'Xã Diên Hà', 'xa_dien_ha', N'xã'),
 (12631, 33, N'Xã Thần Khê', 'xa_than_khe', N'xã'),
 (12634, 33, N'Xã Tiên La', 'xa_tien_la', N'xã'),
 (12676, 33, N'Xã Lê Quý Đôn', 'xa_le_quy_don', N'xã'),
 (12685, 33, N'Xã Hồng Minh', 'xa_hong_minh', N'xã'),
 (12688, 33, N'Xã Đông Hưng', 'xa_dong_hung', N'xã'),
 (12694, 33, N'Xã Bắc Đông Hưng', 'xa_bac_dong_hung', N'xã'),
 (12700, 33, N'Xã Bắc Tiên Hưng', 'xa_bac_tien_hung', N'xã'),
 (12736, 33, N'Xã Đông Tiên Hưng', 'xa_dong_tien_hung', N'xã'),
 (12745, 33, N'Xã Bắc Đông Quan', 'xa_bac_dong_quan', N'xã'),
 (12754, 33, N'Xã Tiên Hưng', 'xa_tien_hung', N'xã'),
 (12763, 33, N'Xã Nam Tiên Hưng', 'xa_nam_tien_hung', N'xã'),
 (12775, 33, N'Xã Nam Đông Hưng', 'xa_nam_dong_hung', N'xã'),
 (12793, 33, N'Xã Đông Quan', 'xa_dong_quan', N'xã'),
 (12817, 33, N'Phường Trà Lý', 'phuong_tra_ly', N'phường'),
 (12826, 33, N'Xã Thái Thụy', 'xa_thai_thuy', N'xã'),
 (12850, 33, N'Xã Tây Thụy Anh', 'xa_tay_thuy_anh', N'xã'),
 (12859, 33, N'Xã Bắc Thụy Anh', 'xa_bac_thuy_anh', N'xã'),
 (12862, 33, N'Xã Đông Thụy Anh', 'xa_dong_thuy_anh', N'xã'),
 (12865, 33, N'Xã Thụy Anh', 'xa_thuy_anh', N'xã'),
 (12904, 33, N'Xã Nam Thụy Anh', 'xa_nam_thuy_anh', N'xã'),
 (12916, 33, N'Xã Bắc Thái Ninh', 'xa_bac_thai_ninh', N'xã'),
 (12919, 33, N'Xã Tây Thái Ninh', 'xa_tay_thai_ninh', N'xã'),
 (12922, 33, N'Xã Thái Ninh', 'xa_thai_ninh', N'xã'),
 (12943, 33, N'Xã Đông Thái Ninh', 'xa_dong_thai_ninh', N'xã'),
 (12961, 33, N'Xã Nam Thái Ninh', 'xa_nam_thai_ninh', N'xã'),
 (12970, 33, N'Xã Tiền Hải', 'xa_tien_hai', N'xã'),
 (12988, 33, N'Xã Đông Tiền Hải', 'xa_dong_tien_hai', N'xã'),
 (13003, 33, N'Xã Đồng Châu', 'xa_dong_chau', N'xã'),
 (13021, 33, N'Xã Ái Quốc', 'xa_ai_quoc', N'xã'),
 (13039, 33, N'Xã Tây Tiền Hải', 'xa_tay_tien_hai', N'xã'),
 (13057, 33, N'Xã Nam Cường', 'xa_nam_cuong', N'xã'),
 (13063, 33, N'Xã Nam Tiền Hải', 'xa_nam_tien_hai', N'xã'),
 (13066, 33, N'Xã Hưng Phú', 'xa_hung_phu', N'xã'),
 (13075, 33, N'Xã Kiến Xương', 'xa_kien_xuong', N'xã'),
 (13093, 33, N'Xã Trà Giang', 'xa_tra_giang', N'xã'),
 (13096, 33, N'Xã Bình Nguyên', 'xa_binh_nguyen', N'xã'),
 (13120, 33, N'Xã Lê Lợi', 'xa_le_loi', N'xã'),
 (13132, 33, N'Xã Quang Lịch', 'xa_quang_lich', N'xã'),
 (13141, 33, N'Xã Vũ Quý', 'xa_vu_quy', N'xã'),
 (13159, 33, N'Xã Hồng Vũ', 'xa_hong_vu', N'xã'),
 (13183, 33, N'Xã Bình Thanh', 'xa_binh_thanh', N'xã'),
 (13186, 33, N'Xã Bình Định', 'xa_binh_dinh', N'xã'),
 (13192, 33, N'Xã Vũ Thư', 'xa_vu_thu', N'xã'),
 (13219, 33, N'Xã Vạn Xuân', 'xa_van_xuan', N'xã'),
 (13222, 33, N'Xã Thư Trì', 'xa_thu_tri', N'xã'),
 (13225, 33, N'Phường Thái Bình', 'phuong_thai_binh', N'phường'),
 (13246, 33, N'Xã Tân Thuận', 'xa_tan_thuan', N'xã'),
 (13264, 33, N'Xã Thư Vũ', 'xa_thu_vu', N'xã'),
 (13279, 33, N'Xã Vũ Tiên', 'xa_vu_tien', N'xã'),
 (13285, 37, N'Phường Phủ Lý', 'phuong_phu_ly', N'phường'),
 (13291, 37, N'Phường Phù Vân', 'phuong_phu_van', N'phường'),
 (13318, 37, N'Phường Châu Sơn', 'phuong_chau_son', N'phường'),
 (13324, 37, N'Phường Duy Tiên', 'phuong_duy_tien', N'phường'),
 (13330, 37, N'Phường Duy Tân', 'phuong_duy_tan', N'phường'),
 (13336, 37, N'Phường Duy Hà', 'phuong_duy_ha', N'phường'),
 (13348, 37, N'Phường Đồng Văn', 'phuong_dong_van', N'phường'),
 (13363, 37, N'Phường Tiên Sơn', 'phuong_tien_son', N'phường'),
 (13366, 37, N'Phường Hà Nam', 'phuong_ha_nam', N'phường'),
 (13384, 37, N'Phường Kim Bảng', 'phuong_kim_bang', N'phường'),
 (13393, 37, N'Phường Lê Hồ', 'phuong_le_ho', N'phường'),
 (13396, 37, N'Phường Nguyễn Uý', 'phuong_nguyen_uy', N'phường'),
 (13402, 37, N'Phường Kim Thanh', 'phuong_kim_thanh', N'phường'),
 (13420, 37, N'Phường Tam Chúc', 'phuong_tam_chuc', N'phường'),
 (13435, 37, N'Phường Lý Thường Kiệt', 'phuong_ly_thuong_kiet', N'phường'),
 (13444, 37, N'Phường Liêm Tuyền', 'phuong_liem_tuyen', N'phường'),
 (13456, 37, N'Xã Liêm Hà', 'xa_liem_ha', N'xã'),
 (13474, 37, N'Xã Tân Thanh', 'xa_tan_thanh', N'xã'),
 (13483, 37, N'Xã Thanh Bình', 'xa_thanh_binh', N'xã'),
 (13489, 37, N'Xã Thanh Lâm', 'xa_thanh_lam', N'xã'),
 (13495, 37, N'Xã Thanh Liêm', 'xa_thanh_liem', N'xã'),
 (13501, 37, N'Xã Bình Mỹ', 'xa_binh_my', N'xã'),
 (13504, 37, N'Xã Bình Lục', 'xa_binh_luc', N'xã'),
 (13531, 37, N'Xã Bình Giang', 'xa_binh_giang', N'xã'),
 (13540, 37, N'Xã Bình An', 'xa_binh_an', N'xã'),
 (13558, 37, N'Xã Bình Sơn', 'xa_binh_son', N'xã'),
 (13573, 37, N'Xã Lý Nhân', 'xa_ly_nhan', N'xã'),
 (13579, 37, N'Xã Bắc Lý', 'xa_bac_ly', N'xã'),
 (13591, 37, N'Xã Nam Xang', 'xa_nam_xang', N'xã'),
 (13594, 37, N'Xã Trần Thương', 'xa_tran_thuong', N'xã'),
 (13597, 37, N'Xã Vĩnh Trụ', 'xa_vinh_tru', N'xã'),
 (13609, 37, N'Xã Nhân Hà', 'xa_nhan_ha', N'xã'),
 (13627, 37, N'Xã Nam Lý', 'xa_nam_ly', N'xã'),
 (13669, 37, N'Phường Nam Định', 'phuong_nam_dinh', N'phường'),
 (13684, 37, N'Phường Thiên Trường', 'phuong_thien_truong', N'phường'),
 (13693, 37, N'Phường Đông A', 'phuong_dong_a', N'phường'),
 (13699, 37, N'Phường Thành Nam', 'phuong_thanh_nam', N'phường'),
 (13708, 37, N'Phường Mỹ Lộc', 'phuong_my_loc', N'phường'),
 (13741, 37, N'Xã Vụ Bản', 'xa_vu_ban', N'xã'),
 (13750, 37, N'Xã Minh Tân', 'xa_minh_tan', N'xã'),
 (13753, 37, N'Xã Hiển Khánh', 'xa_hien_khanh', N'xã'),
 (13777, 37, N'Phường Trường Thi', 'phuong_truong_thi', N'phường'),
 (13786, 37, N'Xã Liên Minh', 'xa_lien_minh', N'xã'),
 (13795, 37, N'Xã Ý Yên', 'xa_y_yen', N'xã'),
 (13807, 37, N'Xã Tân Minh', 'xa_tan_minh', N'xã'),
 (13822, 37, N'Xã Phong Doanh', 'xa_phong_doanh', N'xã'),
 (13834, 37, N'Xã Vũ Dương', 'xa_vu_duong', N'xã'),
 (13864, 37, N'Xã Vạn Thắng', 'xa_van_thang', N'xã'),
 (13870, 37, N'Xã Yên Cường', 'xa_yen_cuong', N'xã'),
 (13879, 37, N'Xã Yên Đồng', 'xa_yen_dong', N'xã'),
 (13891, 37, N'Xã Nghĩa Hưng', 'xa_nghia_hung', N'xã'),
 (13894, 37, N'Xã Rạng Đông', 'xa_rang_dong', N'xã'),
 (13900, 37, N'Xã Đồng Thịnh', 'xa_dong_thinh', N'xã'),
 (13918, 37, N'Xã Nghĩa Sơn', 'xa_nghia_son', N'xã'),
 (13927, 37, N'Xã Hồng Phong', 'xa_hong_phong', N'xã'),
 (13939, 37, N'Xã Quỹ Nhất', 'xa_quy_nhat', N'xã'),
 (13957, 37, N'Xã Nghĩa Lâm', 'xa_nghia_lam', N'xã'),
 (13966, 37, N'Xã Nam Trực', 'xa_nam_truc', N'xã'),
 (13972, 37, N'Phường Vị Khê', 'phuong_vi_khe', N'phường'),
 (13984, 37, N'Phường Hồng Quang', 'phuong_hong_quang', N'phường'),
 (13987, 37, N'Xã Nam Hồng', 'xa_nam_hong', N'xã'),
 (14005, 37, N'Xã Nam Ninh', 'xa_nam_ninh', N'xã'),
 (14011, 37, N'Xã Nam Minh', 'xa_nam_minh', N'xã'),
 (14014, 37, N'Xã Nam Đồng', 'xa_nam_dong', N'xã'),
 (14026, 37, N'Xã Cổ Lễ', 'xa_co_le', N'xã'),
 (14038, 37, N'Xã Ninh Giang', 'xa_ninh_giang', N'xã'),
 (14053, 37, N'Xã Trực Ninh', 'xa_truc_ninh', N'xã'),
 (14056, 37, N'Xã Cát Thành', 'xa_cat_thanh', N'xã'),
 (14062, 37, N'Xã Quang Hưng', 'xa_quang_hung', N'xã'),
 (14071, 37, N'Xã Minh Thái', 'xa_minh_thai', N'xã'),
 (14077, 37, N'Xã Ninh Cường', 'xa_ninh_cuong', N'xã'),
 (14089, 37, N'Xã Xuân Trường', 'xa_xuan_truong', N'xã'),
 (14095, 37, N'Xã Xuân Hồng', 'xa_xuan_hong', N'xã'),
 (14104, 37, N'Xã Xuân Giang', 'xa_xuan_giang', N'xã'),
 (14122, 37, N'Xã Xuân Hưng', 'xa_xuan_hung', N'xã'),
 (14161, 37, N'Xã Giao Minh', 'xa_giao_minh', N'xã'),
 (14167, 37, N'Xã Giao Thuỷ', 'xa_giao_thuy', N'xã'),
 (14179, 37, N'Xã Giao Hưng', 'xa_giao_hung', N'xã'),
 (14182, 37, N'Xã Giao Hoà', 'xa_giao_hoa', N'xã'),
 (14194, 37, N'Xã Giao Bình', 'xa_giao_binh', N'xã'),
 (14203, 37, N'Xã Giao Phúc', 'xa_giao_phuc', N'xã'),
 (14212, 37, N'Xã Giao Ninh', 'xa_giao_ninh', N'xã'),
 (14215, 37, N'Xã Hải Hậu', 'xa_hai_hau', N'xã'),
 (14218, 37, N'Xã Hải Tiến', 'xa_hai_tien', N'xã'),
 (14221, 37, N'Xã Hải Thịnh', 'xa_hai_thinh', N'xã'),
 (14236, 37, N'Xã Hải Anh', 'xa_hai_anh', N'xã'),
 (14248, 37, N'Xã Hải Hưng', 'xa_hai_hung', N'xã'),
 (14281, 37, N'Xã Hải An', 'xa_hai_an', N'xã'),
 (14287, 37, N'Xã Hải Quang', 'xa_hai_quang', N'xã'),
 (14308, 37, N'Xã Hải Xuân', 'xa_hai_xuan', N'xã'),
 (14329, 37, N'Phường Hoa Lư', 'phuong_hoa_lu', N'phường'),
 (14359, 37, N'Phường Nam Hoa Lư', 'phuong_nam_hoa_lu', N'phường'),
 (14362, 37, N'Phường Tam Điệp', 'phuong_tam_diep', N'phường'),
 (14365, 37, N'Phường Trung Sơn', 'phuong_trung_son', N'phường'),
 (14371, 37, N'Phường Yên Sơn', 'phuong_yen_son', N'phường'),
 (14389, 37, N'Xã Gia Lâm', 'xa_gia_lam', N'xã'),
 (14401, 37, N'Xã Gia Tường', 'xa_gia_tuong', N'xã'),
 (14404, 37, N'Xã Cúc Phương', 'xa_cuc_phuong', N'xã'),
 (14407, 37, N'Xã Phú Sơn', 'xa_phu_son', N'xã'),
 (14428, 37, N'Xã Nho Quan', 'xa_nho_quan', N'xã'),
 (14434, 37, N'Xã Thanh Sơn', 'xa_thanh_son', N'xã'),
 (14452, 37, N'Xã Quỳnh Lưu', 'xa_quynh_luu', N'xã'),
 (14458, 37, N'Xã Phú Long', 'xa_phu_long', N'xã'),
 (14464, 37, N'Xã Gia Viễn', 'xa_gia_vien', N'xã'),
 (14482, 37, N'Xã Gia Hưng', 'xa_gia_hung', N'xã'),
 (14488, 37, N'Xã Gia Vân', 'xa_gia_van', N'xã'),
 (14494, 37, N'Xã Gia Trấn', 'xa_gia_tran', N'xã'),
 (14500, 37, N'Xã Đại Hoàng', 'xa_dai_hoang', N'xã'),
 (14524, 37, N'Xã Gia Phong', 'xa_gia_phong', N'xã'),
 (14533, 37, N'Phường Tây Hoa Lư', 'phuong_tay_hoa_lu', N'phường'),
 (14560, 37, N'Xã Yên Khánh', 'xa_yen_khanh', N'xã'),
 (14563, 37, N'Xã Khánh Thiện', 'xa_khanh_thien', N'xã'),
 (14566, 37, N'Phường Đông Hoa Lư', 'phuong_dong_hoa_lu', N'phường'),
 (14608, 37, N'Xã Khánh Trung', 'xa_khanh_trung', N'xã'),
 (14611, 37, N'Xã Khánh Nhạc', 'xa_khanh_nhac', N'xã'),
 (14614, 37, N'Xã Khánh Hội', 'xa_khanh_hoi', N'xã'),
 (14620, 37, N'Xã Phát Diệm', 'xa_phat_diem', N'xã'),
 (14623, 37, N'Xã Bình Minh', 'xa_binh_minh', N'xã'),
 (14638, 37, N'Xã Kim Sơn', 'xa_kim_son', N'xã'),
 (14647, 37, N'Xã Quang Thiện', 'xa_quang_thien', N'xã'),
 (14653, 37, N'Xã Chất Bình', 'xa_chat_binh', N'xã'),
 (14674, 37, N'Xã Lai Thành', 'xa_lai_thanh', N'xã'),
 (14677, 37, N'Xã Định Hóa', 'xa_dinh_hoa', N'xã'),
 (14698, 37, N'Xã Kim Đông', 'xa_kim_dong', N'xã'),
 (14701, 37, N'Xã Yên Mô', 'xa_yen_mo', N'xã'),
 (14725, 37, N'Phường Yên Thắng', 'phuong_yen_thang', N'phường'),
 (14728, 37, N'Xã Yên Từ', 'xa_yen_tu', N'xã'),
 (14743, 37, N'Xã Yên Mạc', 'xa_yen_mac', N'xã'),
 (14746, 37, N'Xã Đồng Thái', 'xa_dong_thai', N'xã'),
 (14758, 38, N'Phường Hàm Rồng', 'phuong_ham_rong', N'phường'),
 (14797, 38, N'Phường Hạc Thành', 'phuong_hac_thanh', N'phường'),
 (14812, 38, N'Phường Bỉm Sơn', 'phuong_bim_son', N'phường'),
 (14818, 38, N'Phường Quang Trung', 'phuong_quang_trung', N'phường'),
 (14845, 38, N'Xã Mường Lát', 'xa_muong_lat', N'xã'),
 (14848, 38, N'Xã Tam Chung', 'xa_tam_chung', N'xã'),
 (14854, 38, N'Xã Mường Lý', 'xa_muong_ly', N'xã'),
 (14857, 38, N'Xã Trung Lý', 'xa_trung_ly', N'xã'),
 (14860, 38, N'Xã Quang Chiểu', 'xa_quang_chieu', N'xã'),
 (14863, 38, N'Xã Pù Nhi', 'xa_pu_nhi', N'xã'),
 (14864, 38, N'Xã Nhi Sơn', 'xa_nhi_son', N'xã'),
 (14866, 38, N'Xã Mường Chanh', 'xa_muong_chanh', N'xã'),
 (14869, 38, N'Xã Hồi Xuân', 'xa_hoi_xuan', N'xã'),
 (14872, 38, N'Xã Trung Thành', 'xa_trung_thanh', N'xã'),
 (14875, 38, N'Xã Trung Sơn', 'xa_trung_son', N'xã'),
 (14878, 38, N'Xã Phú Lệ', 'xa_phu_le', N'xã'),
 (14890, 38, N'Xã Phú Xuân', 'xa_phu_xuan', N'xã'),
 (14896, 38, N'Xã Hiền Kiệt', 'xa_hien_kiet', N'xã'),
 (14902, 38, N'Xã Nam Xuân', 'xa_nam_xuan', N'xã'),
 (14908, 38, N'Xã Thiên Phủ', 'xa_thien_phu', N'xã'),
 (14923, 38, N'Xã Bá Thước', 'xa_ba_thuoc', N'xã'),
 (14932, 38, N'Xã Điền Quang', 'xa_dien_quang', N'xã'),
 (14950, 38, N'Xã Điền Lư', 'xa_dien_lu', N'xã'),
 (14953, 38, N'Xã Quý Lương', 'xa_quy_luong', N'xã'),
 (14956, 38, N'Xã Pù Luông', 'xa_pu_luong', N'xã'),
 (14959, 38, N'Xã Cổ Lũng', 'xa_co_lung', N'xã'),
 (14974, 38, N'Xã Văn Nho', 'xa_van_nho', N'xã'),
 (14980, 38, N'Xã Thiết Ống', 'xa_thiet_ong', N'xã'),
 (15001, 38, N'Xã Trung Hạ', 'xa_trung_ha', N'xã'),
 (15007, 38, N'Xã Tam Thanh', 'xa_tam_thanh', N'xã'),
 (15010, 38, N'Xã Sơn Thủy', 'xa_son_thuy', N'xã'),
 (15013, 38, N'Xã Na Mèo', 'xa_na_meo', N'xã'),
 (15016, 38, N'Xã Quan Sơn', 'xa_quan_son', N'xã'),
 (15019, 38, N'Xã Tam Lư', 'xa_tam_lu', N'xã'),
 (15022, 38, N'Xã Sơn Điện', 'xa_son_dien', N'xã'),
 (15025, 38, N'Xã Mường Mìn', 'xa_muong_min', N'xã'),
 (15031, 38, N'Xã Yên Khương', 'xa_yen_khuong', N'xã'),
 (15034, 38, N'Xã Yên Thắng', 'xa_yen_thang', N'xã'),
 (15043, 38, N'Xã Giao An', 'xa_giao_an', N'xã'),
 (15049, 38, N'Xã Văn Phú', 'xa_van_phu', N'xã'),
 (15055, 38, N'Xã Linh Sơn', 'xa_linh_son', N'xã'),
 (15058, 38, N'Xã Đồng Lương', 'xa_dong_luong', N'xã'),
 (15061, 38, N'Xã Ngọc Lặc', 'xa_ngoc_lac', N'xã'),
 (15085, 38, N'Xã Thạch Lập', 'xa_thach_lap', N'xã'),
 (15091, 38, N'Xã Ngọc Liên', 'xa_ngoc_lien', N'xã'),
 (15106, 38, N'Xã Nguyệt Ấn', 'xa_nguyet_an', N'xã'),
 (15112, 38, N'Xã Kiên Thọ', 'xa_kien_tho', N'xã'),
 (15124, 38, N'Xã Minh Sơn', 'xa_minh_son', N'xã'),
 (15127, 38, N'Xã Cẩm Thủy', 'xa_cam_thuy', N'xã'),
 (15142, 38, N'Xã Cẩm Thạch', 'xa_cam_thach', N'xã'),
 (15148, 38, N'Xã Cẩm Tú', 'xa_cam_tu', N'xã'),
 (15163, 38, N'Xã Cẩm Vân', 'xa_cam_van', N'xã'),
 (15178, 38, N'Xã Cẩm Tân', 'xa_cam_tan', N'xã'),
 (15187, 38, N'Xã Kim Tân', 'xa_kim_tan', N'xã'),
 (15190, 38, N'Xã Vân Du', 'xa_van_du', N'xã'),
 (15199, 38, N'Xã Thạch Quảng', 'xa_thach_quang', N'xã'),
 (15211, 38, N'Xã Thạch Bình', 'xa_thach_binh', N'xã'),
 (15229, 38, N'Xã Thành Vinh', 'xa_thanh_vinh', N'xã'),
 (15250, 38, N'Xã Ngọc Trạo', 'xa_ngoc_trao', N'xã'),
 (15271, 38, N'Xã Hà Trung', 'xa_ha_trung', N'xã'),
 (15274, 38, N'Xã Hà Long', 'xa_ha_long', N'xã'),
 (15286, 38, N'Xã Hoạt Giang', 'xa_hoat_giang', N'xã'),
 (15298, 38, N'Xã Lĩnh Toại', 'xa_linh_toai', N'xã'),
 (15316, 38, N'Xã Tống Sơn', 'xa_tong_son', N'xã'),
 (15349, 38, N'Xã Vĩnh Lộc', 'xa_vinh_loc', N'xã'),
 (15361, 38, N'Xã Tây Đô', 'xa_tay_do', N'xã'),
 (15382, 38, N'Xã Biện Thượng', 'xa_bien_thuong', N'xã'),
 (15409, 38, N'Xã Yên Phú', 'xa_yen_phu', N'xã'),
 (15412, 38, N'Xã Quý Lộc', 'xa_quy_loc', N'xã'),
 (15421, 38, N'Xã Yên Trường', 'xa_yen_truong', N'xã'),
 (15442, 38, N'Xã Yên Ninh', 'xa_yen_ninh', N'xã'),
 (15448, 38, N'Xã Định Hòa', 'xa_dinh_hoa', N'xã'),
 (15457, 38, N'Xã Định Tân', 'xa_dinh_tan', N'xã'),
 (15469, 38, N'Xã Yên Định', 'xa_yen_dinh', N'xã'),
 (15499, 38, N'Xã Thọ Xuân', 'xa_tho_xuan', N'xã'),
 (15505, 38, N'Xã Thọ Long', 'xa_tho_long', N'xã'),
 (15520, 38, N'Xã Xuân Hòa', 'xa_xuan_hoa', N'xã'),
 (15544, 38, N'Xã Lam Sơn', 'xa_lam_son', N'xã'),
 (15553, 38, N'Xã Sao Vàng', 'xa_sao_vang', N'xã'),
 (15568, 38, N'Xã Thọ Lập', 'xa_tho_lap', N'xã'),
 (15574, 38, N'Xã Xuân Tín', 'xa_xuan_tin', N'xã'),
 (15592, 38, N'Xã Xuân Lập', 'xa_xuan_lap', N'xã'),
 (15607, 38, N'Xã Bát Mọt', 'xa_bat_mot', N'xã'),
 (15610, 38, N'Xã Yên Nhân', 'xa_yen_nhan', N'xã'),
 (15622, 38, N'Xã Vạn Xuân', 'xa_van_xuan', N'xã'),
 (15628, 38, N'Xã Lương Sơn', 'xa_luong_son', N'xã'),
 (15634, 38, N'Xã Luận Thành', 'xa_luan_thanh', N'xã'),
 (15643, 38, N'Xã Thắng Lộc', 'xa_thang_loc', N'xã'),
 (15646, 38, N'Xã Thường Xuân', 'xa_thuong_xuan', N'xã'),
 (15658, 38, N'Xã Xuân Chinh', 'xa_xuan_chinh', N'xã'),
 (15661, 38, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (15664, 38, N'Xã Triệu Sơn', 'xa_trieu_son', N'xã'),
 (15667, 38, N'Xã Thọ Bình', 'xa_tho_binh', N'xã'),
 (15682, 38, N'Xã Hợp Tiến', 'xa_hop_tien', N'xã'),
 (15715, 38, N'Xã Tân Ninh', 'xa_tan_ninh', N'xã'),
 (15724, 38, N'Xã Đồng Tiến', 'xa_dong_tien', N'xã'),
 (15754, 38, N'Xã Thọ Ngọc', 'xa_tho_ngoc', N'xã'),
 (15763, 38, N'Xã Thọ Phú', 'xa_tho_phu', N'xã'),
 (15766, 38, N'Xã An Nông', 'xa_an_nong', N'xã'),
 (15772, 38, N'Xã Thiệu Hóa', 'xa_thieu_hoa', N'xã'),
 (15778, 38, N'Xã Thiệu Tiến', 'xa_thieu_tien', N'xã'),
 (15796, 38, N'Xã Thiệu Quang', 'xa_thieu_quang', N'xã'),
 (15820, 38, N'Xã Thiệu Toán', 'xa_thieu_toan', N'xã'),
 (15835, 38, N'Xã Thiệu Trung', 'xa_thieu_trung', N'xã'),
 (15853, 38, N'Phường Đông Tiến', 'phuong_dong_tien', N'phường'),
 (15865, 38, N'Xã Hoằng Hóa', 'xa_hoang_hoa', N'xã'),
 (15880, 38, N'Xã Hoằng Giang', 'xa_hoang_giang', N'xã'),
 (15889, 38, N'Xã Hoằng Phú', 'xa_hoang_phu', N'xã'),
 (15910, 38, N'Xã Hoằng Sơn', 'xa_hoang_son', N'xã'),
 (15925, 38, N'Phường Nguyệt Viên', 'phuong_nguyet_vien', N'phường'),
 (15961, 38, N'Xã Hoằng Lộc', 'xa_hoang_loc', N'xã'),
 (15976, 38, N'Xã Hoằng Châu', 'xa_hoang_chau', N'xã'),
 (15991, 38, N'Xã Hoằng Tiến', 'xa_hoang_tien', N'xã'),
 (16000, 38, N'Xã Hoằng Thanh', 'xa_hoang_thanh', N'xã'),
 (16012, 38, N'Xã Hậu Lộc', 'xa_hau_loc', N'xã'),
 (16021, 38, N'Xã Triệu Lộc', 'xa_trieu_loc', N'xã'),
 (16033, 38, N'Xã Đông Thành', 'xa_dong_thanh', N'xã'),
 (16072, 38, N'Xã Hoa Lộc', 'xa_hoa_loc', N'xã'),
 (16078, 38, N'Xã Vạn Lộc', 'xa_van_loc', N'xã'),
 (16093, 38, N'Xã Nga Sơn', 'xa_nga_son', N'xã'),
 (16108, 38, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (16114, 38, N'Xã Nga Thắng', 'xa_nga_thang', N'xã'),
 (16138, 38, N'Xã Hồ Vương', 'xa_ho_vuong', N'xã'),
 (16144, 38, N'Xã Nga An', 'xa_nga_an', N'xã'),
 (16171, 38, N'Xã Ba Đình', 'xa_ba_dinh', N'xã'),
 (16174, 38, N'Xã Như Xuân', 'xa_nhu_xuan', N'xã'),
 (16177, 38, N'Xã Xuân Bình', 'xa_xuan_binh', N'xã'),
 (16186, 38, N'Xã Hóa Quỳ', 'xa_hoa_quy', N'xã'),
 (16213, 38, N'Xã Thanh Phong', 'xa_thanh_phong', N'xã'),
 (16222, 38, N'Xã Thanh Quân', 'xa_thanh_quan', N'xã'),
 (16225, 38, N'Xã Thượng Ninh', 'xa_thuong_ninh', N'xã'),
 (16228, 38, N'Xã Như Thanh', 'xa_nhu_thanh', N'xã'),
 (16234, 38, N'Xã Xuân Du', 'xa_xuan_du', N'xã'),
 (16249, 38, N'Xã Mậu Lâm', 'xa_mau_lam', N'xã'),
 (16258, 38, N'Xã Xuân Thái', 'xa_xuan_thai', N'xã'),
 (16264, 38, N'Xã Yên Thọ', 'xa_yen_tho', N'xã'),
 (16273, 38, N'Xã Thanh Kỳ', 'xa_thanh_ky', N'xã'),
 (16279, 38, N'Xã Nông Cống', 'xa_nong_cong', N'xã'),
 (16297, 38, N'Xã Trung Chính', 'xa_trung_chinh', N'xã'),
 (16309, 38, N'Xã Thắng Lợi', 'xa_thang_loi', N'xã'),
 (16342, 38, N'Xã Thăng Bình', 'xa_thang_binh', N'xã'),
 (16348, 38, N'Xã Trường Văn', 'xa_truong_van', N'xã'),
 (16363, 38, N'Xã Tượng Lĩnh', 'xa_tuong_linh', N'xã'),
 (16369, 38, N'Xã Công Chính', 'xa_cong_chinh', N'xã'),
 (16378, 38, N'Phường Đông Sơn', 'phuong_dong_son', N'phường'),
 (16417, 38, N'Phường Đông Quang', 'phuong_dong_quang', N'phường'),
 (16438, 38, N'Xã Lưu Vệ', 'xa_luu_ve', N'xã'),
 (16480, 38, N'Xã Quảng Yên', 'xa_quang_yen', N'xã'),
 (16489, 38, N'Xã Quảng Chính', 'xa_quang_chinh', N'xã'),
 (16498, 38, N'Xã Quảng Ngọc', 'xa_quang_ngoc', N'xã'),
 (16516, 38, N'Phường Nam Sầm Sơn', 'phuong_nam_sam_son', N'phường'),
 (16522, 38, N'Phường Quảng Phú', 'phuong_quang_phu', N'phường'),
 (16531, 38, N'Phường Sầm Sơn', 'phuong_sam_son', N'phường'),
 (16540, 38, N'Xã Quảng Ninh', 'xa_quang_ninh', N'xã'),
 (16543, 38, N'Xã Quảng Bình', 'xa_quang_binh', N'xã'),
 (16549, 38, N'Xã Tiên Trang', 'xa_tien_trang', N'xã'),
 (16561, 38, N'Phường Tĩnh Gia', 'phuong_tinh_gia', N'phường'),
 (16576, 38, N'Phường Ngọc Sơn', 'phuong_ngoc_son', N'phường'),
 (16591, 38, N'Xã Các Sơn', 'xa_cac_son', N'xã'),
 (16594, 38, N'Phường Tân Dân', 'phuong_tan_dan', N'phường'),
 (16597, 38, N'Phường Hải Lĩnh', 'phuong_hai_linh', N'phường'),
 (16609, 38, N'Phường Đào Duy Từ', 'phuong_dao_duy_tu', N'phường'),
 (16624, 38, N'Phường Trúc Lâm', 'phuong_truc_lam', N'phường'),
 (16636, 38, N'Xã Trường Lâm', 'xa_truong_lam', N'xã'),
 (16645, 38, N'Phường Hải Bình', 'phuong_hai_binh', N'phường'),
 (16654, 38, N'Phường Nghi Sơn', 'phuong_nghi_son', N'phường'),
 (16681, 40, N'Phường Thành Vinh', 'phuong_thanh_vinh', N'phường'),
 (16690, 40, N'Phường Trường Vinh', 'phuong_truong_vinh', N'phường'),
 (16702, 40, N'Phường Vinh Phú', 'phuong_vinh_phu', N'phường'),
 (16708, 40, N'Phường Vinh Lộc', 'phuong_vinh_loc', N'phường'),
 (16732, 40, N'Phường Cửa Lò', 'phuong_cua_lo', N'phường'),
 (16738, 40, N'Xã Quế Phong', 'xa_que_phong', N'xã'),
 (16744, 40, N'Xã Thông Thụ', 'xa_thong_thu', N'xã'),
 (16750, 40, N'Xã Tiền Phong', 'xa_tien_phong', N'xã'),
 (16756, 40, N'Xã Tri Lễ', 'xa_tri_le', N'xã'),
 (16774, 40, N'Xã Mường Quàng', 'xa_muong_quang', N'xã'),
 (16777, 40, N'Xã Quỳ Châu', 'xa_quy_chau', N'xã'),
 (16792, 40, N'Xã Châu Tiến', 'xa_chau_tien', N'xã'),
 (16801, 40, N'Xã Hùng Chân', 'xa_hung_chan', N'xã'),
 (16804, 40, N'Xã Châu Bình', 'xa_chau_binh', N'xã'),
 (16813, 40, N'Xã Mường Xén', 'xa_muong_xen', N'xã'),
 (16816, 40, N'Xã Mỹ Lý', 'xa_my_ly', N'xã'),
 (16819, 40, N'Xã Bắc Lý', 'xa_bac_ly', N'xã'),
 (16822, 40, N'Xã Keng Đu', 'xa_keng_du', N'xã'),
 (16828, 40, N'Xã Huồi Tụ', 'xa_huoi_tu', N'xã'),
 (16831, 40, N'Xã Mường Lống', 'xa_muong_long', N'xã'),
 (16834, 40, N'Xã Na Loi', 'xa_na_loi', N'xã'),
 (16837, 40, N'Xã Nậm Cắn', 'xa_nam_can', N'xã'),
 (16849, 40, N'Xã Hữu Kiệm', 'xa_huu_kiem', N'xã'),
 (16855, 40, N'Xã Chiêu Lưu', 'xa_chieu_luu', N'xã'),
 (16858, 40, N'Xã Mường Típ', 'xa_muong_tip', N'xã'),
 (16870, 40, N'Xã Na Ngoi', 'xa_na_ngoi', N'xã'),
 (16876, 40, N'Xã Tương Dương', 'xa_tuong_duong', N'xã'),
 (16882, 40, N'Xã Nhôn Mai', 'xa_nhon_mai', N'xã'),
 (16885, 40, N'Xã Hữu Khuông', 'xa_huu_khuong', N'xã'),
 (16903, 40, N'Xã Nga My', 'xa_nga_my', N'xã'),
 (16906, 40, N'Xã Lượng Minh', 'xa_luong_minh', N'xã'),
 (16909, 40, N'Xã Yên Hòa', 'xa_yen_hoa', N'xã'),
 (16912, 40, N'Xã Yên Na', 'xa_yen_na', N'xã'),
 (16933, 40, N'Xã Tam Quang', 'xa_tam_quang', N'xã'),
 (16936, 40, N'Xã Tam Thái', 'xa_tam_thai', N'xã'),
 (16939, 40, N'Phường Thái Hòa', 'phuong_thai_hoa', N'phường'),
 (16941, 40, N'Xã Nghĩa Đàn', 'xa_nghia_dan', N'xã'),
 (16951, 40, N'Xã Nghĩa Lâm', 'xa_nghia_lam', N'xã'),
 (16969, 40, N'Xã Nghĩa Thọ', 'xa_nghia_tho', N'xã'),
 (16972, 40, N'Xã Nghĩa Hưng', 'xa_nghia_hung', N'xã'),
 (16975, 40, N'Xã Nghĩa Mai', 'xa_nghia_mai', N'xã'),
 (17011, 40, N'Phường Tây Hiếu', 'phuong_tay_hieu', N'phường'),
 (17017, 40, N'Xã Đông Hiếu', 'xa_dong_hieu', N'xã'),
 (17029, 40, N'Xã Nghĩa Lộc', 'xa_nghia_loc', N'xã'),
 (17032, 40, N'Xã Nghĩa Khánh', 'xa_nghia_khanh', N'xã'),
 (17035, 40, N'Xã Quỳ Hợp', 'xa_quy_hop', N'xã'),
 (17044, 40, N'Xã Châu Hồng', 'xa_chau_hong', N'xã'),
 (17056, 40, N'Xã Châu Lộc', 'xa_chau_loc', N'xã'),
 (17059, 40, N'Xã Tam Hợp', 'xa_tam_hop', N'xã'),
 (17071, 40, N'Xã Minh Hợp', 'xa_minh_hop', N'xã'),
 (17077, 40, N'Xã Mường Ham', 'xa_muong_ham', N'xã'),
 (17089, 40, N'Xã Mường Chọng', 'xa_muong_chong', N'xã'),
 (17110, 40, N'Phường Hoàng Mai', 'phuong_hoang_mai', N'phường'),
 (17125, 40, N'Phường Quỳnh Mai', 'phuong_quynh_mai', N'phường'),
 (17128, 40, N'Phường Tân Mai', 'phuong_tan_mai', N'phường'),
 (17143, 40, N'Xã Quỳnh Văn', 'xa_quynh_van', N'xã'),
 (17149, 40, N'Xã Quỳnh Tam', 'xa_quynh_tam', N'xã'),
 (17170, 40, N'Xã Quỳnh Sơn', 'xa_quynh_son', N'xã'),
 (17176, 40, N'Xã Quỳnh Anh', 'xa_quynh_anh', N'xã'),
 (17179, 40, N'Xã Quỳnh Lưu', 'xa_quynh_luu', N'xã'),
 (17212, 40, N'Xã Quỳnh Phú', 'xa_quynh_phu', N'xã'),
 (17224, 40, N'Xã Quỳnh Thắng', 'xa_quynh_thang', N'xã'),
 (17230, 40, N'Xã Bình Chuẩn', 'xa_binh_chuan', N'xã'),
 (17239, 40, N'Xã Mậu Thạch', 'xa_mau_thach', N'xã'),
 (17242, 40, N'Xã Cam Phục', 'xa_cam_phuc', N'xã'),
 (17248, 40, N'Xã Châu Khê', 'xa_chau_khe', N'xã'),
 (17254, 40, N'Xã Con Cuông', 'xa_con_cuong', N'xã'),
 (17263, 40, N'Xã Môn Sơn', 'xa_mon_son', N'xã'),
 (17266, 40, N'Xã Tân Kỳ', 'xa_tan_ky', N'xã'),
 (17272, 40, N'Xã Tân Phú', 'xa_tan_phu', N'xã'),
 (17278, 40, N'Xã Giai Xuân', 'xa_giai_xuan', N'xã'),
 (17284, 40, N'Xã Nghĩa Đồng', 'xa_nghia_dong', N'xã'),
 (17287, 40, N'Xã Tiên Đồng', 'xa_tien_dong', N'xã'),
 (17305, 40, N'Xã Tân An', 'xa_tan_an', N'xã'),
 (17326, 40, N'Xã Nghĩa Hành', 'xa_nghia_hanh', N'xã'),
 (17329, 40, N'Xã Anh Sơn', 'xa_anh_son', N'xã'),
 (17335, 40, N'Xã Thành Bình Thọ', 'xa_thanh_binh_tho', N'xã'),
 (17344, 40, N'Xã Nhân Hòa', 'xa_nhan_hoa', N'xã'),
 (17357, 40, N'Xã Vĩnh Tường', 'xa_vinh_tuong', N'xã'),
 (17365, 40, N'Xã Anh Sơn Đông', 'xa_anh_son_dong', N'xã'),
 (17380, 40, N'Xã Yên Xuân', 'xa_yen_xuan', N'xã'),
 (17395, 40, N'Xã Hùng Châu', 'xa_hung_chau', N'xã'),
 (17416, 40, N'Xã Đức Châu', 'xa_duc_chau', N'xã'),
 (17419, 40, N'Xã Hải Châu', 'xa_hai_chau', N'xã'),
 (17443, 40, N'Xã Quảng Châu', 'xa_quang_chau', N'xã'),
 (17464, 40, N'Xã Diễn Châu', 'xa_dien_chau', N'xã'),
 (17476, 40, N'Xã Minh Châu', 'xa_minh_chau', N'xã'),
 (17479, 40, N'Xã An Châu', 'xa_an_chau', N'xã'),
 (17488, 40, N'Xã Tân Châu', 'xa_tan_chau', N'xã'),
 (17506, 40, N'Xã Yên Thành', 'xa_yen_thanh', N'xã'),
 (17515, 40, N'Xã Bình Minh', 'xa_binh_minh', N'xã'),
 (17521, 40, N'Xã Quang Đồng', 'xa_quang_dong', N'xã'),
 (17524, 40, N'Xã Giai Lạc', 'xa_giai_lac', N'xã'),
 (17530, 40, N'Xã Đông Thành', 'xa_dong_thanh', N'xã'),
 (17560, 40, N'Xã Vân Du', 'xa_van_du', N'xã'),
 (17569, 40, N'Xã Quan Thành', 'xa_quan_thanh', N'xã'),
 (17605, 40, N'Xã Hợp Minh', 'xa_hop_minh', N'xã'),
 (17611, 40, N'Xã Vân Tụ', 'xa_van_tu', N'xã'),
 (17623, 40, N'Xã Bạch Ngọc', 'xa_bach_ngoc', N'xã'),
 (17641, 40, N'Xã Lương Sơn', 'xa_luong_son', N'xã'),
 (17662, 40, N'Xã Đô Lương', 'xa_do_luong', N'xã'),
 (17677, 40, N'Xã Văn Hiến', 'xa_van_hien', N'xã'),
 (17689, 40, N'Xã Thuần Trung', 'xa_thuan_trung', N'xã'),
 (17707, 40, N'Xã Bạch Hà', 'xa_bach_ha', N'xã'),
 (17713, 40, N'Xã Đại Đồng', 'xa_dai_dong', N'xã'),
 (17722, 40, N'Xã Hạnh Lâm', 'xa_hanh_lam', N'xã'),
 (17728, 40, N'Xã Cát Ngạn', 'xa_cat_ngan', N'xã'),
 (17743, 40, N'Xã Tam Đồng', 'xa_tam_dong', N'xã'),
 (17759, 40, N'Xã Sơn Lâm', 'xa_son_lam', N'xã'),
 (17770, 40, N'Xã Hoa Quân', 'xa_hoa_quan', N'xã'),
 (17779, 40, N'Xã Xuân Lâm', 'xa_xuan_lam', N'xã'),
 (17791, 40, N'Xã Kim Bảng', 'xa_kim_bang', N'xã'),
 (17818, 40, N'Xã Bích Hào', 'xa_bich_hao', N'xã'),
 (17827, 40, N'Xã Nghi Lộc', 'xa_nghi_loc', N'xã'),
 (17833, 40, N'Xã Hải Lộc', 'xa_hai_loc', N'xã'),
 (17842, 40, N'Xã Thần Lĩnh', 'xa_than_linh', N'xã'),
 (17854, 40, N'Xã Văn Kiều', 'xa_van_kieu', N'xã'),
 (17857, 40, N'Xã Phúc Lộc', 'xa_phuc_loc', N'xã'),
 (17866, 40, N'Xã Trung Lộc', 'xa_trung_loc', N'xã'),
 (17878, 40, N'Xã Đông Lộc', 'xa_dong_loc', N'xã'),
 (17920, 40, N'Phường Vinh Hưng', 'phuong_vinh_hung', N'phường'),
 (17935, 40, N'Xã Nam Đàn', 'xa_nam_dan', N'xã'),
 (17944, 40, N'Xã Đại Huệ', 'xa_dai_hue', N'xã'),
 (17950, 40, N'Xã Vạn An', 'xa_van_an', N'xã'),
 (17971, 40, N'Xã Kim Liên', 'xa_kim_lien', N'xã'),
 (17989, 40, N'Xã Thiên Nhẫn', 'xa_thien_nhan', N'xã'),
 (18001, 40, N'Xã Hưng Nguyên', 'xa_hung_nguyen', N'xã'),
 (18007, 40, N'Xã Yên Trung', 'xa_yen_trung', N'xã'),
 (18028, 40, N'Xã Hưng Nguyên Nam', 'xa_hung_nguyen_nam', N'xã'),
 (18040, 40, N'Xã Lam Thành', 'xa_lam_thanh', N'xã'),
 (18073, 42, N'Phường Thành Sen', 'phuong_thanh_sen', N'phường'),
 (18100, 42, N'Phường Trần Phú', 'phuong_tran_phu', N'phường'),
 (18115, 42, N'Phường Bắc Hồng Lĩnh', 'phuong_bac_hong_linh', N'phường'),
 (18118, 42, N'Phường Nam Hồng Lĩnh', 'phuong_nam_hong_linh', N'phường'),
 (18133, 42, N'Xã Hương Sơn', 'xa_huong_son', N'xã'),
 (18160, 42, N'Xã Sơn Hồng', 'xa_son_hong', N'xã'),
 (18163, 42, N'Xã Sơn Tiến', 'xa_son_tien', N'xã'),
 (18172, 42, N'Xã Sơn Tây', 'xa_son_tay', N'xã'),
 (18184, 42, N'Xã Sơn Giang', 'xa_son_giang', N'xã'),
 (18196, 42, N'Xã Sơn Kim 1', 'xa_son_kim_1', N'xã'),
 (18199, 42, N'Xã Sơn Kim 2', 'xa_son_kim_2', N'xã'),
 (18202, 42, N'Xã Tứ Mỹ', 'xa_tu_my', N'xã'),
 (18223, 42, N'Xã Kim Hoa', 'xa_kim_hoa', N'xã'),
 (18229, 42, N'Xã Đức Thọ', 'xa_duc_tho', N'xã'),
 (18244, 42, N'Xã Đức Minh', 'xa_duc_minh', N'xã'),
 (18262, 42, N'Xã Đức Quang', 'xa_duc_quang', N'xã'),
 (18277, 42, N'Xã Đức Thịnh', 'xa_duc_thinh', N'xã'),
 (18304, 42, N'Xã Đức Đồng', 'xa_duc_dong', N'xã'),
 (18313, 42, N'Xã Vũ Quang', 'xa_vu_quang', N'xã'),
 (18322, 42, N'Xã Mai Hoa', 'xa_mai_hoa', N'xã'),
 (18328, 42, N'Xã Thượng Đức', 'xa_thuong_duc', N'xã'),
 (18352, 42, N'Xã Nghi Xuân', 'xa_nghi_xuan', N'xã'),
 (18364, 42, N'Xã Đan Hải', 'xa_dan_hai', N'xã'),
 (18373, 42, N'Xã Tiên Điền', 'xa_tien_dien', N'xã'),
 (18394, 42, N'Xã Cổ Đạm', 'xa_co_dam', N'xã'),
 (18406, 42, N'Xã Can Lộc', 'xa_can_loc', N'xã'),
 (18409, 42, N'Xã Hồng Lộc', 'xa_hong_loc', N'xã'),
 (18418, 42, N'Xã Tùng Lộc', 'xa_tung_loc', N'xã'),
 (18436, 42, N'Xã Trường Lưu', 'xa_truong_luu', N'xã'),
 (18466, 42, N'Xã Gia Hanh', 'xa_gia_hanh', N'xã'),
 (18481, 42, N'Xã Xuân Lộc', 'xa_xuan_loc', N'xã'),
 (18484, 42, N'Xã Đồng Lộc', 'xa_dong_loc', N'xã'),
 (18496, 42, N'Xã Hương Khê', 'xa_huong_khe', N'xã'),
 (18502, 42, N'Xã Hà Linh', 'xa_ha_linh', N'xã'),
 (18523, 42, N'Xã Hương Bình', 'xa_huong_binh', N'xã'),
 (18532, 42, N'Xã Hương Phố', 'xa_huong_pho', N'xã'),
 (18544, 42, N'Xã Hương Xuân', 'xa_huong_xuan', N'xã'),
 (18547, 42, N'Xã Phúc Trạch', 'xa_phuc_trach', N'xã'),
 (18550, 42, N'Xã Hương Đô', 'xa_huong_do', N'xã'),
 (18562, 42, N'Xã Thạch Hà', 'xa_thach_ha', N'xã'),
 (18568, 42, N'Xã Lộc Hà', 'xa_loc_ha', N'xã'),
 (18583, 42, N'Xã Mai Phụ', 'xa_mai_phu', N'xã'),
 (18586, 42, N'Xã Đông Kinh', 'xa_dong_kinh', N'xã'),
 (18601, 42, N'Xã Việt Xuyên', 'xa_viet_xuyen', N'xã'),
 (18604, 42, N'Xã Thạch Khê', 'xa_thach_khe', N'xã'),
 (18619, 42, N'Xã Đồng Tiến', 'xa_dong_tien', N'xã'),
 (18628, 42, N'Xã Thạch Lạc', 'xa_thach_lac', N'xã'),
 (18634, 42, N'Xã Toàn Lưu', 'xa_toan_luu', N'xã'),
 (18652, 42, N'Phường Hà Huy Tập', 'phuong_ha_huy_tap', N'phường'),
 (18667, 42, N'Xã Thạch Xuân', 'xa_thach_xuan', N'xã'),
 (18673, 42, N'Xã Cẩm Xuyên', 'xa_cam_xuyen', N'xã'),
 (18676, 42, N'Xã Thiên Cầm', 'xa_thien_cam', N'xã'),
 (18682, 42, N'Xã Yên Hòa', 'xa_yen_hoa', N'xã'),
 (18685, 42, N'Xã Cẩm Bình', 'xa_cam_binh', N'xã'),
 (18736, 42, N'Xã Cẩm Hưng', 'xa_cam_hung', N'xã'),
 (18739, 42, N'Xã Cẩm Duệ', 'xa_cam_due', N'xã'),
 (18742, 42, N'Xã Cẩm Trung', 'xa_cam_trung', N'xã'),
 (18748, 42, N'Xã Cẩm Lạc', 'xa_cam_lac', N'xã'),
 (18754, 42, N'Phường Sông Trí', 'phuong_song_tri', N'phường'),
 (18766, 42, N'Xã Kỳ Xuân', 'xa_ky_xuan', N'xã'),
 (18775, 42, N'Xã Kỳ Anh', 'xa_ky_anh', N'xã'),
 (18781, 42, N'Phường Hải Ninh', 'phuong_hai_ninh', N'phường'),
 (18787, 42, N'Xã Kỳ Văn', 'xa_ky_van', N'xã'),
 (18790, 42, N'Xã Kỳ Khang', 'xa_ky_khang', N'xã'),
 (18814, 42, N'Xã Kỳ Hoa', 'xa_ky_hoa', N'xã'),
 (18823, 42, N'Phường Vũng Áng', 'phuong_vung_ang', N'phường'),
 (18832, 42, N'Phường Hoành Sơn', 'phuong_hoanh_son', N'phường'),
 (18838, 42, N'Xã Kỳ Lạc', 'xa_ky_lac', N'xã'),
 (18844, 42, N'Xã Kỳ Thượng', 'xa_ky_thuong', N'xã'),
 (18859, 44, N'Phường Đồng Thuận', 'phuong_dong_thuan', N'phường'),
 (18871, 44, N'Phường Đồng Sơn', 'phuong_dong_son', N'phường'),
 (18880, 44, N'Phường Đồng Hới', 'phuong_dong_hoi', N'phường'),
 (18901, 44, N'Xã Minh Hóa', 'xa_minh_hoa', N'xã'),
 (18904, 44, N'Xã Dân Hóa', 'xa_dan_hoa', N'xã'),
 (18919, 44, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (18922, 44, N'Xã Kim Điền', 'xa_kim_dien', N'xã'),
 (18943, 44, N'Xã Kim Phú', 'xa_kim_phu', N'xã'),
 (18949, 44, N'Xã Đồng Lê', 'xa_dong_le', N'xã'),
 (18952, 44, N'Xã Tuyên Sơn', 'xa_tuyen_son', N'xã'),
 (18958, 44, N'Xã Tuyên Lâm', 'xa_tuyen_lam', N'xã'),
 (18985, 44, N'Xã Tuyên Phú', 'xa_tuyen_phu', N'xã'),
 (18991, 44, N'Xã Tuyên Bình', 'xa_tuyen_binh', N'xã'),
 (18997, 44, N'Xã Tuyên Hóa', 'xa_tuyen_hoa', N'xã'),
 (19009, 44, N'Phường Ba Đồn', 'phuong_ba_don', N'phường'),
 (19021, 44, N'Xã Phú Trạch', 'xa_phu_trach', N'xã'),
 (19030, 44, N'Xã Trung Thuần', 'xa_trung_thuan', N'xã'),
 (19033, 44, N'Xã Hòa Trạch', 'xa_hoa_trach', N'xã'),
 (19051, 44, N'Xã Tân Gianh', 'xa_tan_gianh', N'xã'),
 (19057, 44, N'Xã Quảng Trạch', 'xa_quang_trach', N'xã'),
 (19066, 44, N'Phường Bắc Gianh', 'phuong_bac_gianh', N'phường'),
 (19075, 44, N'Xã Nam Ba Đồn', 'xa_nam_ba_don', N'xã'),
 (19093, 44, N'Xã Nam Gianh', 'xa_nam_gianh', N'xã'),
 (19111, 44, N'Xã Hoàn Lão', 'xa_hoan_lao', N'xã'),
 (19126, 44, N'Xã Bắc Trạch', 'xa_bac_trach', N'xã'),
 (19138, 44, N'Xã Phong Nha', 'xa_phong_nha', N'xã'),
 (19141, 44, N'Xã Bố Trạch', 'xa_bo_trach', N'xã'),
 (19147, 44, N'Xã Thượng Trạch', 'xa_thuong_trach', N'xã'),
 (19159, 44, N'Xã Đông Trạch', 'xa_dong_trach', N'xã'),
 (19198, 44, N'Xã Nam Trạch', 'xa_nam_trach', N'xã'),
 (19204, 44, N'Xã Trường Sơn', 'xa_truong_son', N'xã'),
 (19207, 44, N'Xã Quảng Ninh', 'xa_quang_ninh', N'xã'),
 (19225, 44, N'Xã Ninh Châu', 'xa_ninh_chau', N'xã'),
 (19237, 44, N'Xã Trường Ninh', 'xa_truong_ninh', N'xã'),
 (19246, 44, N'Xã Lệ Ninh', 'xa_le_ninh', N'xã'),
 (19249, 44, N'Xã Lệ Thủy', 'xa_le_thuy', N'xã'),
 (19255, 44, N'Xã Cam Hồng', 'xa_cam_hong', N'xã'),
 (19288, 44, N'Xã Sen Ngư', 'xa_sen_ngu', N'xã'),
 (19291, 44, N'Xã Tân Mỹ', 'xa_tan_my', N'xã'),
 (19309, 44, N'Xã Trường Phú', 'xa_truong_phu', N'xã'),
 (19318, 44, N'Xã Kim Ngân', 'xa_kim_ngan', N'xã'),
 (19333, 44, N'Phường Đông Hà', 'phuong_dong_ha', N'phường'),
 (19351, 44, N'Phường Nam Đông Hà', 'phuong_nam_dong_ha', N'phường'),
 (19360, 44, N'Phường Quảng Trị', 'phuong_quang_tri', N'phường'),
 (19363, 44, N'Xã Vĩnh Linh', 'xa_vinh_linh', N'xã'),
 (19366, 44, N'Xã Bến Quan', 'xa_ben_quan', N'xã'),
 (19372, 44, N'Xã Vĩnh Hoàng', 'xa_vinh_hoang', N'xã'),
 (19405, 44, N'Xã Vĩnh Thủy', 'xa_vinh_thuy', N'xã'),
 (19414, 44, N'Xã Cửa Tùng', 'xa_cua_tung', N'xã'),
 (19429, 44, N'Xã Khe Sanh', 'xa_khe_sanh', N'xã'),
 (19432, 44, N'Xã Lao Bảo', 'xa_lao_bao', N'xã'),
 (19435, 44, N'Xã Hướng Lập', 'xa_huong_lap', N'xã'),
 (19441, 44, N'Xã Hướng Phùng', 'xa_huong_phung', N'xã'),
 (19462, 44, N'Xã Tân Lập', 'xa_tan_lap', N'xã'),
 (19483, 44, N'Xã A Dơi', 'xa_a_doi', N'xã'),
 (19489, 44, N'Xã Lìa', 'xa_lia', N'xã'),
 (19495, 44, N'Xã Gio Linh', 'xa_gio_linh', N'xã'),
 (19496, 44, N'Xã Cửa Việt', 'xa_cua_viet', N'xã'),
 (19501, 44, N'Xã Bến Hải', 'xa_ben_hai', N'xã'),
 (19537, 44, N'Xã Cồn Tiên', 'xa_con_tien', N'xã'),
 (19555, 44, N'Xã Hướng Hiệp', 'xa_huong_hiep', N'xã'),
 (19564, 44, N'Xã Đakrông', 'xa_dakrong', N'xã'),
 (19567, 44, N'Xã Ba Lòng', 'xa_ba_long', N'xã'),
 (19588, 44, N'Xã Tà Rụt', 'xa_ta_rut', N'xã'),
 (19594, 44, N'Xã La Lay', 'xa_la_lay', N'xã'),
 (19597, 44, N'Xã Cam Lộ', 'xa_cam_lo', N'xã'),
 (19603, 44, N'Xã Hiếu Giang', 'xa_hieu_giang', N'xã');

INSERT INTO #Wards (Code, ProvinceCode, Name, Codename, DivisionType) VALUES
 (19624, 44, N'Xã Triệu Phong', 'xa_trieu_phong', N'xã'),
 (19639, 44, N'Xã Nam Cửa Việt', 'xa_nam_cua_viet', N'xã'),
 (19645, 44, N'Xã Triệu Bình', 'xa_trieu_binh', N'xã'),
 (19654, 44, N'Xã Triệu Cơ', 'xa_trieu_co', N'xã'),
 (19669, 44, N'Xã Ái Tử', 'xa_ai_tu', N'xã'),
 (19681, 44, N'Xã Diên Sanh', 'xa_dien_sanh', N'xã'),
 (19699, 44, N'Xã Vĩnh Định', 'xa_vinh_dinh', N'xã'),
 (19702, 44, N'Xã Hải Lăng', 'xa_hai_lang', N'xã'),
 (19735, 44, N'Xã Nam Hải Lăng', 'xa_nam_hai_lang', N'xã'),
 (19741, 44, N'Xã Mỹ Thủy', 'xa_my_thuy', N'xã'),
 (19742, 44, N'Đặc khu Cồn Cỏ', 'dac_khu_con_co', N'đặc khu'),
 (19753, 46, N'Phường Phú Xuân', 'phuong_phu_xuan', N'phường'),
 (19774, 46, N'Phường Kim Long', 'phuong_kim_long', N'phường'),
 (19777, 46, N'Phường Vỹ Dạ', 'phuong_vy_da', N'phường'),
 (19789, 46, N'Phường Thuận Hóa', 'phuong_thuan_hoa', N'phường'),
 (19804, 46, N'Phường Hương An', 'phuong_huong_an', N'phường'),
 (19813, 46, N'Phường Thủy Xuân', 'phuong_thuy_xuan', N'phường'),
 (19815, 46, N'Phường An Cựu', 'phuong_an_cuu', N'phường'),
 (19819, 46, N'Phường Phong Điền', 'phuong_phong_dien', N'phường'),
 (19828, 46, N'Phường Phong Phú', 'phuong_phong_phu', N'phường'),
 (19831, 46, N'Phường Phong Dinh', 'phuong_phong_dinh', N'phường'),
 (19858, 46, N'Phường Phong Thái', 'phuong_phong_thai', N'phường'),
 (19867, 46, N'Xã Quảng Điền', 'xa_quang_dien', N'xã'),
 (19873, 46, N'Phường Phong Quảng', 'phuong_phong_quang', N'phường'),
 (19885, 46, N'Xã Đan Điền', 'xa_dan_dien', N'xã'),
 (19900, 46, N'Phường Thuận An', 'phuong_thuan_an', N'phường'),
 (19909, 46, N'Phường Dương Nỗ', 'phuong_duong_no', N'phường'),
 (19918, 46, N'Xã Phú Hồ', 'xa_phu_ho', N'xã'),
 (19930, 46, N'Phường Mỹ Thượng', 'phuong_my_thuong', N'phường'),
 (19942, 46, N'Xã Phú Vang', 'xa_phu_vang', N'xã'),
 (19945, 46, N'Xã Phú Vinh', 'xa_phu_vinh', N'xã'),
 (19960, 46, N'Phường Phú Bài', 'phuong_phu_bai', N'phường'),
 (19969, 46, N'Phường Thanh Thủy', 'phuong_thanh_thuy', N'phường'),
 (19975, 46, N'Phường Hương Thủy', 'phuong_huong_thuy', N'phường'),
 (19996, 46, N'Phường Hương Trà', 'phuong_huong_tra', N'phường'),
 (20014, 46, N'Phường Hóa Châu', 'phuong_hoa_chau', N'phường'),
 (20017, 46, N'Phường Kim Trà', 'phuong_kim_tra', N'phường'),
 (20035, 46, N'Xã Bình Điền', 'xa_binh_dien', N'xã'),
 (20044, 46, N'Xã A Lưới 2', 'xa_a_luoi_2', N'xã'),
 (20050, 46, N'Xã A Lưới 5', 'xa_a_luoi_5', N'xã'),
 (20056, 46, N'Xã A Lưới 1', 'xa_a_luoi_1', N'xã'),
 (20071, 46, N'Xã A Lưới 3', 'xa_a_luoi_3', N'xã'),
 (20101, 46, N'Xã A Lưới 4', 'xa_a_luoi_4', N'xã'),
 (20107, 46, N'Xã Phú Lộc', 'xa_phu_loc', N'xã'),
 (20122, 46, N'Xã Vinh Lộc', 'xa_vinh_loc', N'xã'),
 (20131, 46, N'Xã Hưng Lộc', 'xa_hung_loc', N'xã'),
 (20137, 46, N'Xã Chân Mây - Lăng Cô', 'xa_chan_may_lang_co', N'xã'),
 (20140, 46, N'Xã Lộc An', 'xa_loc_an', N'xã'),
 (20161, 46, N'Xã Khe Tre', 'xa_khe_tre', N'xã'),
 (20179, 46, N'Xã Nam Đông', 'xa_nam_dong', N'xã'),
 (20182, 46, N'Xã Long Quảng', 'xa_long_quang', N'xã'),
 (20194, 48, N'Phường Hải Vân', 'phuong_hai_van', N'phường'),
 (20197, 48, N'Phường Liên Chiểu', 'phuong_lien_chieu', N'phường'),
 (20200, 48, N'Phường Hòa Khánh', 'phuong_hoa_khanh', N'phường'),
 (20209, 48, N'Phường Thanh Khê', 'phuong_thanh_khe', N'phường'),
 (20242, 48, N'Phường Hải Châu', 'phuong_hai_chau', N'phường'),
 (20257, 48, N'Phường Hòa Cường', 'phuong_hoa_cuong', N'phường'),
 (20260, 48, N'Phường Cẩm Lệ', 'phuong_cam_le', N'phường'),
 (20263, 48, N'Phường Sơn Trà', 'phuong_son_tra', N'phường'),
 (20275, 48, N'Phường An Hải', 'phuong_an_hai', N'phường'),
 (20285, 48, N'Phường Ngũ Hành Sơn', 'phuong_ngu_hanh_son', N'phường'),
 (20305, 48, N'Phường An Khê', 'phuong_an_khe', N'phường'),
 (20308, 48, N'Xã Bà Nà', 'xa_ba_na', N'xã'),
 (20314, 48, N'Phường Hòa Xuân', 'phuong_hoa_xuan', N'phường'),
 (20320, 48, N'Xã Hòa Vang', 'xa_hoa_vang', N'xã'),
 (20332, 48, N'Xã Hòa Tiến', 'xa_hoa_tien', N'xã'),
 (20333, 48, N'Đặc khu Hoàng Sa', 'dac_khu_hoang_sa', N'đặc khu'),
 (20335, 48, N'Phường Bàn Thạch', 'phuong_ban_thach', N'phường'),
 (20341, 48, N'Phường Tam Kỳ', 'phuong_tam_ky', N'phường'),
 (20350, 48, N'Phường Hương Trà', 'phuong_huong_tra', N'phường'),
 (20356, 48, N'Phường Quảng Phú', 'phuong_quang_phu', N'phường'),
 (20364, 48, N'Xã Chiên Đàn', 'xa_chien_dan', N'xã'),
 (20380, 48, N'Xã Tây Hồ', 'xa_tay_ho', N'xã'),
 (20392, 48, N'Xã Phú Ninh', 'xa_phu_ninh', N'xã'),
 (20401, 48, N'Phường Hội An Tây', 'phuong_hoi_an_tay', N'phường'),
 (20410, 48, N'Phường Hội An', 'phuong_hoi_an', N'phường'),
 (20413, 48, N'Phường Hội An Đông', 'phuong_hoi_an_dong', N'phường'),
 (20434, 48, N'Xã Tân Hiệp', 'xa_tan_hiep', N'xã'),
 (20443, 48, N'Xã Hùng Sơn', 'xa_hung_son', N'xã'),
 (20455, 48, N'Xã Tây Giang', 'xa_tay_giang', N'xã'),
 (20458, 48, N'Xã Avương', 'xa_avuong', N'xã'),
 (20467, 48, N'Xã Đông Giang', 'xa_dong_giang', N'xã'),
 (20476, 48, N'Xã Sông Kôn', 'xa_song_kon', N'xã'),
 (20485, 48, N'Xã Sông Vàng', 'xa_song_vang', N'xã'),
 (20494, 48, N'Xã Bến Hiên', 'xa_ben_hien', N'xã'),
 (20500, 48, N'Xã Đại Lộc', 'xa_dai_loc', N'xã'),
 (20506, 48, N'Xã Thượng Đức', 'xa_thuong_duc', N'xã'),
 (20515, 48, N'Xã Hà Nha', 'xa_ha_nha', N'xã'),
 (20539, 48, N'Xã Vu Gia', 'xa_vu_gia', N'xã'),
 (20542, 48, N'Xã Phú Thuận', 'xa_phu_thuan', N'xã'),
 (20551, 48, N'Phường Điện Bàn', 'phuong_dien_ban', N'phường'),
 (20557, 48, N'Phường Điện Bàn Bắc', 'phuong_dien_ban_bac', N'phường'),
 (20569, 48, N'Xã Điện Bàn Tây', 'xa_dien_ban_tay', N'xã'),
 (20575, 48, N'Phường An Thắng', 'phuong_an_thang', N'phường'),
 (20579, 48, N'Phường Điện Bàn Đông', 'phuong_dien_ban_dong', N'phường'),
 (20587, 48, N'Xã Gò Nổi', 'xa_go_noi', N'xã'),
 (20599, 48, N'Xã Nam Phước', 'xa_nam_phuoc', N'xã'),
 (20611, 48, N'Xã Thu Bồn', 'xa_thu_bon', N'xã'),
 (20623, 48, N'Xã Duy Xuyên', 'xa_duy_xuyen', N'xã'),
 (20635, 48, N'Xã Duy Nghĩa', 'xa_duy_nghia', N'xã'),
 (20641, 48, N'Xã Quế Sơn', 'xa_que_son', N'xã'),
 (20650, 48, N'Xã Xuân Phú', 'xa_xuan_phu', N'xã'),
 (20656, 48, N'Xã Nông Sơn', 'xa_nong_son', N'xã'),
 (20662, 48, N'Xã Quế Sơn Trung', 'xa_que_son_trung', N'xã'),
 (20669, 48, N'Xã Quế Phước', 'xa_que_phuoc', N'xã'),
 (20695, 48, N'Xã Thạnh Mỹ', 'xa_thanh_my', N'xã'),
 (20698, 48, N'Xã La Êê', 'xa_la_ee', N'xã'),
 (20704, 48, N'Xã La Dêê', 'xa_la_dee', N'xã'),
 (20707, 48, N'Xã Nam Giang', 'xa_nam_giang', N'xã'),
 (20710, 48, N'Xã Bến Giằng', 'xa_ben_giang', N'xã'),
 (20716, 48, N'Xã Đắc Pring', 'xa_dac_pring', N'xã'),
 (20722, 48, N'Xã Khâm Đức', 'xa_kham_duc', N'xã'),
 (20728, 48, N'Xã Phước Hiệp', 'xa_phuoc_hiep', N'xã'),
 (20734, 48, N'Xã Phước Năng', 'xa_phuoc_nang', N'xã'),
 (20740, 48, N'Xã Phước Chánh', 'xa_phuoc_chanh', N'xã'),
 (20752, 48, N'Xã Phước Thành', 'xa_phuoc_thanh', N'xã'),
 (20767, 48, N'Xã Việt An', 'xa_viet_an', N'xã'),
 (20770, 48, N'Xã Phước Trà', 'xa_phuoc_tra', N'xã'),
 (20779, 48, N'Xã Hiệp Đức', 'xa_hiep_duc', N'xã'),
 (20791, 48, N'Xã Thăng Bình', 'xa_thang_binh', N'xã'),
 (20794, 48, N'Xã Thăng An', 'xa_thang_an', N'xã'),
 (20818, 48, N'Xã Đồng Dương', 'xa_dong_duong', N'xã'),
 (20827, 48, N'Xã Thăng Phú', 'xa_thang_phu', N'xã'),
 (20836, 48, N'Xã Thăng Trường', 'xa_thang_truong', N'xã'),
 (20848, 48, N'Xã Thăng Điền', 'xa_thang_dien', N'xã'),
 (20854, 48, N'Xã Tiên Phước', 'xa_tien_phuoc', N'xã'),
 (20857, 48, N'Xã Sơn Cẩm Hà', 'xa_son_cam_ha', N'xã'),
 (20875, 48, N'Xã Lãnh Ngọc', 'xa_lanh_ngoc', N'xã'),
 (20878, 48, N'Xã Thạnh Bình', 'xa_thanh_binh', N'xã'),
 (20900, 48, N'Xã Trà My', 'xa_tra_my', N'xã'),
 (20908, 48, N'Xã Trà Liên', 'xa_tra_lien', N'xã'),
 (20920, 48, N'Xã Trà Đốc', 'xa_tra_doc', N'xã'),
 (20923, 48, N'Xã Trà Tân', 'xa_tra_tan', N'xã'),
 (20929, 48, N'Xã Trà Giáp', 'xa_tra_giap', N'xã'),
 (20938, 48, N'Xã Trà Leng', 'xa_tra_leng', N'xã'),
 (20941, 48, N'Xã Trà Tập', 'xa_tra_tap', N'xã'),
 (20944, 48, N'Xã Nam Trà My', 'xa_nam_tra_my', N'xã'),
 (20950, 48, N'Xã Trà Linh', 'xa_tra_linh', N'xã'),
 (20959, 48, N'Xã Trà Vân', 'xa_tra_van', N'xã'),
 (20965, 48, N'Xã Núi Thành', 'xa_nui_thanh', N'xã'),
 (20971, 48, N'Xã Tam Xuân', 'xa_tam_xuan', N'xã'),
 (20977, 48, N'Xã Đức Phú', 'xa_duc_phu', N'xã'),
 (20984, 48, N'Xã Tam Anh', 'xa_tam_anh', N'xã'),
 (20992, 48, N'Xã Tam Hải', 'xa_tam_hai', N'xã'),
 (21004, 48, N'Xã Tam Mỹ', 'xa_tam_my', N'xã'),
 (21025, 51, N'Phường Cẩm Thành', 'phuong_cam_thanh', N'phường'),
 (21028, 51, N'Phường Nghĩa Lộ', 'phuong_nghia_lo', N'phường'),
 (21034, 51, N'Xã An Phú', 'xa_an_phu', N'xã'),
 (21040, 51, N'Xã Bình Sơn', 'xa_binh_son', N'xã'),
 (21061, 51, N'Xã Vạn Tường', 'xa_van_tuong', N'xã'),
 (21085, 51, N'Xã Bình Minh', 'xa_binh_minh', N'xã'),
 (21100, 51, N'Xã Bình Chương', 'xa_binh_chuong', N'xã'),
 (21109, 51, N'Xã Đông Sơn', 'xa_dong_son', N'xã'),
 (21115, 51, N'Xã Trà Bồng', 'xa_tra_bong', N'xã'),
 (21124, 51, N'Xã Thanh Bồng', 'xa_thanh_bong', N'xã'),
 (21127, 51, N'Xã Đông Trà Bồng', 'xa_dong_tra_bong', N'xã'),
 (21136, 51, N'Xã Cà Đam', 'xa_ca_dam', N'xã'),
 (21154, 51, N'Xã Tây Trà', 'xa_tay_tra', N'xã'),
 (21157, 51, N'Xã Tây Trà Bồng', 'xa_tay_tra_bong', N'xã'),
 (21172, 51, N'Phường Trương Quang Trọng', 'phuong_truong_quang_trong', N'phường'),
 (21181, 51, N'Xã Thọ Phong', 'xa_tho_phong', N'xã'),
 (21196, 51, N'Xã Trường Giang', 'xa_truong_giang', N'xã'),
 (21205, 51, N'Xã Ba Gia', 'xa_ba_gia', N'xã'),
 (21211, 51, N'Xã Tịnh Khê', 'xa_tinh_khe', N'xã'),
 (21220, 51, N'Xã Sơn Tịnh', 'xa_son_tinh', N'xã'),
 (21235, 51, N'Xã Tư Nghĩa', 'xa_tu_nghia', N'xã'),
 (21238, 51, N'Xã Vệ Giang', 'xa_ve_giang', N'xã'),
 (21244, 51, N'Xã Trà Giang', 'xa_tra_giang', N'xã'),
 (21250, 51, N'Xã Nghĩa Giang', 'xa_nghia_giang', N'xã'),
 (21289, 51, N'Xã Sơn Hà', 'xa_son_ha', N'xã'),
 (21292, 51, N'Xã Sơn Hạ', 'xa_son_ha', N'xã'),
 (21307, 51, N'Xã Sơn Linh', 'xa_son_linh', N'xã'),
 (21319, 51, N'Xã Sơn Thủy', 'xa_son_thuy', N'xã'),
 (21325, 51, N'Xã Sơn Kỳ', 'xa_son_ky', N'xã'),
 (21334, 51, N'Xã Sơn Tây Thượng', 'xa_son_tay_thuong', N'xã'),
 (21340, 51, N'Xã Sơn Tây', 'xa_son_tay', N'xã'),
 (21343, 51, N'Xã Sơn Tây Hạ', 'xa_son_tay_ha', N'xã'),
 (21349, 51, N'Xã Sơn Mai', 'xa_son_mai', N'xã'),
 (21361, 51, N'Xã Minh Long', 'xa_minh_long', N'xã'),
 (21364, 51, N'Xã Nghĩa Hành', 'xa_nghia_hanh', N'xã'),
 (21370, 51, N'Xã Phước Giang', 'xa_phuoc_giang', N'xã'),
 (21385, 51, N'Xã Đình Cương', 'xa_dinh_cuong', N'xã'),
 (21388, 51, N'Xã Thiện Tín', 'xa_thien_tin', N'xã'),
 (21400, 51, N'Xã Mộ Đức', 'xa_mo_duc', N'xã'),
 (21409, 51, N'Xã Long Phụng', 'xa_long_phung', N'xã'),
 (21421, 51, N'Xã Mỏ Cày', 'xa_mo_cay', N'xã'),
 (21433, 51, N'Xã Lân Phong', 'xa_lan_phong', N'xã'),
 (21439, 51, N'Phường Đức Phổ', 'phuong_duc_pho', N'phường'),
 (21451, 51, N'Phường Trà Câu', 'phuong_tra_cau', N'phường'),
 (21457, 51, N'Xã Nguyễn Nghiêm', 'xa_nguyen_nghiem', N'xã'),
 (21472, 51, N'Xã Khánh Cường', 'xa_khanh_cuong', N'xã'),
 (21478, 51, N'Phường Sa Huỳnh', 'phuong_sa_huynh', N'phường'),
 (21484, 51, N'Xã Ba Tơ', 'xa_ba_to', N'xã'),
 (21490, 51, N'Xã Ba Vinh', 'xa_ba_vinh', N'xã'),
 (21496, 51, N'Xã Ba Động', 'xa_ba_dong', N'xã'),
 (21499, 51, N'Xã Ba Dinh', 'xa_ba_dinh', N'xã'),
 (21520, 51, N'Xã Đặng Thùy Trâm', 'xa_dang_thuy_tram', N'xã'),
 (21523, 51, N'Xã Ba Tô', 'xa_ba_to', N'xã'),
 (21529, 51, N'Xã Ba Vì', 'xa_ba_vi', N'xã'),
 (21538, 51, N'Xã Ba Xa', 'xa_ba_xa', N'xã'),
 (21548, 51, N'Đặc khu Lý Sơn', 'dac_khu_ly_son', N'đặc khu'),
 (21553, 52, N'Phường Quy Nhơn Bắc', 'phuong_quy_nhon_bac', N'phường'),
 (21583, 52, N'Phường Quy Nhơn', 'phuong_quy_nhon', N'phường'),
 (21589, 52, N'Phường Quy Nhơn Tây', 'phuong_quy_nhon_tay', N'phường'),
 (21592, 52, N'Phường Quy Nhơn Nam', 'phuong_quy_nhon_nam', N'phường'),
 (21601, 52, N'Phường Quy Nhơn Đông', 'phuong_quy_nhon_dong', N'phường'),
 (21607, 52, N'Xã Nhơn Châu', 'xa_nhon_chau', N'xã'),
 (21609, 52, N'Xã An Lão', 'xa_an_lao', N'xã'),
 (21616, 52, N'Xã An Vinh', 'xa_an_vinh', N'xã'),
 (21622, 52, N'Xã An Toàn', 'xa_an_toan', N'xã'),
 (21628, 52, N'Xã An Hòa', 'xa_an_hoa', N'xã'),
 (21637, 52, N'Phường Tam Quan', 'phuong_tam_quan', N'phường'),
 (21640, 52, N'Phường Bồng Sơn', 'phuong_bong_son', N'phường'),
 (21655, 52, N'Phường Hoài Nhơn Bắc', 'phuong_hoai_nhon_bac', N'phường'),
 (21661, 52, N'Phường Hoài Nhơn Tây', 'phuong_hoai_nhon_tay', N'phường'),
 (21664, 52, N'Phường Hoài Nhơn', 'phuong_hoai_nhon', N'phường'),
 (21670, 52, N'Phường Hoài Nhơn Đông', 'phuong_hoai_nhon_dong', N'phường'),
 (21673, 52, N'Phường Hoài Nhơn Nam', 'phuong_hoai_nhon_nam', N'phường'),
 (21688, 52, N'Xã Hoài Ân', 'xa_hoai_an', N'xã'),
 (21697, 52, N'Xã Ân Hảo', 'xa_an_hao', N'xã'),
 (21703, 52, N'Xã Vạn Đức', 'xa_van_duc', N'xã'),
 (21715, 52, N'Xã Ân Tường', 'xa_an_tuong', N'xã'),
 (21727, 52, N'Xã Kim Sơn', 'xa_kim_son', N'xã'),
 (21730, 52, N'Xã Phù Mỹ', 'xa_phu_my', N'xã'),
 (21733, 52, N'Xã Bình Dương', 'xa_binh_duong', N'xã'),
 (21739, 52, N'Xã Phù Mỹ Bắc', 'xa_phu_my_bac', N'xã'),
 (21751, 52, N'Xã Phù Mỹ Đông', 'xa_phu_my_dong', N'xã'),
 (21757, 52, N'Xã Phù Mỹ Tây', 'xa_phu_my_tay', N'xã'),
 (21769, 52, N'Xã An Lương', 'xa_an_luong', N'xã'),
 (21775, 52, N'Xã Phù Mỹ Nam', 'xa_phu_my_nam', N'xã'),
 (21786, 52, N'Xã Vĩnh Thạnh', 'xa_vinh_thanh', N'xã'),
 (21787, 52, N'Xã Vĩnh Sơn', 'xa_vinh_son', N'xã'),
 (21796, 52, N'Xã Vĩnh Thịnh', 'xa_vinh_thinh', N'xã'),
 (21805, 52, N'Xã Vĩnh Quang', 'xa_vinh_quang', N'xã'),
 (21808, 52, N'Xã Tây Sơn', 'xa_tay_son', N'xã'),
 (21817, 52, N'Xã Bình Hiệp', 'xa_binh_hiep', N'xã'),
 (21820, 52, N'Xã Bình Khê', 'xa_binh_khe', N'xã'),
 (21829, 52, N'Xã Bình An', 'xa_binh_an', N'xã'),
 (21835, 52, N'Xã Bình Phú', 'xa_binh_phu', N'xã'),
 (21853, 52, N'Xã Phù Cát', 'xa_phu_cat', N'xã'),
 (21859, 52, N'Xã Đề Gi', 'xa_de_gi', N'xã'),
 (21868, 52, N'Xã Hội Sơn', 'xa_hoi_son', N'xã'),
 (21871, 52, N'Xã Hòa Hội', 'xa_hoa_hoi', N'xã'),
 (21880, 52, N'Xã Cát Tiến', 'xa_cat_tien', N'xã'),
 (21892, 52, N'Xã Xuân An', 'xa_xuan_an', N'xã'),
 (21901, 52, N'Xã Ngô Mây', 'xa_ngo_may', N'xã'),
 (21907, 52, N'Phường Bình Định', 'phuong_binh_dinh', N'phường'),
 (21910, 52, N'Phường An Nhơn', 'phuong_an_nhon', N'phường'),
 (21925, 52, N'Phường An Nhơn Bắc', 'phuong_an_nhon_bac', N'phường'),
 (21934, 52, N'Phường An Nhơn Đông', 'phuong_an_nhon_dong', N'phường'),
 (21940, 52, N'Xã An Nhơn Tây', 'xa_an_nhon_tay', N'xã'),
 (21943, 52, N'Phường An Nhơn Nam', 'phuong_an_nhon_nam', N'phường'),
 (21952, 52, N'Xã Tuy Phước', 'xa_tuy_phuoc', N'xã'),
 (21964, 52, N'Xã Tuy Phước Bắc', 'xa_tuy_phuoc_bac', N'xã'),
 (21970, 52, N'Xã Tuy Phước Đông', 'xa_tuy_phuoc_dong', N'xã'),
 (21985, 52, N'Xã Tuy Phước Tây', 'xa_tuy_phuoc_tay', N'xã'),
 (21994, 52, N'Xã Vân Canh', 'xa_van_canh', N'xã'),
 (21997, 52, N'Xã Canh Liên', 'xa_canh_lien', N'xã'),
 (22006, 52, N'Xã Canh Vinh', 'xa_canh_vinh', N'xã'),
 (22015, 66, N'Phường Tuy Hòa', 'phuong_tuy_hoa', N'phường'),
 (22045, 66, N'Phường Bình Kiến', 'phuong_binh_kien', N'phường'),
 (22051, 66, N'Phường Sông Cầu', 'phuong_song_cau', N'phường'),
 (22057, 66, N'Xã Xuân Lộc', 'xa_xuan_loc', N'xã'),
 (22060, 66, N'Xã Xuân Cảnh', 'xa_xuan_canh', N'xã'),
 (22075, 66, N'Xã Xuân Thọ', 'xa_xuan_tho', N'xã'),
 (22076, 66, N'Phường Xuân Đài', 'phuong_xuan_dai', N'phường'),
 (22081, 66, N'Xã Đồng Xuân', 'xa_dong_xuan', N'xã'),
 (22090, 66, N'Xã Xuân Lãnh', 'xa_xuan_lanh', N'xã'),
 (22096, 66, N'Xã Phú Mỡ', 'xa_phu_mo', N'xã'),
 (22111, 66, N'Xã Xuân Phước', 'xa_xuan_phuoc', N'xã'),
 (22114, 66, N'Xã Tuy An Bắc', 'xa_tuy_an_bac', N'xã'),
 (22120, 66, N'Xã Tuy An Đông', 'xa_tuy_an_dong', N'xã'),
 (22132, 66, N'Xã Tuy An Tây', 'xa_tuy_an_tay', N'xã'),
 (22147, 66, N'Xã Ô Loan', 'xa_o_loan', N'xã'),
 (22153, 66, N'Xã Tuy An Nam', 'xa_tuy_an_nam', N'xã'),
 (22165, 66, N'Xã Sơn Hòa', 'xa_son_hoa', N'xã'),
 (22171, 66, N'Xã Tây Sơn', 'xa_tay_son', N'xã'),
 (22177, 66, N'Xã Vân Hòa', 'xa_van_hoa', N'xã'),
 (22192, 66, N'Xã Suối Trai', 'xa_suoi_trai', N'xã'),
 (22207, 66, N'Xã Sông Hinh', 'xa_song_hinh', N'xã'),
 (22222, 66, N'Xã Đức Bình', 'xa_duc_binh', N'xã'),
 (22225, 66, N'Xã Ea Bá', 'xa_ea_ba', N'xã'),
 (22237, 66, N'Xã Ea Ly', 'xa_ea_ly', N'xã'),
 (22240, 66, N'Phường Phú Yên', 'phuong_phu_yen', N'phường'),
 (22250, 66, N'Xã Sơn Thành', 'xa_son_thanh', N'xã'),
 (22255, 66, N'Xã Tây Hòa', 'xa_tay_hoa', N'xã'),
 (22258, 66, N'Phường Đông Hòa', 'phuong_dong_hoa', N'phường'),
 (22261, 66, N'Phường Hòa Hiệp', 'phuong_hoa_hiep', N'phường'),
 (22276, 66, N'Xã Hòa Thịnh', 'xa_hoa_thinh', N'xã'),
 (22285, 66, N'Xã Hòa Mỹ', 'xa_hoa_my', N'xã'),
 (22291, 66, N'Xã Hòa Xuân', 'xa_hoa_xuan', N'xã'),
 (22303, 66, N'Xã Phú Hòa 2', 'xa_phu_hoa_2', N'xã'),
 (22319, 66, N'Xã Phú Hòa 1', 'xa_phu_hoa_1', N'xã'),
 (22333, 56, N'Phường Bắc Nha Trang', 'phuong_bac_nha_trang', N'phường'),
 (22366, 56, N'Phường Nha Trang', 'phuong_nha_trang', N'phường'),
 (22390, 56, N'Phường Tây Nha Trang', 'phuong_tay_nha_trang', N'phường'),
 (22402, 56, N'Phường Nam Nha Trang', 'phuong_nam_nha_trang', N'phường'),
 (22411, 56, N'Phường Bắc Cam Ranh', 'phuong_bac_cam_ranh', N'phường'),
 (22420, 56, N'Phường Cam Ranh', 'phuong_cam_ranh', N'phường'),
 (22423, 56, N'Phường Ba Ngòi', 'phuong_ba_ngoi', N'phường'),
 (22432, 56, N'Phường Cam Linh', 'phuong_cam_linh', N'phường'),
 (22435, 56, N'Xã Cam Hiệp', 'xa_cam_hiep', N'xã'),
 (22453, 56, N'Xã Cam Lâm', 'xa_cam_lam', N'xã'),
 (22465, 56, N'Xã Cam An', 'xa_cam_an', N'xã'),
 (22480, 56, N'Xã Nam Cam Ranh', 'xa_nam_cam_ranh', N'xã'),
 (22489, 56, N'Xã Vạn Ninh', 'xa_van_ninh', N'xã'),
 (22498, 56, N'Xã Tu Bông', 'xa_tu_bong', N'xã'),
 (22504, 56, N'Xã Đại Lãnh', 'xa_dai_lanh', N'xã'),
 (22516, 56, N'Xã Vạn Thắng', 'xa_van_thang', N'xã'),
 (22525, 56, N'Xã Vạn Hưng', 'xa_van_hung', N'xã'),
 (22528, 56, N'Phường Ninh Hòa', 'phuong_ninh_hoa', N'phường'),
 (22546, 56, N'Xã Bắc Ninh Hòa', 'xa_bac_ninh_hoa', N'xã'),
 (22552, 56, N'Xã Tây Ninh Hòa', 'xa_tay_ninh_hoa', N'xã'),
 (22558, 56, N'Xã Hòa Trí', 'xa_hoa_tri', N'xã'),
 (22561, 56, N'Phường Đông Ninh Hòa', 'phuong_dong_ninh_hoa', N'phường'),
 (22576, 56, N'Xã Tân Định', 'xa_tan_dinh', N'xã'),
 (22591, 56, N'Phường Hòa Thắng', 'phuong_hoa_thang', N'phường'),
 (22597, 56, N'Xã Nam Ninh Hòa', 'xa_nam_ninh_hoa', N'xã'),
 (22609, 56, N'Xã Khánh Vĩnh', 'xa_khanh_vinh', N'xã'),
 (22612, 56, N'Xã Trung Khánh Vĩnh', 'xa_trung_khanh_vinh', N'xã'),
 (22615, 56, N'Xã Bắc Khánh Vĩnh', 'xa_bac_khanh_vinh', N'xã'),
 (22624, 56, N'Xã Tây Khánh Vĩnh', 'xa_tay_khanh_vinh', N'xã'),
 (22648, 56, N'Xã Nam Khánh Vĩnh', 'xa_nam_khanh_vinh', N'xã'),
 (22651, 56, N'Xã Diên Khánh', 'xa_dien_khanh', N'xã'),
 (22657, 56, N'Xã Diên Điền', 'xa_dien_dien', N'xã'),
 (22660, 56, N'Xã Diên Lâm', 'xa_dien_lam', N'xã'),
 (22672, 56, N'Xã Diên Thọ', 'xa_dien_tho', N'xã'),
 (22678, 56, N'Xã Diên Lạc', 'xa_dien_lac', N'xã'),
 (22702, 56, N'Xã Suối Hiệp', 'xa_suoi_hiep', N'xã'),
 (22708, 56, N'Xã Suối Dầu', 'xa_suoi_dau', N'xã'),
 (22714, 56, N'Xã Khánh Sơn', 'xa_khanh_son', N'xã'),
 (22720, 56, N'Xã Tây Khánh Sơn', 'xa_tay_khanh_son', N'xã'),
 (22732, 56, N'Xã Đông Khánh Sơn', 'xa_dong_khanh_son', N'xã'),
 (22736, 56, N'Đặc khu Trường Sa', 'dac_khu_truong_sa', N'đặc khu'),
 (22738, 56, N'Phường Đô Vinh', 'phuong_do_vinh', N'phường'),
 (22741, 56, N'Phường Bảo An', 'phuong_bao_an', N'phường'),
 (22759, 56, N'Phường Phan Rang', 'phuong_phan_rang', N'phường'),
 (22780, 56, N'Phường Đông Hải', 'phuong_dong_hai', N'phường'),
 (22786, 56, N'Xã Bác Ái Tây', 'xa_bac_ai_tay', N'xã'),
 (22795, 56, N'Xã Bác Ái', 'xa_bac_ai', N'xã'),
 (22801, 56, N'Xã Bác Ái Đông', 'xa_bac_ai_dong', N'xã'),
 (22810, 56, N'Xã Ninh Sơn', 'xa_ninh_son', N'xã'),
 (22813, 56, N'Xã Lâm Sơn', 'xa_lam_son', N'xã'),
 (22822, 56, N'Xã Mỹ Sơn', 'xa_my_son', N'xã'),
 (22828, 56, N'Xã Anh Dũng', 'xa_anh_dung', N'xã'),
 (22834, 56, N'Phường Ninh Chử', 'phuong_ninh_chu', N'phường'),
 (22840, 56, N'Xã Công Hải', 'xa_cong_hai', N'xã'),
 (22846, 56, N'Xã Vĩnh Hải', 'xa_vinh_hai', N'xã'),
 (22849, 56, N'Xã Thuận Bắc', 'xa_thuan_bac', N'xã'),
 (22852, 56, N'Xã Ninh Hải', 'xa_ninh_hai', N'xã'),
 (22861, 56, N'Xã Xuân Hải', 'xa_xuan_hai', N'xã'),
 (22870, 56, N'Xã Ninh Phước', 'xa_ninh_phuoc', N'xã'),
 (22873, 56, N'Xã Phước Hậu', 'xa_phuoc_hau', N'xã'),
 (22888, 56, N'Xã Phước Dinh', 'xa_phuoc_dinh', N'xã'),
 (22891, 56, N'Xã Phước Hữu', 'xa_phuoc_huu', N'xã'),
 (22897, 56, N'Xã Thuận Nam', 'xa_thuan_nam', N'xã'),
 (22900, 56, N'Xã Phước Hà', 'xa_phuoc_ha', N'xã'),
 (22909, 56, N'Xã Cà Ná', 'xa_ca_na', N'xã'),
 (22918, 68, N'Phường Mũi Né', 'phuong_mui_ne', N'phường'),
 (22924, 68, N'Phường Phú Thuỷ', 'phuong_phu_thuy', N'phường'),
 (22933, 68, N'Phường Hàm Thắng', 'phuong_ham_thang', N'phường'),
 (22945, 68, N'Phường Phan Thiết', 'phuong_phan_thiet', N'phường'),
 (22954, 68, N'Phường Tiến Thành', 'phuong_tien_thanh', N'phường'),
 (22960, 68, N'Phường Bình Thuận', 'phuong_binh_thuan', N'phường'),
 (22963, 68, N'Xã Tuyên Quang', 'xa_tuyen_quang', N'xã'),
 (22969, 68, N'Xã Liên Hương', 'xa_lien_huong', N'xã'),
 (22972, 68, N'Xã Phan Rí Cửa', 'xa_phan_ri_cua', N'xã'),
 (22978, 68, N'Xã Tuy Phong', 'xa_tuy_phong', N'xã'),
 (22981, 68, N'Xã Vĩnh Hảo', 'xa_vinh_hao', N'xã'),
 (23005, 68, N'Xã Bắc Bình', 'xa_bac_binh', N'xã'),
 (23008, 68, N'Xã Phan Sơn', 'xa_phan_son', N'xã'),
 (23020, 68, N'Xã Hải Ninh', 'xa_hai_ninh', N'xã'),
 (23023, 68, N'Xã Sông Lũy', 'xa_song_luy', N'xã'),
 (23032, 68, N'Xã Lương Sơn', 'xa_luong_son', N'xã'),
 (23041, 68, N'Xã Hồng Thái', 'xa_hong_thai', N'xã'),
 (23053, 68, N'Xã Hòa Thắng', 'xa_hoa_thang', N'xã'),
 (23059, 68, N'Xã Hàm Thuận', 'xa_ham_thuan', N'xã'),
 (23065, 68, N'Xã La Dạ', 'xa_la_da', N'xã'),
 (23074, 68, N'Xã Đông Giang', 'xa_dong_giang', N'xã'),
 (23086, 68, N'Xã Hồng Sơn', 'xa_hong_son', N'xã'),
 (23089, 68, N'Xã Hàm Thuận Bắc', 'xa_ham_thuan_bac', N'xã'),
 (23095, 68, N'Xã Hàm Liêm', 'xa_ham_liem', N'xã'),
 (23110, 68, N'Xã Hàm Thuận Nam', 'xa_ham_thuan_nam', N'xã'),
 (23122, 68, N'Xã Hàm Thạnh', 'xa_ham_thanh', N'xã'),
 (23128, 68, N'Xã Hàm Kiệm', 'xa_ham_kiem', N'xã'),
 (23134, 68, N'Xã Tân Lập', 'xa_tan_lap', N'xã'),
 (23143, 68, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (23149, 68, N'Xã Tánh Linh', 'xa_tanh_linh', N'xã'),
 (23152, 68, N'Xã Bắc Ruộng', 'xa_bac_ruong', N'xã'),
 (23158, 68, N'Xã Nghị Đức', 'xa_nghi_duc', N'xã'),
 (23173, 68, N'Xã Đồng Kho', 'xa_dong_kho', N'xã'),
 (23188, 68, N'Xã Suối Kiết', 'xa_suoi_kiet', N'xã'),
 (23191, 68, N'Xã Đức Linh', 'xa_duc_linh', N'xã'),
 (23194, 68, N'Xã Hoài Đức', 'xa_hoai_duc', N'xã'),
 (23200, 68, N'Xã Nam Thành', 'xa_nam_thanh', N'xã'),
 (23227, 68, N'Xã Trà Tân', 'xa_tra_tan', N'xã'),
 (23230, 68, N'Xã Tân Minh', 'xa_tan_minh', N'xã'),
 (23231, 68, N'Phường Phước Hội', 'phuong_phuoc_hoi', N'phường'),
 (23235, 68, N'Phường La Gi', 'phuong_la_gi', N'phường'),
 (23236, 68, N'Xã Hàm Tân', 'xa_ham_tan', N'xã'),
 (23246, 68, N'Xã Tân Hải', 'xa_tan_hai', N'xã'),
 (23266, 68, N'Xã Sơn Mỹ', 'xa_son_my', N'xã'),
 (23272, 68, N'Đặc khu Phú Quý', 'dac_khu_phu_quy', N'đặc khu'),
 (23284, 51, N'Phường Đăk Cấm', 'phuong_dak_cam', N'phường'),
 (23293, 51, N'Phường Kon Tum', 'phuong_kon_tum', N'phường'),
 (23302, 51, N'Phường Đăk Bla', 'phuong_dak_bla', N'phường'),
 (23317, 51, N'Xã Ngọk Bay', 'xa_ngok_bay', N'xã'),
 (23326, 51, N'Xã Ia Chim', 'xa_ia_chim', N'xã'),
 (23332, 51, N'Xã Đăk Rơ Wa', 'xa_dak_ro_wa', N'xã'),
 (23341, 51, N'Xã Đăk Pék', 'xa_dak_pek', N'xã'),
 (23344, 51, N'Xã Đăk Plô', 'xa_dak_plo', N'xã'),
 (23356, 51, N'Xã Xốp', 'xa_xop', N'xã'),
 (23365, 51, N'Xã Ngọc Linh', 'xa_ngoc_linh', N'xã'),
 (23368, 51, N'Xã Đăk Long', 'xa_dak_long', N'xã'),
 (23374, 51, N'Xã Đăk Môn', 'xa_dak_mon', N'xã'),
 (23377, 51, N'Xã Bờ Y', 'xa_bo_y', N'xã'),
 (23383, 51, N'Xã Dục Nông', 'xa_duc_nong', N'xã'),
 (23392, 51, N'Xã Sa Loong', 'xa_sa_loong', N'xã'),
 (23401, 51, N'Xã Đăk Tô', 'xa_dak_to', N'xã'),
 (23416, 51, N'Xã Đăk Sao', 'xa_dak_sao', N'xã'),
 (23419, 51, N'Xã Đăk Tờ Kan', 'xa_dak_to_kan', N'xã'),
 (23425, 51, N'Xã Tu Mơ Rông', 'xa_tu_mo_rong', N'xã'),
 (23428, 51, N'Xã Ngọk Tụ', 'xa_ngok_tu', N'xã'),
 (23430, 51, N'Xã Kon Đào', 'xa_kon_dao', N'xã'),
 (23446, 51, N'Xã Măng Ri', 'xa_mang_ri', N'xã'),
 (23455, 51, N'Xã Măng Bút', 'xa_mang_but', N'xã'),
 (23473, 51, N'Xã Măng Đen', 'xa_mang_den', N'xã'),
 (23476, 51, N'Xã Kon Plông', 'xa_kon_plong', N'xã'),
 (23479, 51, N'Xã Đăk Rve', 'xa_dak_rve', N'xã'),
 (23485, 51, N'Xã Đăk Kôi', 'xa_dak_koi', N'xã'),
 (23497, 51, N'Xã Kon Braih', 'xa_kon_braih', N'xã'),
 (23500, 51, N'Xã Đăk Hà', 'xa_dak_ha', N'xã'),
 (23504, 51, N'Xã Đăk Pxi', 'xa_dak_pxi', N'xã'),
 (23510, 51, N'Xã Đăk Ui', 'xa_dak_ui', N'xã'),
 (23512, 51, N'Xã Đăk Mar', 'xa_dak_mar', N'xã'),
 (23515, 51, N'Xã Ngọk Réo', 'xa_ngok_reo', N'xã'),
 (23527, 51, N'Xã Sa Thầy', 'xa_sa_thay', N'xã'),
 (23530, 51, N'Xã Rờ Kơi', 'xa_ro_koi', N'xã'),
 (23534, 51, N'Xã Sa Bình', 'xa_sa_binh', N'xã'),
 (23535, 51, N'Xã Ia Đal', 'xa_ia_dal', N'xã'),
 (23536, 51, N'Xã Mô Rai', 'xa_mo_rai', N'xã'),
 (23538, 51, N'Xã Ia Tơi', 'xa_ia_toi', N'xã'),
 (23548, 51, N'Xã Ya Ly', 'xa_ya_ly', N'xã'),
 (23563, 52, N'Phường Diên Hồng', 'phuong_dien_hong', N'phường'),
 (23575, 52, N'Phường Pleiku', 'phuong_pleiku', N'phường'),
 (23584, 52, N'Phường Thống Nhất', 'phuong_thong_nhat', N'phường'),
 (23586, 52, N'Phường Hội Phú', 'phuong_hoi_phu', N'phường'),
 (23590, 52, N'Xã Biển Hồ', 'xa_bien_ho', N'xã'),
 (23602, 52, N'Phường An Phú', 'phuong_an_phu', N'phường'),
 (23611, 52, N'Xã Gào', 'xa_gao', N'xã'),
 (23614, 52, N'Phường An Bình', 'phuong_an_binh', N'phường'),
 (23617, 52, N'Phường An Khê', 'phuong_an_khe', N'phường'),
 (23629, 52, N'Xã Cửu An', 'xa_cuu_an', N'xã'),
 (23638, 52, N'Xã Kbang', 'xa_kbang', N'xã'),
 (23644, 52, N'Xã Đak Rong', 'xa_dak_rong', N'xã'),
 (23647, 52, N'Xã Sơn Lang', 'xa_son_lang', N'xã'),
 (23650, 52, N'Xã Krong', 'xa_krong', N'xã'),
 (23668, 52, N'Xã Tơ Tung', 'xa_to_tung', N'xã'),
 (23674, 52, N'Xã Kông Bơ La', 'xa_kong_bo_la', N'xã'),
 (23677, 52, N'Xã Đak Đoa', 'xa_dak_doa', N'xã'),
 (23683, 52, N'Xã Đak Sơmei', 'xa_dak_somei', N'xã'),
 (23701, 52, N'Xã Kon Gang', 'xa_kon_gang', N'xã'),
 (23710, 52, N'Xã Ia Băng', 'xa_ia_bang', N'xã'),
 (23714, 52, N'Xã KDang', 'xa_kdang', N'xã'),
 (23722, 52, N'Xã Chư Păh', 'xa_chu_pah', N'xã'),
 (23728, 52, N'Xã Ia Khươl', 'xa_ia_khuol', N'xã'),
 (23734, 52, N'Xã Ia Ly', 'xa_ia_ly', N'xã'),
 (23749, 52, N'Xã Ia Phí', 'xa_ia_phi', N'xã'),
 (23764, 52, N'Xã Ia Grai', 'xa_ia_grai', N'xã'),
 (23767, 52, N'Xã Ia Hrung', 'xa_ia_hrung', N'xã'),
 (23776, 52, N'Xã Ia Krái', 'xa_ia_krai', N'xã'),
 (23782, 52, N'Xã Ia O', 'xa_ia_o', N'xã'),
 (23788, 52, N'Xã Ia Chia', 'xa_ia_chia', N'xã'),
 (23794, 52, N'Xã Mang Yang', 'xa_mang_yang', N'xã'),
 (23798, 52, N'Xã Ayun', 'xa_ayun', N'xã'),
 (23799, 52, N'Xã Hra', 'xa_hra', N'xã'),
 (23812, 52, N'Xã Lơ Pang', 'xa_lo_pang', N'xã'),
 (23818, 52, N'Xã Kon Chiêng', 'xa_kon_chieng', N'xã'),
 (23824, 52, N'Xã Kông Chro', 'xa_kong_chro', N'xã'),
 (23830, 52, N'Xã Chư Krey', 'xa_chu_krey', N'xã'),
 (23833, 52, N'Xã Ya Ma', 'xa_ya_ma', N'xã'),
 (23839, 52, N'Xã SRó', 'xa_sro', N'xã'),
 (23842, 52, N'Xã Đăk Song', 'xa_dak_song', N'xã'),
 (23851, 52, N'Xã Chơ Long', 'xa_cho_long', N'xã'),
 (23857, 52, N'Xã Đức Cơ', 'xa_duc_co', N'xã'),
 (23866, 52, N'Xã Ia Krêl', 'xa_ia_krel', N'xã'),
 (23869, 52, N'Xã Ia Dơk', 'xa_ia_dok', N'xã'),
 (23872, 52, N'Xã Ia Dom', 'xa_ia_dom', N'xã'),
 (23881, 52, N'Xã Ia Pnôn', 'xa_ia_pnon', N'xã'),
 (23884, 52, N'Xã Ia Nan', 'xa_ia_nan', N'xã'),
 (23887, 52, N'Xã Chư Prông', 'xa_chu_prong', N'xã'),
 (23896, 52, N'Xã Bàu Cạn', 'xa_bau_can', N'xã'),
 (23908, 52, N'Xã Ia Tôr', 'xa_ia_tor', N'xã'),
 (23911, 52, N'Xã Ia Boòng', 'xa_ia_boong', N'xã'),
 (23917, 52, N'Xã Ia Púch', 'xa_ia_puch', N'xã'),
 (23926, 52, N'Xã Ia Pia', 'xa_ia_pia', N'xã'),
 (23935, 52, N'Xã Ia Lâu', 'xa_ia_lau', N'xã'),
 (23938, 52, N'Xã Ia Mơ', 'xa_ia_mo', N'xã'),
 (23941, 52, N'Xã Chư Sê', 'xa_chu_se', N'xã'),
 (23942, 52, N'Xã Chư Pưh', 'xa_chu_puh', N'xã'),
 (23947, 52, N'Xã Bờ Ngoong', 'xa_bo_ngoong', N'xã'),
 (23954, 52, N'Xã Al Bá', 'xa_al_ba', N'xã'),
 (23971, 52, N'Xã Ia Hrú', 'xa_ia_hru', N'xã'),
 (23977, 52, N'Xã Ia Ko', 'xa_ia_ko', N'xã'),
 (23986, 52, N'Xã Ia Le', 'xa_ia_le', N'xã'),
 (23995, 52, N'Xã Đak Pơ', 'xa_dak_po', N'xã'),
 (24007, 52, N'Xã Ya Hội', 'xa_ya_hoi', N'xã'),
 (24013, 52, N'Xã Pờ Tó', 'xa_po_to', N'xã'),
 (24022, 52, N'Xã Ia Pa', 'xa_ia_pa', N'xã'),
 (24028, 52, N'Xã Ia Tul', 'xa_ia_tul', N'xã'),
 (24043, 52, N'Xã Phú Thiện', 'xa_phu_thien', N'xã'),
 (24044, 52, N'Phường Ayun Pa', 'phuong_ayun_pa', N'phường'),
 (24049, 52, N'Xã Chư A Thai', 'xa_chu_a_thai', N'xã'),
 (24061, 52, N'Xã Ia Hiao', 'xa_ia_hiao', N'xã'),
 (24065, 52, N'Xã Ia Rbol', 'xa_ia_rbol', N'xã'),
 (24073, 52, N'Xã Ia Sao', 'xa_ia_sao', N'xã'),
 (24076, 52, N'Xã Phú Túc', 'xa_phu_tuc', N'xã'),
 (24100, 52, N'Xã Ia Dreh', 'xa_ia_dreh', N'xã'),
 (24109, 52, N'Xã Uar', 'xa_uar', N'xã'),
 (24112, 52, N'Xã Ia Rsai', 'xa_ia_rsai', N'xã'),
 (24121, 66, N'Phường Tân Lập', 'phuong_tan_lap', N'phường'),
 (24133, 66, N'Phường Buôn Ma Thuột', 'phuong_buon_ma_thuot', N'phường'),
 (24154, 66, N'Phường Thành Nhất', 'phuong_thanh_nhat', N'phường'),
 (24163, 66, N'Phường Tân An', 'phuong_tan_an', N'phường'),
 (24169, 66, N'Phường Ea Kao', 'phuong_ea_kao', N'phường'),
 (24175, 66, N'Xã Hòa Phú', 'xa_hoa_phu', N'xã'),
 (24181, 66, N'Xã Ea Drăng', 'xa_ea_drang', N'xã'),
 (24184, 66, N'Xã Ea H''Leo', 'xa_ea_hleo', N'xã'),
 (24187, 66, N'Xã Ea Hiao', 'xa_ea_hiao', N'xã'),
 (24193, 66, N'Xã Ea Wy', 'xa_ea_wy', N'xã'),
 (24208, 66, N'Xã Ea Khăl', 'xa_ea_khal', N'xã'),
 (24211, 66, N'Xã Ea Súp', 'xa_ea_sup', N'xã'),
 (24214, 66, N'Xã Ia Lốp', 'xa_ia_lop', N'xã'),
 (24217, 66, N'Xã Ea Rốk', 'xa_ea_rok', N'xã'),
 (24221, 66, N'Xã Ia Rvê', 'xa_ia_rve', N'xã'),
 (24229, 66, N'Xã Ea Bung', 'xa_ea_bung', N'xã'),
 (24235, 66, N'Xã Buôn Đôn', 'xa_buon_don', N'xã'),
 (24241, 66, N'Xã Ea Wer', 'xa_ea_wer', N'xã'),
 (24250, 66, N'Xã Ea Nuôl', 'xa_ea_nuol', N'xã'),
 (24259, 66, N'Xã Quảng Phú', 'xa_quang_phu', N'xã'),
 (24265, 66, N'Xã Ea Kiết', 'xa_ea_kiet', N'xã'),
 (24277, 66, N'Xã Ea Tul', 'xa_ea_tul', N'xã'),
 (24280, 66, N'Xã Cư M''gar', 'xa_cu_mgar', N'xã'),
 (24286, 66, N'Xã Ea M''Droh', 'xa_ea_mdroh', N'xã'),
 (24301, 66, N'Xã Cuôr Đăng', 'xa_cuor_dang', N'xã'),
 (24305, 66, N'Phường Buôn Hồ', 'phuong_buon_ho', N'phường'),
 (24310, 66, N'Xã Krông Búk', 'xa_krong_buk', N'xã'),
 (24313, 66, N'Xã Cư Pơng', 'xa_cu_pong', N'xã'),
 (24316, 66, N'Xã Pơng Drang', 'xa_pong_drang', N'xã'),
 (24328, 66, N'Xã Ea Drông', 'xa_ea_drong', N'xã'),
 (24340, 66, N'Phường Cư Bao', 'phuong_cu_bao', N'phường'),
 (24343, 66, N'Xã Krông Năng', 'xa_krong_nang', N'xã'),
 (24346, 66, N'Xã Dliê Ya', 'xa_dlie_ya', N'xã'),
 (24352, 66, N'Xã Tam Giang', 'xa_tam_giang', N'xã'),
 (24364, 66, N'Xã Phú Xuân', 'xa_phu_xuan', N'xã'),
 (24373, 66, N'Xã Ea Kar', 'xa_ea_kar', N'xã'),
 (24376, 66, N'Xã Ea Knốp', 'xa_ea_knop', N'xã'),
 (24400, 66, N'Xã Ea Păl', 'xa_ea_pal', N'xã'),
 (24403, 66, N'Xã Ea Ô', 'xa_ea_o', N'xã'),
 (24406, 66, N'Xã Cư Yang', 'xa_cu_yang', N'xã'),
 (24412, 66, N'Xã M''Drắk', 'xa_mdrak', N'xã'),
 (24415, 66, N'Xã Cư Prao', 'xa_cu_prao', N'xã'),
 (24433, 66, N'Xã Ea Riêng', 'xa_ea_rieng', N'xã'),
 (24436, 66, N'Xã Cư M''ta', 'xa_cu_mta', N'xã'),
 (24444, 66, N'Xã Krông Á', 'xa_krong_a', N'xã'),
 (24445, 66, N'Xã Ea Trang', 'xa_ea_trang', N'xã'),
 (24448, 66, N'Xã Krông Bông', 'xa_krong_bong', N'xã'),
 (24454, 66, N'Xã Dang Kang', 'xa_dang_kang', N'xã'),
 (24472, 66, N'Xã Hòa Sơn', 'xa_hoa_son', N'xã'),
 (24478, 66, N'Xã Cư Pui', 'xa_cu_pui', N'xã'),
 (24484, 66, N'Xã Yang Mao', 'xa_yang_mao', N'xã'),
 (24490, 66, N'Xã Krông Pắc', 'xa_krong_pac', N'xã'),
 (24496, 66, N'Xã Ea Kly', 'xa_ea_kly', N'xã'),
 (24502, 66, N'Xã Ea Phê', 'xa_ea_phe', N'xã'),
 (24505, 66, N'Xã Ea Knuếc', 'xa_ea_knuec', N'xã'),
 (24526, 66, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (24529, 66, N'Xã Vụ Bổn', 'xa_vu_bon', N'xã'),
 (24538, 66, N'Xã Krông Ana', 'xa_krong_ana', N'xã'),
 (24540, 66, N'Xã Ea Ning', 'xa_ea_ning', N'xã'),
 (24544, 66, N'Xã Ea Ktur', 'xa_ea_ktur', N'xã'),
 (24559, 66, N'Xã Ea Na', 'xa_ea_na', N'xã'),
 (24561, 66, N'Xã Dray Bhăng', 'xa_dray_bhang', N'xã'),
 (24568, 66, N'Xã Dur Kmăl', 'xa_dur_kmal', N'xã'),
 (24580, 66, N'Xã Liên Sơn Lắk', 'xa_lien_son_lak', N'xã'),
 (24595, 66, N'Xã Đắk Liêng', 'xa_dak_lieng', N'xã'),
 (24598, 66, N'Xã Đắk Phơi', 'xa_dak_phoi', N'xã'),
 (24604, 66, N'Xã Krông Nô', 'xa_krong_no', N'xã'),
 (24607, 66, N'Xã Nam Ka', 'xa_nam_ka', N'xã'),
 (24611, 68, N'Phường Bắc Gia Nghĩa', 'phuong_bac_gia_nghia', N'phường'),
 (24615, 68, N'Phường Nam Gia Nghĩa', 'phuong_nam_gia_nghia', N'phường'),
 (24616, 68, N'Xã Quảng Sơn', 'xa_quang_son', N'xã'),
 (24617, 68, N'Phường Đông Gia Nghĩa', 'phuong_dong_gia_nghia', N'phường'),
 (24620, 68, N'Xã Quảng Hòa', 'xa_quang_hoa', N'xã'),
 (24631, 68, N'Xã Quảng Khê', 'xa_quang_khe', N'xã'),
 (24637, 68, N'Xã Tà Đùng', 'xa_ta_dung', N'xã'),
 (24640, 68, N'Xã Cư Jút', 'xa_cu_jut', N'xã'),
 (24646, 68, N'Xã Đắk Wil', 'xa_dak_wil', N'xã'),
 (24649, 68, N'Xã Nam Dong', 'xa_nam_dong', N'xã'),
 (24664, 68, N'Xã Đức Lập', 'xa_duc_lap', N'xã'),
 (24670, 68, N'Xã Đắk Mil', 'xa_dak_mil', N'xã'),
 (24678, 68, N'Xã Đắk Sắk', 'xa_dak_sak', N'xã'),
 (24682, 68, N'Xã Thuận An', 'xa_thuan_an', N'xã'),
 (24688, 68, N'Xã Krông Nô', 'xa_krong_no', N'xã'),
 (24697, 68, N'Xã Nam Đà', 'xa_nam_da', N'xã'),
 (24703, 68, N'Xã Nâm Nung', 'xa_nam_nung', N'xã'),
 (24712, 68, N'Xã Quảng Phú', 'xa_quang_phu', N'xã'),
 (24717, 68, N'Xã Đức An', 'xa_duc_an', N'xã'),
 (24718, 68, N'Xã Đắk Song', 'xa_dak_song', N'xã'),
 (24722, 68, N'Xã Thuận Hạnh', 'xa_thuan_hanh', N'xã'),
 (24730, 68, N'Xã Trường Xuân', 'xa_truong_xuan', N'xã'),
 (24733, 68, N'Xã Kiến Đức', 'xa_kien_duc', N'xã'),
 (24736, 68, N'Xã Quảng Trực', 'xa_quang_truc', N'xã'),
 (24739, 68, N'Xã Tuy Đức', 'xa_tuy_duc', N'xã'),
 (24748, 68, N'Xã Quảng Tân', 'xa_quang_tan', N'xã'),
 (24751, 68, N'Xã Nhân Cơ', 'xa_nhan_co', N'xã'),
 (24760, 68, N'Xã Quảng Tín', 'xa_quang_tin', N'xã'),
 (24778, 68, N'Phường Lâm Viên - Đà Lạt', 'phuong_lam_vien_da_lat', N'phường'),
 (24781, 68, N'Phường Xuân Hương - Đà Lạt', 'phuong_xuan_huong_da_lat', N'phường'),
 (24787, 68, N'Phường Cam Ly - Đà Lạt', 'phuong_cam_ly_da_lat', N'phường'),
 (24805, 68, N'Phường Xuân Trường - Đà Lạt', 'phuong_xuan_truong_da_lat', N'phường'),
 (24820, 68, N'Phường 2 Bảo Lộc', 'phuong_2_bao_loc', N'phường'),
 (24823, 68, N'Phường 1 Bảo Lộc', 'phuong_1_bao_loc', N'phường'),
 (24829, 68, N'Phường B''Lao', 'phuong_blao', N'phường'),
 (24841, 68, N'Phường 3 Bảo Lộc', 'phuong_3_bao_loc', N'phường'),
 (24846, 68, N'Phường Lang Biang - Đà Lạt', 'phuong_lang_biang_da_lat', N'phường'),
 (24848, 68, N'Xã Lạc Dương', 'xa_lac_duong', N'xã'),
 (24853, 68, N'Xã Đam Rông 4', 'xa_dam_rong_4', N'xã'),
 (24868, 68, N'Xã Nam Ban Lâm Hà', 'xa_nam_ban_lam_ha', N'xã'),
 (24871, 68, N'Xã Đinh Văn Lâm Hà', 'xa_dinh_van_lam_ha', N'xã'),
 (24875, 68, N'Xã Đam Rông 3', 'xa_dam_rong_3', N'xã'),
 (24877, 68, N'Xã Đam Rông 2', 'xa_dam_rong_2', N'xã'),
 (24883, 68, N'Xã Nam Hà Lâm Hà', 'xa_nam_ha_lam_ha', N'xã'),
 (24886, 68, N'Xã Đam Rông 1', 'xa_dam_rong_1', N'xã'),
 (24895, 68, N'Xã Phú Sơn Lâm Hà', 'xa_phu_son_lam_ha', N'xã'),
 (24907, 68, N'Xã Phúc Thọ Lâm Hà', 'xa_phuc_tho_lam_ha', N'xã'),
 (24916, 68, N'Xã Tân Hà Lâm Hà', 'xa_tan_ha_lam_ha', N'xã'),
 (24931, 68, N'Xã Đơn Dương', 'xa_don_duong', N'xã'),
 (24934, 68, N'Xã D''Ran', 'xa_dran', N'xã'),
 (24943, 68, N'Xã Ka Đô', 'xa_ka_do', N'xã'),
 (24955, 68, N'Xã Quảng Lập', 'xa_quang_lap', N'xã'),
 (24958, 68, N'Xã Đức Trọng', 'xa_duc_trong', N'xã'),
 (24967, 68, N'Xã Hiệp Thạnh', 'xa_hiep_thanh', N'xã'),
 (24976, 68, N'Xã Tân Hội', 'xa_tan_hoi', N'xã'),
 (24985, 68, N'Xã Ninh Gia', 'xa_ninh_gia', N'xã'),
 (24988, 68, N'Xã Tà Năng', 'xa_ta_nang', N'xã'),
 (24991, 68, N'Xã Tà Hine', 'xa_ta_hine', N'xã'),
 (25000, 68, N'Xã Di Linh', 'xa_di_linh', N'xã'),
 (25007, 68, N'Xã Đinh Trang Thượng', 'xa_dinh_trang_thuong', N'xã'),
 (25015, 68, N'Xã Gia Hiệp', 'xa_gia_hiep', N'xã'),
 (25018, 68, N'Xã Bảo Thuận', 'xa_bao_thuan', N'xã'),
 (25036, 68, N'Xã Hòa Ninh', 'xa_hoa_ninh', N'xã'),
 (25042, 68, N'Xã Hòa Bắc', 'xa_hoa_bac', N'xã'),
 (25051, 68, N'Xã Sơn Điền', 'xa_son_dien', N'xã'),
 (25054, 68, N'Xã Bảo Lâm 1', 'xa_bao_lam_1', N'xã'),
 (25057, 68, N'Xã Bảo Lâm 5', 'xa_bao_lam_5', N'xã'),
 (25063, 68, N'Xã Bảo Lâm 4', 'xa_bao_lam_4', N'xã'),
 (25084, 68, N'Xã Bảo Lâm 2', 'xa_bao_lam_2', N'xã'),
 (25093, 68, N'Xã Bảo Lâm 3', 'xa_bao_lam_3', N'xã'),
 (25099, 68, N'Xã Đạ Huoai', 'xa_da_huoai', N'xã'),
 (25105, 68, N'Xã Đạ Huoai 2', 'xa_da_huoai_2', N'xã'),
 (25114, 68, N'Xã Đạ Huoai 3', 'xa_da_huoai_3', N'xã'),
 (25126, 68, N'Xã Đạ Tẻh', 'xa_da_teh', N'xã'),
 (25135, 68, N'Xã Đạ Tẻh 3', 'xa_da_teh_3', N'xã'),
 (25138, 68, N'Xã Đạ Tẻh 2', 'xa_da_teh_2', N'xã'),
 (25159, 68, N'Xã Cát Tiên', 'xa_cat_tien', N'xã'),
 (25162, 68, N'Xã Cát Tiên 3', 'xa_cat_tien_3', N'xã'),
 (25180, 68, N'Xã Cát Tiên 2', 'xa_cat_tien_2', N'xã'),
 (25195, 75, N'Phường Bình Phước', 'phuong_binh_phuoc', N'phường'),
 (25210, 75, N'Phường Đồng Xoài', 'phuong_dong_xoai', N'phường'),
 (25217, 75, N'Phường Phước Long', 'phuong_phuoc_long', N'phường'),
 (25220, 75, N'Phường Phước Bình', 'phuong_phuoc_binh', N'phường'),
 (25222, 75, N'Xã Bù Gia Mập', 'xa_bu_gia_map', N'xã'),
 (25225, 75, N'Xã Đăk Ơ', 'xa_dak_o', N'xã'),
 (25231, 75, N'Xã Đa Kia', 'xa_da_kia', N'xã'),
 (25246, 75, N'Xã Bình Tân', 'xa_binh_tan', N'xã'),
 (25252, 75, N'Xã Phú Riềng', 'xa_phu_rieng', N'xã'),
 (25255, 75, N'Xã Long Hà', 'xa_long_ha', N'xã'),
 (25261, 75, N'Xã Phú Trung', 'xa_phu_trung', N'xã'),
 (25267, 75, N'Xã Phú Nghĩa', 'xa_phu_nghia', N'xã'),
 (25270, 75, N'Xã Lộc Ninh', 'xa_loc_ninh', N'xã'),
 (25279, 75, N'Xã Lộc Tấn', 'xa_loc_tan', N'xã'),
 (25280, 75, N'Xã Lộc Thạnh', 'xa_loc_thanh', N'xã'),
 (25292, 75, N'Xã Lộc Quang', 'xa_loc_quang', N'xã'),
 (25294, 75, N'Xã Lộc Thành', 'xa_loc_thanh', N'xã'),
 (25303, 75, N'Xã Lộc Hưng', 'xa_loc_hung', N'xã'),
 (25308, 75, N'Xã Thiện Hưng', 'xa_thien_hung', N'xã'),
 (25309, 75, N'Xã Hưng Phước', 'xa_hung_phuoc', N'xã'),
 (25318, 75, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (25326, 75, N'Phường Bình Long', 'phuong_binh_long', N'phường'),
 (25333, 75, N'Phường An Lộc', 'phuong_an_loc', N'phường'),
 (25345, 75, N'Xã Tân Hưng', 'xa_tan_hung', N'xã'),
 (25349, 75, N'Xã Minh Đức', 'xa_minh_duc', N'xã'),
 (25351, 75, N'Xã Tân Quan', 'xa_tan_quan', N'xã'),
 (25357, 75, N'Xã Tân Khai', 'xa_tan_khai', N'xã'),
 (25363, 75, N'Xã Đồng Phú', 'xa_dong_phu', N'xã'),
 (25378, 75, N'Xã Tân Lợi', 'xa_tan_loi', N'xã'),
 (25387, 75, N'Xã Thuận Lợi', 'xa_thuan_loi', N'xã'),
 (25390, 75, N'Xã Đồng Tâm', 'xa_dong_tam', N'xã'),
 (25396, 75, N'Xã Bù Đăng', 'xa_bu_dang', N'xã'),
 (25399, 75, N'Xã Đak Nhau', 'xa_dak_nhau', N'xã'),
 (25402, 75, N'Xã Thọ Sơn', 'xa_tho_son', N'xã'),
 (25405, 75, N'Xã Bom Bo', 'xa_bom_bo', N'xã'),
 (25417, 75, N'Xã Nghĩa Trung', 'xa_nghia_trung', N'xã'),
 (25420, 75, N'Xã Phước Sơn', 'xa_phuoc_son', N'xã'),
 (25432, 75, N'Phường Chơn Thành', 'phuong_chon_thanh', N'phường'),
 (25441, 75, N'Phường Minh Hưng', 'phuong_minh_hung', N'phường'),
 (25450, 75, N'Xã Nha Bích', 'xa_nha_bich', N'xã'),
 (25459, 80, N'Phường Tân Ninh', 'phuong_tan_ninh', N'phường'),
 (25480, 80, N'Phường Bình Minh', 'phuong_binh_minh', N'phường'),
 (25486, 80, N'Xã Tân Biên', 'xa_tan_bien', N'xã'),
 (25489, 80, N'Xã Tân Lập', 'xa_tan_lap', N'xã'),
 (25498, 80, N'Xã Thạnh Bình', 'xa_thanh_binh', N'xã'),
 (25510, 80, N'Xã Trà Vong', 'xa_tra_vong', N'xã'),
 (25516, 80, N'Xã Tân Châu', 'xa_tan_chau', N'xã'),
 (25522, 80, N'Xã Tân Đông', 'xa_tan_dong', N'xã'),
 (25525, 80, N'Xã Tân Hội', 'xa_tan_hoi', N'xã'),
 (25531, 80, N'Xã Tân Hòa', 'xa_tan_hoa', N'xã'),
 (25534, 80, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (25549, 80, N'Xã Tân Phú', 'xa_tan_phu', N'xã'),
 (25552, 80, N'Xã Dương Minh Châu', 'xa_duong_minh_chau', N'xã'),
 (25567, 80, N'Phường Ninh Thạnh', 'phuong_ninh_thanh', N'phường'),
 (25573, 80, N'Xã Cầu Khởi', 'xa_cau_khoi', N'xã'),
 (25579, 80, N'Xã Lộc Ninh', 'xa_loc_ninh', N'xã'),
 (25585, 80, N'Xã Châu Thành', 'xa_chau_thanh', N'xã'),
 (25588, 80, N'Xã Hảo Đước', 'xa_hao_duoc', N'xã'),
 (25591, 80, N'Xã Phước Vinh', 'xa_phuoc_vinh', N'xã'),
 (25606, 80, N'Xã Hòa Hội', 'xa_hoa_hoi', N'xã'),
 (25621, 80, N'Xã Ninh Điền', 'xa_ninh_dien', N'xã'),
 (25630, 80, N'Phường Long Hoa', 'phuong_long_hoa', N'phường'),
 (25633, 80, N'Phường Thanh Điền', 'phuong_thanh_dien', N'phường'),
 (25645, 80, N'Phường Hòa Thành', 'phuong_hoa_thanh', N'phường'),
 (25654, 80, N'Phường Gò Dầu', 'phuong_go_dau', N'phường'),
 (25657, 80, N'Xã Thạnh Đức', 'xa_thanh_duc', N'xã'),
 (25663, 80, N'Xã Phước Thạnh', 'xa_phuoc_thanh', N'xã'),
 (25666, 80, N'Xã Truông Mít', 'xa_truong_mit', N'xã'),
 (25672, 80, N'Phường Gia Lộc', 'phuong_gia_loc', N'phường'),
 (25681, 80, N'Xã Bến Cầu', 'xa_ben_cau', N'xã'),
 (25684, 80, N'Xã Long Chữ', 'xa_long_chu', N'xã'),
 (25702, 80, N'Xã Long Thuận', 'xa_long_thuan', N'xã'),
 (25708, 80, N'Phường Trảng Bàng', 'phuong_trang_bang', N'phường'),
 (25711, 80, N'Xã Hưng Thuận', 'xa_hung_thuan', N'xã'),
 (25729, 80, N'Xã Phước Chỉ', 'xa_phuoc_chi', N'xã'),
 (25732, 80, N'Phường An Tịnh', 'phuong_an_tinh', N'phường'),
 (25747, 79, N'Phường Thủ Dầu Một', 'phuong_thu_dau_mot', N'phường'),
 (25750, 79, N'Phường Phú Lợi', 'phuong_phu_loi', N'phường'),
 (25760, 79, N'Phường Bình Dương', 'phuong_binh_duong', N'phường'),
 (25768, 79, N'Phường Phú An', 'phuong_phu_an', N'phường'),
 (25771, 79, N'Phường Chánh Hiệp', 'phuong_chanh_hiep', N'phường'),
 (25777, 79, N'Xã Dầu Tiếng', 'xa_dau_tieng', N'xã'),
 (25780, 79, N'Xã Minh Thạnh', 'xa_minh_thanh', N'xã'),
 (25792, 79, N'Xã Long Hòa', 'xa_long_hoa', N'xã'),
 (25807, 79, N'Xã Thanh An', 'xa_thanh_an', N'xã'),
 (25813, 79, N'Phường Bến Cát', 'phuong_ben_cat', N'phường'),
 (25819, 79, N'Xã Trừ Văn Thố', 'xa_tru_van_tho', N'xã'),
 (25822, 79, N'Xã Bàu Bàng', 'xa_bau_bang', N'xã'),
 (25837, 79, N'Phường Chánh Phú Hòa', 'phuong_chanh_phu_hoa', N'phường'),
 (25840, 79, N'Phường Long Nguyên', 'phuong_long_nguyen', N'phường'),
 (25843, 79, N'Phường Tây Nam', 'phuong_tay_nam', N'phường'),
 (25846, 79, N'Phường Thới Hòa', 'phuong_thoi_hoa', N'phường'),
 (25849, 79, N'Phường Hòa Lợi', 'phuong_hoa_loi', N'phường'),
 (25858, 79, N'Xã Phú Giáo', 'xa_phu_giao', N'xã'),
 (25864, 79, N'Xã Phước Thành', 'xa_phuoc_thanh', N'xã'),
 (25867, 79, N'Xã An Long', 'xa_an_long', N'xã'),
 (25882, 79, N'Xã Phước Hòa', 'xa_phuoc_hoa', N'xã'),
 (25888, 79, N'Phường Tân Uyên', 'phuong_tan_uyen', N'phường'),
 (25891, 79, N'Phường Tân Khánh', 'phuong_tan_khanh', N'phường'),
 (25906, 79, N'Xã Bắc Tân Uyên', 'xa_bac_tan_uyen', N'xã'),
 (25909, 79, N'Xã Thường Tân', 'xa_thuong_tan', N'xã'),
 (25912, 79, N'Phường Vĩnh Tân', 'phuong_vinh_tan', N'phường'),
 (25915, 79, N'Phường Bình Cơ', 'phuong_binh_co', N'phường'),
 (25920, 79, N'Phường Tân Hiệp', 'phuong_tan_hiep', N'phường'),
 (25942, 79, N'Phường Dĩ An', 'phuong_di_an', N'phường'),
 (25945, 79, N'Phường Tân Đông Hiệp', 'phuong_tan_dong_hiep', N'phường'),
 (25951, 79, N'Phường Đông Hòa', 'phuong_dong_hoa', N'phường'),
 (25966, 79, N'Phường Lái Thiêu', 'phuong_lai_thieu', N'phường'),
 (25969, 79, N'Phường Thuận Giao', 'phuong_thuan_giao', N'phường'),
 (25975, 79, N'Phường An Phú', 'phuong_an_phu', N'phường'),
 (25978, 79, N'Phường Thuận An', 'phuong_thuan_an', N'phường'),
 (25987, 79, N'Phường Bình Hòa', 'phuong_binh_hoa', N'phường'),
 (25993, 75, N'Phường Trảng Dài', 'phuong_trang_dai', N'phường'),
 (26005, 75, N'Phường Hố Nai', 'phuong_ho_nai', N'phường'),
 (26017, 75, N'Phường Tam Hiệp', 'phuong_tam_hiep', N'phường'),
 (26020, 75, N'Phường Long Bình', 'phuong_long_binh', N'phường'),
 (26041, 75, N'Phường Trấn Biên', 'phuong_tran_bien', N'phường'),
 (26068, 75, N'Phường Biên Hòa', 'phuong_bien_hoa', N'phường'),
 (26080, 75, N'Phường Long Khánh', 'phuong_long_khanh', N'phường'),
 (26089, 75, N'Phường Bình Lộc', 'phuong_binh_loc', N'phường'),
 (26098, 75, N'Phường Bảo Vinh', 'phuong_bao_vinh', N'phường'),
 (26104, 75, N'Phường Xuân Lập', 'phuong_xuan_lap', N'phường'),
 (26113, 75, N'Phường Hàng Gòn', 'phuong_hang_gon', N'phường'),
 (26116, 75, N'Xã Tân Phú', 'xa_tan_phu', N'xã'),
 (26119, 75, N'Xã Đak Lua', 'xa_dak_lua', N'xã'),
 (26122, 75, N'Xã Nam Cát Tiên', 'xa_nam_cat_tien', N'xã'),
 (26134, 75, N'Xã Tà Lài', 'xa_ta_lai', N'xã'),
 (26158, 75, N'Xã Phú Lâm', 'xa_phu_lam', N'xã'),
 (26170, 75, N'Xã Trị An', 'xa_tri_an', N'xã'),
 (26173, 75, N'Xã Phú Lý', 'xa_phu_ly', N'xã'),
 (26179, 75, N'Xã Tân An', 'xa_tan_an', N'xã'),
 (26188, 75, N'Phường Tân Triều', 'phuong_tan_trieu', N'phường'),
 (26206, 75, N'Xã Định Quán', 'xa_dinh_quan', N'xã'),
 (26209, 75, N'Xã Thanh Sơn', 'xa_thanh_son', N'xã'),
 (26215, 75, N'Xã Phú Vinh', 'xa_phu_vinh', N'xã'),
 (26221, 75, N'Xã Phú Hòa', 'xa_phu_hoa', N'xã'),
 (26227, 75, N'Xã La Ngà', 'xa_la_nga', N'xã'),
 (26248, 75, N'Xã Trảng Bom', 'xa_trang_bom', N'xã'),
 (26254, 75, N'Xã Bàu Hàm', 'xa_bau_ham', N'xã'),
 (26278, 75, N'Xã Bình Minh', 'xa_binh_minh', N'xã'),
 (26281, 75, N'Xã Hưng Thịnh', 'xa_hung_thinh', N'xã'),
 (26296, 75, N'Xã An Viễn', 'xa_an_vien', N'xã'),
 (26299, 75, N'Xã Thống Nhất', 'xa_thong_nhat', N'xã'),
 (26311, 75, N'Xã Gia Kiệm', 'xa_gia_kiem', N'xã'),
 (26326, 75, N'Xã Dầu Giây', 'xa_dau_giay', N'xã'),
 (26332, 75, N'Xã Xuân Quế', 'xa_xuan_que', N'xã'),
 (26341, 75, N'Xã Cẩm Mỹ', 'xa_cam_my', N'xã'),
 (26347, 75, N'Xã Xuân Đường', 'xa_xuan_duong', N'xã'),
 (26359, 75, N'Xã Xuân Đông', 'xa_xuan_dong', N'xã'),
 (26362, 75, N'Xã Sông Ray', 'xa_song_ray', N'xã'),
 (26368, 75, N'Xã Long Thành', 'xa_long_thanh', N'xã'),
 (26374, 75, N'Phường Tam Phước', 'phuong_tam_phuoc', N'phường'),
 (26377, 75, N'Phường Phước Tân', 'phuong_phuoc_tan', N'phường'),
 (26380, 75, N'Phường Long Hưng', 'phuong_long_hung', N'phường'),
 (26383, 75, N'Xã An Phước', 'xa_an_phuoc', N'xã'),
 (26389, 75, N'Xã Bình An', 'xa_binh_an', N'xã'),
 (26413, 75, N'Xã Long Phước', 'xa_long_phuoc', N'xã'),
 (26422, 75, N'Xã Phước Thái', 'xa_phuoc_thai', N'xã'),
 (26425, 75, N'Xã Xuân Lộc', 'xa_xuan_loc', N'xã'),
 (26428, 75, N'Xã Xuân Bắc', 'xa_xuan_bac', N'xã'),
 (26434, 75, N'Xã Xuân Thành', 'xa_xuan_thanh', N'xã'),
 (26446, 75, N'Xã Xuân Hòa', 'xa_xuan_hoa', N'xã'),
 (26458, 75, N'Xã Xuân Phú', 'xa_xuan_phu', N'xã'),
 (26461, 75, N'Xã Xuân Định', 'xa_xuan_dinh', N'xã'),
 (26485, 75, N'Xã Nhơn Trạch', 'xa_nhon_trach', N'xã'),
 (26491, 75, N'Xã Đại Phước', 'xa_dai_phuoc', N'xã'),
 (26503, 75, N'Xã Phước An', 'xa_phuoc_an', N'xã'),
 (26506, 79, N'Phường Vũng Tàu', 'phuong_vung_tau', N'phường'),
 (26526, 79, N'Phường Tam Thắng', 'phuong_tam_thang', N'phường'),
 (26536, 79, N'Phường Rạch Dừa', 'phuong_rach_dua', N'phường'),
 (26542, 79, N'Phường Phước Thắng', 'phuong_phuoc_thang', N'phường'),
 (26545, 79, N'Xã Long Sơn', 'xa_long_son', N'xã'),
 (26560, 79, N'Phường Bà Rịa', 'phuong_ba_ria', N'phường'),
 (26566, 79, N'Phường Long Hương', 'phuong_long_huong', N'phường'),
 (26572, 79, N'Phường Tam Long', 'phuong_tam_long', N'phường'),
 (26575, 79, N'Xã Ngãi Giao', 'xa_ngai_giao', N'xã'),
 (26584, 79, N'Xã Xuân Sơn', 'xa_xuan_son', N'xã'),
 (26590, 79, N'Xã Bình Giã', 'xa_binh_gia', N'xã'),
 (26596, 79, N'Xã Châu Đức', 'xa_chau_duc', N'xã'),
 (26608, 79, N'Xã Kim Long', 'xa_kim_long', N'xã'),
 (26617, 79, N'Xã Nghĩa Thành', 'xa_nghia_thanh', N'xã'),
 (26620, 79, N'Xã Hồ Tràm', 'xa_ho_tram', N'xã'),
 (26632, 79, N'Xã Xuyên Mộc', 'xa_xuyen_moc', N'xã'),
 (26638, 79, N'Xã Bàu Lâm', 'xa_bau_lam', N'xã'),
 (26641, 79, N'Xã Hòa Hội', 'xa_hoa_hoi', N'xã'),
 (26647, 79, N'Xã Hòa Hiệp', 'xa_hoa_hiep', N'xã'),
 (26656, 79, N'Xã Bình Châu', 'xa_binh_chau', N'xã'),
 (26659, 79, N'Xã Long Điền', 'xa_long_dien', N'xã'),
 (26662, 79, N'Xã Long Hải', 'xa_long_hai', N'xã'),
 (26680, 79, N'Xã Đất Đỏ', 'xa_dat_do', N'xã'),
 (26686, 79, N'Xã Phước Hải', 'xa_phuoc_hai', N'xã'),
 (26704, 79, N'Phường Phú Mỹ', 'phuong_phu_my', N'phường'),
 (26710, 79, N'Phường Tân Hải', 'phuong_tan_hai', N'phường'),
 (26713, 79, N'Phường Tân Phước', 'phuong_tan_phuoc', N'phường'),
 (26725, 79, N'Phường Tân Thành', 'phuong_tan_thanh', N'phường'),
 (26728, 79, N'Xã Châu Pha', 'xa_chau_pha', N'xã'),
 (26732, 79, N'Đặc khu Côn Đảo', 'dac_khu_con_dao', N'đặc khu'),
 (26737, 79, N'Phường Tân Định', 'phuong_tan_dinh', N'phường'),
 (26740, 79, N'Phường Sài Gòn', 'phuong_sai_gon', N'phường'),
 (26743, 79, N'Phường Bến Thành', 'phuong_ben_thanh', N'phường'),
 (26758, 79, N'Phường Cầu Ông Lãnh', 'phuong_cau_ong_lanh', N'phường'),
 (26767, 79, N'Phường An Phú Đông', 'phuong_an_phu_dong', N'phường'),
 (26773, 79, N'Phường Thới An', 'phuong_thoi_an', N'phường'),
 (26782, 79, N'Phường Tân Thới Hiệp', 'phuong_tan_thoi_hiep', N'phường'),
 (26785, 79, N'Phường Trung Mỹ Tây', 'phuong_trung_my_tay', N'phường'),
 (26791, 79, N'Phường Đông Hưng Thuận', 'phuong_dong_hung_thuan', N'phường'),
 (26800, 79, N'Phường Linh Xuân', 'phuong_linh_xuan', N'phường'),
 (26803, 79, N'Phường Tam Bình', 'phuong_tam_binh', N'phường'),
 (26809, 79, N'Phường Hiệp Bình', 'phuong_hiep_binh', N'phường'),
 (26824, 79, N'Phường Thủ Đức', 'phuong_thu_duc', N'phường'),
 (26833, 79, N'Phường Long Bình', 'phuong_long_binh', N'phường'),
 (26842, 79, N'Phường Tăng Nhơn Phú', 'phuong_tang_nhon_phu', N'phường'),
 (26848, 79, N'Phường Phước Long', 'phuong_phuoc_long', N'phường'),
 (26857, 79, N'Phường Long Phước', 'phuong_long_phuoc', N'phường'),
 (26860, 79, N'Phường Long Trường', 'phuong_long_truong', N'phường'),
 (26876, 79, N'Phường An Nhơn', 'phuong_an_nhon', N'phường'),
 (26878, 79, N'Phường An Hội Đông', 'phuong_an_hoi_dong', N'phường'),
 (26882, 79, N'Phường An Hội Tây', 'phuong_an_hoi_tay', N'phường'),
 (26884, 79, N'Phường Gò Vấp', 'phuong_go_vap', N'phường'),
 (26890, 79, N'Phường Hạnh Thông', 'phuong_hanh_thong', N'phường'),
 (26898, 79, N'Phường Thông Tây Hội', 'phuong_thong_tay_hoi', N'phường'),
 (26905, 79, N'Phường Bình Lợi Trung', 'phuong_binh_loi_trung', N'phường'),
 (26911, 79, N'Phường Bình Quới', 'phuong_binh_quoi', N'phường'),
 (26929, 79, N'Phường Bình Thạnh', 'phuong_binh_thanh', N'phường'),
 (26944, 79, N'Phường Gia Định', 'phuong_gia_dinh', N'phường'),
 (26956, 79, N'Phường Thạnh Mỹ Tây', 'phuong_thanh_my_tay', N'phường'),
 (26968, 79, N'Phường Tân Sơn Nhất', 'phuong_tan_son_nhat', N'phường'),
 (26977, 79, N'Phường Tân Sơn Hòa', 'phuong_tan_son_hoa', N'phường'),
 (26983, 79, N'Phường Bảy Hiền', 'phuong_bay_hien', N'phường'),
 (26995, 79, N'Phường Tân Hòa', 'phuong_tan_hoa', N'phường'),
 (27004, 79, N'Phường Tân Bình', 'phuong_tan_binh', N'phường'),
 (27007, 79, N'Phường Tân Sơn', 'phuong_tan_son', N'phường'),
 (27013, 79, N'Phường Tây Thạnh', 'phuong_tay_thanh', N'phường');

INSERT INTO #Wards (Code, ProvinceCode, Name, Codename, DivisionType) VALUES
 (27019, 79, N'Phường Tân Sơn Nhì', 'phuong_tan_son_nhi', N'phường'),
 (27022, 79, N'Phường Phú Thọ Hòa', 'phuong_phu_tho_hoa', N'phường'),
 (27028, 79, N'Phường Phú Thạnh', 'phuong_phu_thanh', N'phường'),
 (27031, 79, N'Phường Tân Phú', 'phuong_tan_phu', N'phường'),
 (27043, 79, N'Phường Đức Nhuận', 'phuong_duc_nhuan', N'phường'),
 (27058, 79, N'Phường Cầu Kiệu', 'phuong_cau_kieu', N'phường'),
 (27073, 79, N'Phường Phú Nhuận', 'phuong_phu_nhuan', N'phường'),
 (27094, 79, N'Phường An Khánh', 'phuong_an_khanh', N'phường'),
 (27097, 79, N'Phường Bình Trưng', 'phuong_binh_trung', N'phường'),
 (27112, 79, N'Phường Cát Lái', 'phuong_cat_lai', N'phường'),
 (27139, 79, N'Phường Xuân Hòa', 'phuong_xuan_hoa', N'phường'),
 (27142, 79, N'Phường Nhiêu Lộc', 'phuong_nhieu_loc', N'phường'),
 (27154, 79, N'Phường Bàn Cờ', 'phuong_ban_co', N'phường'),
 (27163, 79, N'Phường Hòa Hưng', 'phuong_hoa_hung', N'phường'),
 (27169, 79, N'Phường Diên Hồng', 'phuong_dien_hong', N'phường'),
 (27190, 79, N'Phường Vườn Lài', 'phuong_vuon_lai', N'phường'),
 (27211, 79, N'Phường Hòa Bình', 'phuong_hoa_binh', N'phường'),
 (27226, 79, N'Phường Phú Thọ', 'phuong_phu_tho', N'phường'),
 (27232, 79, N'Phường Bình Thới', 'phuong_binh_thoi', N'phường'),
 (27238, 79, N'Phường Minh Phụng', 'phuong_minh_phung', N'phường'),
 (27259, 79, N'Phường Xóm Chiếu', 'phuong_xom_chieu', N'phường'),
 (27265, 79, N'Phường Khánh Hội', 'phuong_khanh_hoi', N'phường'),
 (27286, 79, N'Phường Vĩnh Hội', 'phuong_vinh_hoi', N'phường'),
 (27301, 79, N'Phường Chợ Quán', 'phuong_cho_quan', N'phường'),
 (27316, 79, N'Phường An Đông', 'phuong_an_dong', N'phường'),
 (27343, 79, N'Phường Chợ Lớn', 'phuong_cho_lon', N'phường'),
 (27349, 79, N'Phường Phú Lâm', 'phuong_phu_lam', N'phường'),
 (27364, 79, N'Phường Bình Phú', 'phuong_binh_phu', N'phường'),
 (27367, 79, N'Phường Bình Tây', 'phuong_binh_tay', N'phường'),
 (27373, 79, N'Phường Bình Tiên', 'phuong_binh_tien', N'phường'),
 (27418, 79, N'Phường Chánh Hưng', 'phuong_chanh_hung', N'phường'),
 (27424, 79, N'Phường Bình Đông', 'phuong_binh_dong', N'phường'),
 (27427, 79, N'Phường Phú Định', 'phuong_phu_dinh', N'phường'),
 (27439, 79, N'Phường Bình Hưng Hòa', 'phuong_binh_hung_hoa', N'phường'),
 (27442, 79, N'Phường Bình Tân', 'phuong_binh_tan', N'phường'),
 (27448, 79, N'Phường Bình Trị Đông', 'phuong_binh_tri_dong', N'phường'),
 (27457, 79, N'Phường Tân Tạo', 'phuong_tan_tao', N'phường'),
 (27460, 79, N'Phường An Lạc', 'phuong_an_lac', N'phường'),
 (27475, 79, N'Phường Tân Hưng', 'phuong_tan_hung', N'phường'),
 (27478, 79, N'Phường Tân Thuận', 'phuong_tan_thuan', N'phường'),
 (27484, 79, N'Phường Phú Thuận', 'phuong_phu_thuan', N'phường'),
 (27487, 79, N'Phường Tân Mỹ', 'phuong_tan_my', N'phường'),
 (27496, 79, N'Xã Tân An Hội', 'xa_tan_an_hoi', N'xã'),
 (27508, 79, N'Xã An Nhơn Tây', 'xa_an_nhon_tay', N'xã'),
 (27511, 79, N'Xã Nhuận Đức', 'xa_nhuan_duc', N'xã'),
 (27526, 79, N'Xã Thái Mỹ', 'xa_thai_my', N'xã'),
 (27541, 79, N'Xã Phú Hòa Đông', 'xa_phu_hoa_dong', N'xã'),
 (27544, 79, N'Xã Bình Mỹ', 'xa_binh_my', N'xã'),
 (27553, 79, N'Xã Củ Chi', 'xa_cu_chi', N'xã'),
 (27559, 79, N'Xã Hóc Môn', 'xa_hoc_mon', N'xã'),
 (27568, 79, N'Xã Đông Thạnh', 'xa_dong_thanh', N'xã'),
 (27577, 79, N'Xã Xuân Thới Sơn', 'xa_xuan_thoi_son', N'xã'),
 (27592, 79, N'Xã Bà Điểm', 'xa_ba_diem', N'xã'),
 (27595, 79, N'Xã Tân Nhựt', 'xa_tan_nhut', N'xã'),
 (27601, 79, N'Xã Vĩnh Lộc', 'xa_vinh_loc', N'xã'),
 (27604, 79, N'Xã Tân Vĩnh Lộc', 'xa_tan_vinh_loc', N'xã'),
 (27610, 79, N'Xã Bình Lợi', 'xa_binh_loi', N'xã'),
 (27619, 79, N'Xã Bình Hưng', 'xa_binh_hung', N'xã'),
 (27628, 79, N'Xã Hưng Long', 'xa_hung_long', N'xã'),
 (27637, 79, N'Xã Bình Chánh', 'xa_binh_chanh', N'xã'),
 (27655, 79, N'Xã Nhà Bè', 'xa_nha_be', N'xã'),
 (27658, 79, N'Xã Hiệp Phước', 'xa_hiep_phuoc', N'xã'),
 (27664, 79, N'Xã Cần Giờ', 'xa_can_gio', N'xã'),
 (27667, 79, N'Xã Bình Khánh', 'xa_binh_khanh', N'xã'),
 (27673, 79, N'Xã An Thới Đông', 'xa_an_thoi_dong', N'xã'),
 (27676, 79, N'Xã Thạnh An', 'xa_thanh_an', N'xã'),
 (27694, 80, N'Phường Long An', 'phuong_long_an', N'phường'),
 (27712, 80, N'Phường Tân An', 'phuong_tan_an', N'phường'),
 (27715, 80, N'Phường Khánh Hậu', 'phuong_khanh_hau', N'phường'),
 (27721, 80, N'Xã Tân Hưng', 'xa_tan_hung', N'xã'),
 (27727, 80, N'Xã Hưng Điền', 'xa_hung_dien', N'xã'),
 (27736, 80, N'Xã Vĩnh Thạnh', 'xa_vinh_thanh', N'xã'),
 (27748, 80, N'Xã Vĩnh Châu', 'xa_vinh_chau', N'xã'),
 (27757, 80, N'Xã Vĩnh Hưng', 'xa_vinh_hung', N'xã'),
 (27763, 80, N'Xã Khánh Hưng', 'xa_khanh_hung', N'xã'),
 (27775, 80, N'Xã Tuyên Bình', 'xa_tuyen_binh', N'xã'),
 (27787, 80, N'Phường Kiến Tường', 'phuong_kien_tuong', N'phường'),
 (27793, 80, N'Xã Bình Hiệp', 'xa_binh_hiep', N'xã'),
 (27811, 80, N'Xã Bình Hòa', 'xa_binh_hoa', N'xã'),
 (27817, 80, N'Xã Tuyên Thạnh', 'xa_tuyen_thanh', N'xã'),
 (27823, 80, N'Xã Mộc Hóa', 'xa_moc_hoa', N'xã'),
 (27826, 80, N'Xã Tân Thạnh', 'xa_tan_thanh', N'xã'),
 (27838, 80, N'Xã Nhơn Hòa Lập', 'xa_nhon_hoa_lap', N'xã'),
 (27841, 80, N'Xã Hậu Thạnh', 'xa_hau_thanh', N'xã'),
 (27856, 80, N'Xã Nhơn Ninh', 'xa_nhon_ninh', N'xã'),
 (27865, 80, N'Xã Thạnh Hóa', 'xa_thanh_hoa', N'xã'),
 (27868, 80, N'Xã Bình Thành', 'xa_binh_thanh', N'xã'),
 (27877, 80, N'Xã Thạnh Phước', 'xa_thanh_phuoc', N'xã'),
 (27889, 80, N'Xã Tân Tây', 'xa_tan_tay', N'xã'),
 (27898, 80, N'Xã Đông Thành', 'xa_dong_thanh', N'xã'),
 (27907, 80, N'Xã Mỹ Quý', 'xa_my_quy', N'xã'),
 (27925, 80, N'Xã Đức Huệ', 'xa_duc_hue', N'xã'),
 (27931, 80, N'Xã Hậu Nghĩa', 'xa_hau_nghia', N'xã'),
 (27937, 80, N'Xã Đức Hòa', 'xa_duc_hoa', N'xã'),
 (27943, 80, N'Xã An Ninh', 'xa_an_ninh', N'xã'),
 (27952, 80, N'Xã Hiệp Hòa', 'xa_hiep_hoa', N'xã'),
 (27964, 80, N'Xã Đức Lập', 'xa_duc_lap', N'xã'),
 (27976, 80, N'Xã Mỹ Hạnh', 'xa_my_hanh', N'xã'),
 (27979, 80, N'Xã Hòa Khánh', 'xa_hoa_khanh', N'xã'),
 (27991, 80, N'Xã Bến Lức', 'xa_ben_luc', N'xã'),
 (27994, 80, N'Xã Thạnh Lợi', 'xa_thanh_loi', N'xã'),
 (28003, 80, N'Xã Lương Hòa', 'xa_luong_hoa', N'xã'),
 (28015, 80, N'Xã Bình Đức', 'xa_binh_duc', N'xã'),
 (28018, 80, N'Xã Mỹ Yên', 'xa_my_yen', N'xã'),
 (28036, 80, N'Xã Thủ Thừa', 'xa_thu_thua', N'xã'),
 (28051, 80, N'Xã Mỹ Thạnh', 'xa_my_thanh', N'xã'),
 (28066, 80, N'Xã Mỹ An', 'xa_my_an', N'xã'),
 (28072, 80, N'Xã Tân Long', 'xa_tan_long', N'xã'),
 (28075, 80, N'Xã Tân Trụ', 'xa_tan_tru', N'xã'),
 (28087, 80, N'Xã Nhựt Tảo', 'xa_nhut_tao', N'xã'),
 (28093, 80, N'Xã Vàm Cỏ', 'xa_vam_co', N'xã'),
 (28108, 80, N'Xã Cần Đước', 'xa_can_duoc', N'xã'),
 (28114, 80, N'Xã Rạch Kiến', 'xa_rach_kien', N'xã'),
 (28126, 80, N'Xã Long Cang', 'xa_long_cang', N'xã'),
 (28132, 80, N'Xã Mỹ Lệ', 'xa_my_le', N'xã'),
 (28138, 80, N'Xã Tân Lân', 'xa_tan_lan', N'xã'),
 (28144, 80, N'Xã Long Hựu', 'xa_long_huu', N'xã'),
 (28159, 80, N'Xã Cần Giuộc', 'xa_can_giuoc', N'xã'),
 (28165, 80, N'Xã Phước Lý', 'xa_phuoc_ly', N'xã'),
 (28177, 80, N'Xã Mỹ Lộc', 'xa_my_loc', N'xã'),
 (28201, 80, N'Xã Phước Vĩnh Tây', 'xa_phuoc_vinh_tay', N'xã'),
 (28207, 80, N'Xã Tân Tập', 'xa_tan_tap', N'xã'),
 (28210, 80, N'Xã Tầm Vu', 'xa_tam_vu', N'xã'),
 (28222, 80, N'Xã Vĩnh Công', 'xa_vinh_cong', N'xã'),
 (28225, 80, N'Xã Thuận Mỹ', 'xa_thuan_my', N'xã'),
 (28243, 80, N'Xã An Lục Long', 'xa_an_luc_long', N'xã'),
 (28249, 82, N'Phường Đạo Thạnh', 'phuong_dao_thanh', N'phường'),
 (28261, 82, N'Phường Mỹ Tho', 'phuong_my_tho', N'phường'),
 (28270, 82, N'Phường Thới Sơn', 'phuong_thoi_son', N'phường'),
 (28273, 82, N'Phường Mỹ Phong', 'phuong_my_phong', N'phường'),
 (28285, 82, N'Phường Trung An', 'phuong_trung_an', N'phường'),
 (28297, 82, N'Phường Long Thuận', 'phuong_long_thuan', N'phường'),
 (28306, 82, N'Phường Gò Công', 'phuong_go_cong', N'phường'),
 (28315, 82, N'Phường Bình Xuân', 'phuong_binh_xuan', N'phường'),
 (28321, 82, N'Xã Tân Phước 1', 'xa_tan_phuoc_1', N'xã'),
 (28327, 82, N'Xã Tân Phước 2', 'xa_tan_phuoc_2', N'xã'),
 (28336, 82, N'Xã Hưng Thạnh', 'xa_hung_thanh', N'xã'),
 (28345, 82, N'Xã Tân Phước 3', 'xa_tan_phuoc_3', N'xã'),
 (28360, 82, N'Xã Cái Bè', 'xa_cai_be', N'xã'),
 (28366, 82, N'Xã Hậu Mỹ', 'xa_hau_my', N'xã'),
 (28378, 82, N'Xã Mỹ Thiện', 'xa_my_thien', N'xã'),
 (28393, 82, N'Xã Hội Cư', 'xa_hoi_cu', N'xã'),
 (28405, 82, N'Xã Mỹ Đức Tây', 'xa_my_duc_tay', N'xã'),
 (28414, 82, N'Xã Mỹ Lợi', 'xa_my_loi', N'xã'),
 (28426, 82, N'Xã Thanh Hưng', 'xa_thanh_hung', N'xã'),
 (28429, 82, N'Xã An Hữu', 'xa_an_huu', N'xã'),
 (28435, 82, N'Phường Mỹ Phước Tây', 'phuong_my_phuoc_tay', N'phường'),
 (28436, 82, N'Phường Thanh Hòa', 'phuong_thanh_hoa', N'phường'),
 (28439, 82, N'Phường Cai Lậy', 'phuong_cai_lay', N'phường'),
 (28444, 82, N'Xã Thạnh Phú', 'xa_thanh_phu', N'xã'),
 (28456, 82, N'Xã Mỹ Thành', 'xa_my_thanh', N'xã'),
 (28468, 82, N'Xã Tân Phú', 'xa_tan_phu', N'xã'),
 (28471, 82, N'Xã Bình Phú', 'xa_binh_phu', N'xã'),
 (28477, 82, N'Phường Nhị Quý', 'phuong_nhi_quy', N'phường'),
 (28501, 82, N'Xã Hiệp Đức', 'xa_hiep_duc', N'xã'),
 (28504, 82, N'Xã Long Tiên', 'xa_long_tien', N'xã'),
 (28516, 82, N'Xã Ngũ Hiệp', 'xa_ngu_hiep', N'xã'),
 (28519, 82, N'Xã Châu Thành', 'xa_chau_thanh', N'xã'),
 (28525, 82, N'Xã Tân Hương', 'xa_tan_huong', N'xã'),
 (28537, 82, N'Xã Long Hưng', 'xa_long_hung', N'xã'),
 (28543, 82, N'Xã Long Định', 'xa_long_dinh', N'xã'),
 (28564, 82, N'Xã Bình Trưng', 'xa_binh_trung', N'xã'),
 (28576, 82, N'Xã Vĩnh Kim', 'xa_vinh_kim', N'xã'),
 (28582, 82, N'Xã Kim Sơn', 'xa_kim_son', N'xã'),
 (28594, 82, N'Xã Chợ Gạo', 'xa_cho_gao', N'xã'),
 (28603, 82, N'Xã Mỹ Tịnh An', 'xa_my_tinh_an', N'xã'),
 (28615, 82, N'Xã Lương Hòa Lạc', 'xa_luong_hoa_lac', N'xã'),
 (28627, 82, N'Xã Tân Thuận Bình', 'xa_tan_thuan_binh', N'xã'),
 (28633, 82, N'Xã An Thạnh Thủy', 'xa_an_thanh_thuy', N'xã'),
 (28648, 82, N'Xã Bình Ninh', 'xa_binh_ninh', N'xã'),
 (28651, 82, N'Xã Vĩnh Bình', 'xa_vinh_binh', N'xã'),
 (28660, 82, N'Xã Đồng Sơn', 'xa_dong_son', N'xã'),
 (28663, 82, N'Xã Phú Thành', 'xa_phu_thanh', N'xã'),
 (28678, 82, N'Xã Vĩnh Hựu', 'xa_vinh_huu', N'xã'),
 (28687, 82, N'Xã Long Bình', 'xa_long_binh', N'xã'),
 (28693, 82, N'Xã Tân Thới', 'xa_tan_thoi', N'xã'),
 (28696, 82, N'Xã Tân Phú Đông', 'xa_tan_phu_dong', N'xã'),
 (28702, 82, N'Xã Tân Hòa', 'xa_tan_hoa', N'xã'),
 (28720, 82, N'Xã Gia Thuận', 'xa_gia_thuan', N'xã'),
 (28723, 82, N'Xã Tân Đông', 'xa_tan_dong', N'xã'),
 (28729, 82, N'Phường Sơn Qui', 'phuong_son_qui', N'phường'),
 (28738, 82, N'Xã Tân Điền', 'xa_tan_dien', N'xã'),
 (28747, 82, N'Xã Gò Công Đông', 'xa_go_cong_dong', N'xã'),
 (28756, 86, N'Phường Phú Khương', 'phuong_phu_khuong', N'phường'),
 (28777, 86, N'Phường An Hội', 'phuong_an_hoi', N'phường'),
 (28783, 86, N'Phường Sơn Đông', 'phuong_son_dong', N'phường'),
 (28789, 86, N'Phường Bến Tre', 'phuong_ben_tre', N'phường'),
 (28807, 86, N'Xã Giao Long', 'xa_giao_long', N'xã'),
 (28810, 86, N'Xã Phú Túc', 'xa_phu_tuc', N'xã'),
 (28840, 86, N'Xã Tân Phú', 'xa_tan_phu', N'xã'),
 (28858, 86, N'Phường Phú Tân', 'phuong_phu_tan', N'phường'),
 (28861, 86, N'Xã Tiên Thủy', 'xa_tien_thuy', N'xã'),
 (28870, 86, N'Xã Chợ Lách', 'xa_cho_lach', N'xã'),
 (28879, 86, N'Xã Phú Phụng', 'xa_phu_phung', N'xã'),
 (28894, 86, N'Xã Vĩnh Thành', 'xa_vinh_thanh', N'xã'),
 (28901, 86, N'Xã Hưng Khánh Trung', 'xa_hung_khanh_trung', N'xã'),
 (28903, 86, N'Xã Mỏ Cày', 'xa_mo_cay', N'xã'),
 (28915, 86, N'Xã Phước Mỹ Trung', 'xa_phuoc_my_trung', N'xã'),
 (28921, 86, N'Xã Tân Thành Bình', 'xa_tan_thanh_binh', N'xã'),
 (28945, 86, N'Xã Đồng Khởi', 'xa_dong_khoi', N'xã'),
 (28948, 86, N'Xã Nhuận Phú Tân', 'xa_nhuan_phu_tan', N'xã'),
 (28957, 86, N'Xã An Định', 'xa_an_dinh', N'xã'),
 (28969, 86, N'Xã Thành Thới', 'xa_thanh_thoi', N'xã'),
 (28981, 86, N'Xã Hương Mỹ', 'xa_huong_my', N'xã'),
 (28984, 86, N'Xã Giồng Trôm', 'xa_giong_trom', N'xã'),
 (28987, 86, N'Xã Lương Hòa', 'xa_luong_hoa', N'xã'),
 (28993, 86, N'Xã Lương Phú', 'xa_luong_phu', N'xã'),
 (28996, 86, N'Xã Châu Hòa', 'xa_chau_hoa', N'xã'),
 (29020, 86, N'Xã Phước Long', 'xa_phuoc_long', N'xã'),
 (29029, 86, N'Xã Tân Hào', 'xa_tan_hao', N'xã'),
 (29044, 86, N'Xã Hưng Nhượng', 'xa_hung_nhuong', N'xã'),
 (29050, 86, N'Xã Bình Đại', 'xa_binh_dai', N'xã'),
 (29062, 86, N'Xã Phú Thuận', 'xa_phu_thuan', N'xã'),
 (29077, 86, N'Xã Lộc Thuận', 'xa_loc_thuan', N'xã'),
 (29083, 86, N'Xã Châu Hưng', 'xa_chau_hung', N'xã'),
 (29089, 86, N'Xã Thạnh Trị', 'xa_thanh_tri', N'xã'),
 (29104, 86, N'Xã Thạnh Phước', 'xa_thanh_phuoc', N'xã'),
 (29107, 86, N'Xã Thới Thuận', 'xa_thoi_thuan', N'xã'),
 (29110, 86, N'Xã Ba Tri', 'xa_ba_tri', N'xã'),
 (29122, 86, N'Xã Mỹ Chánh Hòa', 'xa_my_chanh_hoa', N'xã'),
 (29125, 86, N'Xã Bảo Thạnh', 'xa_bao_thanh', N'xã'),
 (29137, 86, N'Xã Tân Xuân', 'xa_tan_xuan', N'xã'),
 (29143, 86, N'Xã An Ngãi Trung', 'xa_an_ngai_trung', N'xã'),
 (29158, 86, N'Xã An Hiệp', 'xa_an_hiep', N'xã'),
 (29167, 86, N'Xã Tân Thủy', 'xa_tan_thuy', N'xã'),
 (29182, 86, N'Xã Thạnh Phú', 'xa_thanh_phu', N'xã'),
 (29191, 86, N'Xã Quới Điền', 'xa_quoi_dien', N'xã'),
 (29194, 86, N'Xã Đại Điền', 'xa_dai_dien', N'xã'),
 (29221, 86, N'Xã Thạnh Hải', 'xa_thanh_hai', N'xã'),
 (29224, 86, N'Xã An Qui', 'xa_an_qui', N'xã'),
 (29227, 86, N'Xã Thạnh Phong', 'xa_thanh_phong', N'xã'),
 (29242, 86, N'Phường Trà Vinh', 'phuong_tra_vinh', N'phường'),
 (29254, 86, N'Phường Nguyệt Hóa', 'phuong_nguyet_hoa', N'phường'),
 (29263, 86, N'Phường Long Đức', 'phuong_long_duc', N'phường'),
 (29266, 86, N'Xã Càng Long', 'xa_cang_long', N'xã'),
 (29275, 86, N'Xã An Trường', 'xa_an_truong', N'xã'),
 (29278, 86, N'Xã Tân An', 'xa_tan_an', N'xã'),
 (29287, 86, N'Xã Bình Phú', 'xa_binh_phu', N'xã'),
 (29302, 86, N'Xã Nhị Long', 'xa_nhi_long', N'xã'),
 (29308, 86, N'Xã Cầu Kè', 'xa_cau_ke', N'xã'),
 (29317, 86, N'Xã An Phú Tân', 'xa_an_phu_tan', N'xã'),
 (29329, 86, N'Xã Phong Thạnh', 'xa_phong_thanh', N'xã'),
 (29335, 86, N'Xã Tam Ngãi', 'xa_tam_ngai', N'xã'),
 (29341, 86, N'Xã Tiểu Cần', 'xa_tieu_can', N'xã'),
 (29362, 86, N'Xã Hùng Hòa', 'xa_hung_hoa', N'xã'),
 (29365, 86, N'Xã Tập Ngãi', 'xa_tap_ngai', N'xã'),
 (29371, 86, N'Xã Tân Hòa', 'xa_tan_hoa', N'xã'),
 (29374, 86, N'Xã Châu Thành', 'xa_chau_thanh', N'xã'),
 (29386, 86, N'Xã Song Lộc', 'xa_song_loc', N'xã'),
 (29398, 86, N'Phường Hòa Thuận', 'phuong_hoa_thuan', N'phường'),
 (29407, 86, N'Xã Hưng Mỹ', 'xa_hung_my', N'xã'),
 (29410, 86, N'Xã Hòa Minh', 'xa_hoa_minh', N'xã'),
 (29413, 86, N'Xã Long Hòa', 'xa_long_hoa', N'xã'),
 (29416, 86, N'Xã Cầu Ngang', 'xa_cau_ngang', N'xã'),
 (29419, 86, N'Xã Mỹ Long', 'xa_my_long', N'xã'),
 (29431, 86, N'Xã Vinh Kim', 'xa_vinh_kim', N'xã'),
 (29446, 86, N'Xã Nhị Trường', 'xa_nhi_truong', N'xã'),
 (29455, 86, N'Xã Hiệp Mỹ', 'xa_hiep_my', N'xã'),
 (29461, 86, N'Xã Trà Cú', 'xa_tra_cu', N'xã'),
 (29467, 86, N'Xã Tập Sơn', 'xa_tap_son', N'xã'),
 (29476, 86, N'Xã Lưu Nghiệp Anh', 'xa_luu_nghiep_anh', N'xã'),
 (29489, 86, N'Xã Hàm Giang', 'xa_ham_giang', N'xã'),
 (29491, 86, N'Xã Đại An', 'xa_dai_an', N'xã'),
 (29497, 86, N'Xã Đôn Châu', 'xa_don_chau', N'xã'),
 (29506, 86, N'Xã Long Hiệp', 'xa_long_hiep', N'xã'),
 (29512, 86, N'Phường Duyên Hải', 'phuong_duyen_hai', N'phường'),
 (29513, 86, N'Xã Long Thành', 'xa_long_thanh', N'xã'),
 (29516, 86, N'Phường Trường Long Hòa', 'phuong_truong_long_hoa', N'phường'),
 (29518, 86, N'Xã Long Hữu', 'xa_long_huu', N'xã'),
 (29530, 86, N'Xã Ngũ Lạc', 'xa_ngu_lac', N'xã'),
 (29533, 86, N'Xã Long Vĩnh', 'xa_long_vinh', N'xã'),
 (29536, 86, N'Xã Đông Hải', 'xa_dong_hai', N'xã'),
 (29551, 86, N'Phường Long Châu', 'phuong_long_chau', N'phường'),
 (29557, 86, N'Phường Phước Hậu', 'phuong_phuoc_hau', N'phường'),
 (29566, 86, N'Phường Tân Ngãi', 'phuong_tan_ngai', N'phường'),
 (29584, 86, N'Xã An Bình', 'xa_an_binh', N'xã'),
 (29590, 86, N'Phường Thanh Đức', 'phuong_thanh_duc', N'phường'),
 (29593, 86, N'Phường Tân Hạnh', 'phuong_tan_hanh', N'phường'),
 (29602, 86, N'Xã Long Hồ', 'xa_long_ho', N'xã'),
 (29611, 86, N'Xã Phú Quới', 'xa_phu_quoi', N'xã'),
 (29623, 86, N'Xã Nhơn Phú', 'xa_nhon_phu', N'xã'),
 (29638, 86, N'Xã Bình Phước', 'xa_binh_phuoc', N'xã'),
 (29641, 86, N'Xã Cái Nhum', 'xa_cai_nhum', N'xã'),
 (29653, 86, N'Xã Tân Long Hội', 'xa_tan_long_hoi', N'xã'),
 (29659, 86, N'Xã Trung Thành', 'xa_trung_thanh', N'xã'),
 (29668, 86, N'Xã Quới An', 'xa_quoi_an', N'xã'),
 (29677, 86, N'Xã Quới Thiện', 'xa_quoi_thien', N'xã'),
 (29683, 86, N'Xã Trung Hiệp', 'xa_trung_hiep', N'xã'),
 (29698, 86, N'Xã Trung Ngãi', 'xa_trung_ngai', N'xã'),
 (29701, 86, N'Xã Hiếu Phụng', 'xa_hieu_phung', N'xã'),
 (29713, 86, N'Xã Hiếu Thành', 'xa_hieu_thanh', N'xã'),
 (29719, 86, N'Xã Tam Bình', 'xa_tam_binh', N'xã'),
 (29728, 86, N'Xã Cái Ngang', 'xa_cai_ngang', N'xã'),
 (29734, 86, N'Xã Hòa Hiệp', 'xa_hoa_hiep', N'xã'),
 (29740, 86, N'Xã Song Phú', 'xa_song_phu', N'xã'),
 (29767, 86, N'Xã Ngãi Tứ', 'xa_ngai_tu', N'xã'),
 (29770, 86, N'Phường Cái Vồn', 'phuong_cai_von', N'phường'),
 (29771, 86, N'Phường Bình Minh', 'phuong_binh_minh', N'phường'),
 (29785, 86, N'Xã Tân Lược', 'xa_tan_luoc', N'xã'),
 (29788, 86, N'Xã Mỹ Thuận', 'xa_my_thuan', N'xã'),
 (29800, 86, N'Xã Tân Quới', 'xa_tan_quoi', N'xã'),
 (29812, 86, N'Phường Đông Thành', 'phuong_dong_thanh', N'phường'),
 (29821, 86, N'Xã Trà Ôn', 'xa_tra_on', N'xã'),
 (29830, 86, N'Xã Hòa Bình', 'xa_hoa_binh', N'xã'),
 (29836, 86, N'Xã Trà Côn', 'xa_tra_con', N'xã'),
 (29845, 86, N'Xã Vĩnh Xuân', 'xa_vinh_xuan', N'xã'),
 (29857, 86, N'Xã Lục Sĩ Thành', 'xa_luc_si_thanh', N'xã'),
 (29869, 82, N'Phường Cao Lãnh', 'phuong_cao_lanh', N'phường'),
 (29884, 82, N'Phường Mỹ Ngãi', 'phuong_my_ngai', N'phường'),
 (29888, 82, N'Phường Mỹ Trà', 'phuong_my_tra', N'phường'),
 (29905, 82, N'Phường Sa Đéc', 'phuong_sa_dec', N'phường'),
 (29926, 82, N'Xã Tân Hồng', 'xa_tan_hong', N'xã'),
 (29929, 82, N'Xã Tân Hộ Cơ', 'xa_tan_ho_co', N'xã'),
 (29938, 82, N'Xã Tân Thành', 'xa_tan_thanh', N'xã'),
 (29944, 82, N'Xã An Phước', 'xa_an_phuoc', N'xã'),
 (29954, 82, N'Phường An Bình', 'phuong_an_binh', N'phường'),
 (29955, 82, N'Phường Hồng Ngự', 'phuong_hong_ngu', N'phường'),
 (29971, 82, N'Xã Thường Phước', 'xa_thuong_phuoc', N'xã'),
 (29978, 82, N'Phường Thường Lạc', 'phuong_thuong_lac', N'phường'),
 (29983, 82, N'Xã Long Khánh', 'xa_long_khanh', N'xã'),
 (29992, 82, N'Xã Long Phú Thuận', 'xa_long_phu_thuan', N'xã'),
 (30001, 82, N'Xã Tràm Chim', 'xa_tram_chim', N'xã'),
 (30010, 82, N'Xã Tam Nông', 'xa_tam_nong', N'xã'),
 (30019, 82, N'Xã An Hòa', 'xa_an_hoa', N'xã'),
 (30025, 82, N'Xã Phú Cường', 'xa_phu_cuong', N'xã'),
 (30028, 82, N'Xã An Long', 'xa_an_long', N'xã'),
 (30034, 82, N'Xã Phú Thọ', 'xa_phu_tho', N'xã'),
 (30037, 82, N'Xã Tháp Mười', 'xa_thap_muoi', N'xã'),
 (30043, 82, N'Xã Phương Thịnh', 'xa_phuong_thinh', N'xã'),
 (30046, 82, N'Xã Trường Xuân', 'xa_truong_xuan', N'xã'),
 (30055, 82, N'Xã Mỹ Quí', 'xa_my_qui', N'xã'),
 (30061, 82, N'Xã Đốc Binh Kiều', 'xa_doc_binh_kieu', N'xã'),
 (30073, 82, N'Xã Thanh Mỹ', 'xa_thanh_my', N'xã'),
 (30076, 82, N'Xã Mỹ Thọ', 'xa_my_tho', N'xã'),
 (30085, 82, N'Xã Ba Sao', 'xa_ba_sao', N'xã'),
 (30088, 82, N'Xã Phong Mỹ', 'xa_phong_my', N'xã'),
 (30112, 82, N'Xã Mỹ Hiệp', 'xa_my_hiep', N'xã'),
 (30118, 82, N'Xã Bình Hàng Trung', 'xa_binh_hang_trung', N'xã'),
 (30130, 82, N'Xã Thanh Bình', 'xa_thanh_binh', N'xã'),
 (30154, 82, N'Xã Tân Long', 'xa_tan_long', N'xã'),
 (30157, 82, N'Xã Tân Thạnh', 'xa_tan_thanh', N'xã'),
 (30163, 82, N'Xã Bình Thành', 'xa_binh_thanh', N'xã'),
 (30169, 82, N'Xã Lấp Vò', 'xa_lap_vo', N'xã'),
 (30178, 82, N'Xã Mỹ An Hưng', 'xa_my_an_hung', N'xã'),
 (30184, 82, N'Xã Tân Khánh Trung', 'xa_tan_khanh_trung', N'xã'),
 (30208, 82, N'Xã Hòa Long', 'xa_hoa_long', N'xã'),
 (30214, 82, N'Xã Tân Dương', 'xa_tan_duong', N'xã'),
 (30226, 82, N'Xã Lai Vung', 'xa_lai_vung', N'xã'),
 (30235, 82, N'Xã Phong Hòa', 'xa_phong_hoa', N'xã'),
 (30244, 82, N'Xã Phú Hựu', 'xa_phu_huu', N'xã'),
 (30253, 82, N'Xã Tân Nhuận Đông', 'xa_tan_nhuan_dong', N'xã'),
 (30259, 82, N'Xã Tân Phú Trung', 'xa_tan_phu_trung', N'xã'),
 (30292, 91, N'Phường Bình Đức', 'phuong_binh_duc', N'phường'),
 (30301, 91, N'Phường Mỹ Thới', 'phuong_my_thoi', N'phường'),
 (30307, 91, N'Phường Long Xuyên', 'phuong_long_xuyen', N'phường'),
 (30313, 91, N'Xã Mỹ Hòa Hưng', 'xa_my_hoa_hung', N'xã'),
 (30316, 91, N'Phường Châu Đốc', 'phuong_chau_doc', N'phường'),
 (30325, 91, N'Phường Vĩnh Tế', 'phuong_vinh_te', N'phường'),
 (30337, 91, N'Xã An Phú', 'xa_an_phu', N'xã'),
 (30341, 91, N'Xã Khánh Bình', 'xa_khanh_binh', N'xã'),
 (30346, 91, N'Xã Nhơn Hội', 'xa_nhon_hoi', N'xã'),
 (30352, 91, N'Xã Phú Hữu', 'xa_phu_huu', N'xã'),
 (30367, 91, N'Xã Vĩnh Hậu', 'xa_vinh_hau', N'xã'),
 (30376, 91, N'Phường Tân Châu', 'phuong_tan_chau', N'phường'),
 (30377, 91, N'Phường Long Phú', 'phuong_long_phu', N'phường'),
 (30385, 91, N'Xã Vĩnh Xương', 'xa_vinh_xuong', N'xã'),
 (30388, 91, N'Xã Tân An', 'xa_tan_an', N'xã'),
 (30403, 91, N'Xã Châu Phong', 'xa_chau_phong', N'xã'),
 (30406, 91, N'Xã Phú Tân', 'xa_phu_tan', N'xã'),
 (30409, 91, N'Xã Chợ Vàm', 'xa_cho_vam', N'xã'),
 (30421, 91, N'Xã Phú Lâm', 'xa_phu_lam', N'xã'),
 (30430, 91, N'Xã Hòa Lạc', 'xa_hoa_lac', N'xã'),
 (30436, 91, N'Xã Phú An', 'xa_phu_an', N'xã'),
 (30445, 91, N'Xã Bình Thạnh Đông', 'xa_binh_thanh_dong', N'xã'),
 (30463, 91, N'Xã Châu Phú', 'xa_chau_phu', N'xã'),
 (30469, 91, N'Xã Mỹ Đức', 'xa_my_duc', N'xã'),
 (30478, 91, N'Xã Vĩnh Thạnh Trung', 'xa_vinh_thanh_trung', N'xã'),
 (30481, 91, N'Xã Thạnh Mỹ Tây', 'xa_thanh_my_tay', N'xã'),
 (30487, 91, N'Xã Bình Mỹ', 'xa_binh_my', N'xã'),
 (30502, 91, N'Phường Thới Sơn', 'phuong_thoi_son', N'phường'),
 (30505, 91, N'Phường Chi Lăng', 'phuong_chi_lang', N'phường'),
 (30520, 91, N'Phường Tịnh Biên', 'phuong_tinh_bien', N'phường'),
 (30526, 91, N'Xã An Cư', 'xa_an_cu', N'xã'),
 (30538, 91, N'Xã Núi Cấm', 'xa_nui_cam', N'xã'),
 (30544, 91, N'Xã Tri Tôn', 'xa_tri_ton', N'xã'),
 (30547, 91, N'Xã Ba Chúc', 'xa_ba_chuc', N'xã'),
 (30568, 91, N'Xã Vĩnh Gia', 'xa_vinh_gia', N'xã'),
 (30577, 91, N'Xã Ô Lâm', 'xa_o_lam', N'xã'),
 (30580, 91, N'Xã Cô Tô', 'xa_co_to', N'xã'),
 (30589, 91, N'Xã An Châu', 'xa_an_chau', N'xã'),
 (30595, 91, N'Xã Cần Đăng', 'xa_can_dang', N'xã'),
 (30604, 91, N'Xã Vĩnh An', 'xa_vinh_an', N'xã'),
 (30607, 91, N'Xã Bình Hòa', 'xa_binh_hoa', N'xã'),
 (30619, 91, N'Xã Vĩnh Hanh', 'xa_vinh_hanh', N'xã'),
 (30628, 91, N'Xã Chợ Mới', 'xa_cho_moi', N'xã'),
 (30631, 91, N'Xã Long Điền', 'xa_long_dien', N'xã'),
 (30643, 91, N'Xã Cù Lao Giêng', 'xa_cu_lao_gieng', N'xã'),
 (30658, 91, N'Xã Nhơn Mỹ', 'xa_nhon_my', N'xã'),
 (30664, 91, N'Xã Long Kiến', 'xa_long_kien', N'xã'),
 (30673, 91, N'Xã Hội An', 'xa_hoi_an', N'xã'),
 (30682, 91, N'Xã Thoại Sơn', 'xa_thoai_son', N'xã'),
 (30685, 91, N'Xã Phú Hòa', 'xa_phu_hoa', N'xã'),
 (30688, 91, N'Xã Óc Eo', 'xa_oc_eo', N'xã'),
 (30691, 91, N'Xã Tây Phú', 'xa_tay_phu', N'xã'),
 (30697, 91, N'Xã Vĩnh Trạch', 'xa_vinh_trach', N'xã'),
 (30709, 91, N'Xã Định Mỹ', 'xa_dinh_my', N'xã'),
 (30742, 91, N'Phường Rạch Giá', 'phuong_rach_gia', N'phường'),
 (30760, 91, N'Phường Vĩnh Thông', 'phuong_vinh_thong', N'phường'),
 (30766, 91, N'Phường Tô Châu', 'phuong_to_chau', N'phường'),
 (30769, 91, N'Phường Hà Tiên', 'phuong_ha_tien', N'phường'),
 (30781, 91, N'Xã Tiên Hải', 'xa_tien_hai', N'xã'),
 (30787, 91, N'Xã Kiên Lương', 'xa_kien_luong', N'xã'),
 (30790, 91, N'Xã Hòa Điền', 'xa_hoa_dien', N'xã'),
 (30793, 91, N'Xã Vĩnh Điều', 'xa_vinh_dieu', N'xã'),
 (30796, 91, N'Xã Giang Thành', 'xa_giang_thanh', N'xã'),
 (30811, 91, N'Xã Sơn Hải', 'xa_son_hai', N'xã'),
 (30814, 91, N'Xã Hòn Nghệ', 'xa_hon_nghe', N'xã'),
 (30817, 91, N'Xã Hòn Đất', 'xa_hon_dat', N'xã'),
 (30823, 91, N'Xã Bình Sơn', 'xa_binh_son', N'xã'),
 (30826, 91, N'Xã Bình Giang', 'xa_binh_giang', N'xã'),
 (30835, 91, N'Xã Sơn Kiên', 'xa_son_kien', N'xã'),
 (30838, 91, N'Xã Mỹ Thuận', 'xa_my_thuan', N'xã'),
 (30850, 91, N'Xã Tân Hiệp', 'xa_tan_hiep', N'xã'),
 (30856, 91, N'Xã Tân Hội', 'xa_tan_hoi', N'xã'),
 (30874, 91, N'Xã Thạnh Đông', 'xa_thanh_dong', N'xã'),
 (30880, 91, N'Xã Châu Thành', 'xa_chau_thanh', N'xã'),
 (30886, 91, N'Xã Thạnh Lộc', 'xa_thanh_loc', N'xã'),
 (30898, 91, N'Xã Bình An', 'xa_binh_an', N'xã'),
 (30904, 91, N'Xã Giồng Riềng', 'xa_giong_rieng', N'xã'),
 (30910, 91, N'Xã Thạnh Hưng', 'xa_thanh_hung', N'xã'),
 (30928, 91, N'Xã Ngọc Chúc', 'xa_ngoc_chuc', N'xã'),
 (30934, 91, N'Xã Hòa Hưng', 'xa_hoa_hung', N'xã'),
 (30943, 91, N'Xã Long Thạnh', 'xa_long_thanh', N'xã'),
 (30949, 91, N'Xã Hòa Thuận', 'xa_hoa_thuan', N'xã'),
 (30952, 91, N'Xã Gò Quao', 'xa_go_quao', N'xã'),
 (30958, 91, N'Xã Định Hòa', 'xa_dinh_hoa', N'xã'),
 (30970, 91, N'Xã Vĩnh Hòa Hưng', 'xa_vinh_hoa_hung', N'xã'),
 (30982, 91, N'Xã Vĩnh Tuy', 'xa_vinh_tuy', N'xã'),
 (30985, 91, N'Xã An Biên', 'xa_an_bien', N'xã'),
 (30988, 91, N'Xã Tây Yên', 'xa_tay_yen', N'xã'),
 (31006, 91, N'Xã Đông Thái', 'xa_dong_thai', N'xã'),
 (31012, 91, N'Xã Vĩnh Hòa', 'xa_vinh_hoa', N'xã'),
 (31018, 91, N'Xã An Minh', 'xa_an_minh', N'xã'),
 (31024, 91, N'Xã Đông Hòa', 'xa_dong_hoa', N'xã'),
 (31027, 91, N'Xã U Minh Thượng', 'xa_u_minh_thuong', N'xã'),
 (31031, 91, N'Xã Tân Thạnh', 'xa_tan_thanh', N'xã'),
 (31036, 91, N'Xã Đông Hưng', 'xa_dong_hung', N'xã'),
 (31042, 91, N'Xã Vân Khánh', 'xa_van_khanh', N'xã'),
 (31051, 91, N'Xã Vĩnh Phong', 'xa_vinh_phong', N'xã'),
 (31064, 91, N'Xã Vĩnh Bình', 'xa_vinh_binh', N'xã'),
 (31069, 91, N'Xã Vĩnh Thuận', 'xa_vinh_thuan', N'xã'),
 (31078, 91, N'Đặc khu Phú Quốc', 'dac_khu_phu_quoc', N'đặc khu'),
 (31105, 91, N'Đặc khu Thổ Châu', 'dac_khu_tho_chau', N'đặc khu'),
 (31108, 91, N'Đặc khu Kiên Hải', 'dac_khu_kien_hai', N'đặc khu'),
 (31120, 92, N'Phường Cái Khế', 'phuong_cai_khe', N'phường'),
 (31135, 92, N'Phường Ninh Kiều', 'phuong_ninh_kieu', N'phường'),
 (31147, 92, N'Phường Tân An', 'phuong_tan_an', N'phường'),
 (31150, 92, N'Phường An Bình', 'phuong_an_binh', N'phường'),
 (31153, 92, N'Phường Ô Môn', 'phuong_o_mon', N'phường'),
 (31157, 92, N'Phường Thới Long', 'phuong_thoi_long', N'phường'),
 (31162, 92, N'Phường Phước Thới', 'phuong_phuoc_thoi', N'phường'),
 (31168, 92, N'Phường Bình Thủy', 'phuong_binh_thuy', N'phường'),
 (31174, 92, N'Phường Thới An Đông', 'phuong_thoi_an_dong', N'phường'),
 (31183, 92, N'Phường Long Tuyền', 'phuong_long_tuyen', N'phường'),
 (31186, 92, N'Phường Cái Răng', 'phuong_cai_rang', N'phường'),
 (31201, 92, N'Phường Hưng Phú', 'phuong_hung_phu', N'phường'),
 (31207, 92, N'Phường Thốt Nốt', 'phuong_thot_not', N'phường'),
 (31213, 92, N'Phường Tân Lộc', 'phuong_tan_loc', N'phường'),
 (31217, 92, N'Phường Trung Nhứt', 'phuong_trung_nhut', N'phường'),
 (31228, 92, N'Phường Thuận Hưng', 'phuong_thuan_hung', N'phường'),
 (31231, 92, N'Xã Thạnh An', 'xa_thanh_an', N'xã'),
 (31232, 92, N'Xã Vĩnh Thạnh', 'xa_vinh_thanh', N'xã'),
 (31237, 92, N'Xã Vĩnh Trinh', 'xa_vinh_trinh', N'xã'),
 (31246, 92, N'Xã Thạnh Quới', 'xa_thanh_quoi', N'xã'),
 (31249, 92, N'Xã Thạnh Phú', 'xa_thanh_phu', N'xã'),
 (31255, 92, N'Xã Trung Hưng', 'xa_trung_hung', N'xã'),
 (31258, 92, N'Xã Thới Lai', 'xa_thoi_lai', N'xã'),
 (31261, 92, N'Xã Cờ Đỏ', 'xa_co_do', N'xã'),
 (31264, 92, N'Xã Thới Hưng', 'xa_thoi_hung', N'xã'),
 (31273, 92, N'Xã Đông Hiệp', 'xa_dong_hiep', N'xã'),
 (31282, 92, N'Xã Đông Thuận', 'xa_dong_thuan', N'xã'),
 (31288, 92, N'Xã Trường Thành', 'xa_truong_thanh', N'xã'),
 (31294, 92, N'Xã Trường Xuân', 'xa_truong_xuan', N'xã'),
 (31299, 92, N'Xã Phong Điền', 'xa_phong_dien', N'xã'),
 (31309, 92, N'Xã Trường Long', 'xa_truong_long', N'xã'),
 (31315, 92, N'Xã Nhơn Ái', 'xa_nhon_ai', N'xã'),
 (31321, 92, N'Phường Vị Thanh', 'phuong_vi_thanh', N'phường'),
 (31333, 92, N'Phường Vị Tân', 'phuong_vi_tan', N'phường'),
 (31338, 92, N'Xã Hỏa Lựu', 'xa_hoa_luu', N'xã'),
 (31340, 92, N'Phường Ngã Bảy', 'phuong_nga_bay', N'phường'),
 (31342, 92, N'Xã Tân Hòa', 'xa_tan_hoa', N'xã'),
 (31348, 92, N'Xã Trường Long Tây', 'xa_truong_long_tay', N'xã'),
 (31360, 92, N'Xã Thạnh Xuân', 'xa_thanh_xuan', N'xã'),
 (31366, 92, N'Xã Châu Thành', 'xa_chau_thanh', N'xã'),
 (31369, 92, N'Xã Đông Phước', 'xa_dong_phuoc', N'xã'),
 (31378, 92, N'Xã Phú Hữu', 'xa_phu_huu', N'xã'),
 (31393, 92, N'Xã Hòa An', 'xa_hoa_an', N'xã'),
 (31396, 92, N'Xã Hiệp Hưng', 'xa_hiep_hung', N'xã'),
 (31399, 92, N'Xã Tân Bình', 'xa_tan_binh', N'xã'),
 (31408, 92, N'Xã Thạnh Hòa', 'xa_thanh_hoa', N'xã'),
 (31411, 92, N'Phường Đại Thành', 'phuong_dai_thanh', N'phường'),
 (31420, 92, N'Xã Phụng Hiệp', 'xa_phung_hiep', N'xã'),
 (31426, 92, N'Xã Phương Bình', 'xa_phuong_binh', N'xã'),
 (31432, 92, N'Xã Tân Phước Hưng', 'xa_tan_phuoc_hung', N'xã'),
 (31441, 92, N'Xã Vị Thủy', 'xa_vi_thuy', N'xã'),
 (31453, 92, N'Xã Vĩnh Thuận Đông', 'xa_vinh_thuan_dong', N'xã'),
 (31459, 92, N'Xã Vĩnh Tường', 'xa_vinh_tuong', N'xã'),
 (31465, 92, N'Xã Vị Thanh 1', 'xa_vi_thanh_1', N'xã'),
 (31471, 92, N'Phường Long Mỹ', 'phuong_long_my', N'phường'),
 (31473, 92, N'Phường Long Bình', 'phuong_long_binh', N'phường'),
 (31480, 92, N'Phường Long Phú 1', 'phuong_long_phu_1', N'phường'),
 (31489, 92, N'Xã Vĩnh Viễn', 'xa_vinh_vien', N'xã'),
 (31492, 92, N'Xã Lương Tâm', 'xa_luong_tam', N'xã'),
 (31495, 92, N'Xã Xà Phiên', 'xa_xa_phien', N'xã'),
 (31507, 92, N'Phường Sóc Trăng', 'phuong_soc_trang', N'phường'),
 (31510, 92, N'Phường Phú Lợi', 'phuong_phu_loi', N'phường'),
 (31528, 92, N'Xã Kế Sách', 'xa_ke_sach', N'xã'),
 (31531, 92, N'Xã An Lạc Thôn', 'xa_an_lac_thon', N'xã'),
 (31537, 92, N'Xã Phong Nẫm', 'xa_phong_nam', N'xã'),
 (31540, 92, N'Xã Thới An Hội', 'xa_thoi_an_hoi', N'xã'),
 (31552, 92, N'Xã Nhơn Mỹ', 'xa_nhon_my', N'xã'),
 (31561, 92, N'Xã Đại Hải', 'xa_dai_hai', N'xã'),
 (31567, 92, N'Xã Mỹ Tú', 'xa_my_tu', N'xã'),
 (31569, 92, N'Xã Phú Tâm', 'xa_phu_tam', N'xã'),
 (31570, 92, N'Xã Hồ Đắc Kiện', 'xa_ho_dac_kien', N'xã'),
 (31579, 92, N'Xã Long Hưng', 'xa_long_hung', N'xã'),
 (31582, 92, N'Xã Thuận Hòa', 'xa_thuan_hoa', N'xã'),
 (31591, 92, N'Xã Mỹ Hương', 'xa_my_huong', N'xã'),
 (31594, 92, N'Xã An Ninh', 'xa_an_ninh', N'xã'),
 (31603, 92, N'Xã Mỹ Phước', 'xa_my_phuoc', N'xã'),
 (31615, 92, N'Xã An Thạnh', 'xa_an_thanh', N'xã'),
 (31633, 92, N'Xã Cù Lao Dung', 'xa_cu_lao_dung', N'xã'),
 (31639, 92, N'Xã Long Phú', 'xa_long_phu', N'xã'),
 (31645, 92, N'Xã Đại Ngãi', 'xa_dai_ngai', N'xã'),
 (31654, 92, N'Xã Trường Khánh', 'xa_truong_khanh', N'xã'),
 (31666, 92, N'Xã Tân Thạnh', 'xa_tan_thanh', N'xã'),
 (31673, 92, N'Xã Trần Đề', 'xa_tran_de', N'xã'),
 (31675, 92, N'Xã Liêu Tú', 'xa_lieu_tu', N'xã'),
 (31679, 92, N'Xã Lịch Hội Thượng', 'xa_lich_hoi_thuong', N'xã'),
 (31684, 92, N'Phường Mỹ Xuyên', 'phuong_my_xuyen', N'phường'),
 (31687, 92, N'Xã Tài Văn', 'xa_tai_van', N'xã'),
 (31699, 92, N'Xã Thạnh Thới An', 'xa_thanh_thoi_an', N'xã'),
 (31708, 92, N'Xã Nhu Gia', 'xa_nhu_gia', N'xã'),
 (31717, 92, N'Xã Hòa Tú', 'xa_hoa_tu', N'xã'),
 (31723, 92, N'Xã Ngọc Tố', 'xa_ngoc_to', N'xã'),
 (31726, 92, N'Xã Gia Hòa', 'xa_gia_hoa', N'xã'),
 (31732, 92, N'Phường Ngã Năm', 'phuong_nga_nam', N'phường'),
 (31741, 92, N'Xã Tân Long', 'xa_tan_long', N'xã'),
 (31753, 92, N'Phường Mỹ Quới', 'phuong_my_quoi', N'phường'),
 (31756, 92, N'Xã Phú Lộc', 'xa_phu_loc', N'xã'),
 (31759, 92, N'Xã Lâm Tân', 'xa_lam_tan', N'xã'),
 (31777, 92, N'Xã Vĩnh Lợi', 'xa_vinh_loi', N'xã'),
 (31783, 92, N'Phường Vĩnh Châu', 'phuong_vinh_chau', N'phường'),
 (31789, 92, N'Phường Khánh Hòa', 'phuong_khanh_hoa', N'phường'),
 (31795, 92, N'Xã Vĩnh Hải', 'xa_vinh_hai', N'xã'),
 (31804, 92, N'Phường Vĩnh Phước', 'phuong_vinh_phuoc', N'phường'),
 (31810, 92, N'Xã Lai Hòa', 'xa_lai_hoa', N'xã'),
 (31825, 96, N'Phường Bạc Liêu', 'phuong_bac_lieu', N'phường'),
 (31834, 96, N'Phường Vĩnh Trạch', 'phuong_vinh_trach', N'phường'),
 (31840, 96, N'Phường Hiệp Thành', 'phuong_hiep_thanh', N'phường'),
 (31843, 96, N'Xã Hồng Dân', 'xa_hong_dan', N'xã'),
 (31849, 96, N'Xã Ninh Quới', 'xa_ninh_quoi', N'xã'),
 (31858, 96, N'Xã Vĩnh Lộc', 'xa_vinh_loc', N'xã'),
 (31864, 96, N'Xã Ninh Thạnh Lợi', 'xa_ninh_thanh_loi', N'xã'),
 (31867, 96, N'Xã Phước Long', 'xa_phuoc_long', N'xã'),
 (31876, 96, N'Xã Vĩnh Phước', 'xa_vinh_phuoc', N'xã'),
 (31882, 96, N'Xã Vĩnh Thanh', 'xa_vinh_thanh', N'xã'),
 (31885, 96, N'Xã Phong Hiệp', 'xa_phong_hiep', N'xã'),
 (31891, 96, N'Xã Hòa Bình', 'xa_hoa_binh', N'xã'),
 (31894, 96, N'Xã Châu Thới', 'xa_chau_thoi', N'xã'),
 (31900, 96, N'Xã Vĩnh Lợi', 'xa_vinh_loi', N'xã'),
 (31906, 96, N'Xã Hưng Hội', 'xa_hung_hoi', N'xã'),
 (31918, 96, N'Xã Vĩnh Mỹ', 'xa_vinh_my', N'xã'),
 (31927, 96, N'Xã Vĩnh Hậu', 'xa_vinh_hau', N'xã'),
 (31942, 96, N'Phường Giá Rai', 'phuong_gia_rai', N'phường'),
 (31951, 96, N'Phường Láng Tròn', 'phuong_lang_tron', N'phường'),
 (31957, 96, N'Xã Phong Thạnh', 'xa_phong_thanh', N'xã'),
 (31972, 96, N'Xã Gành Hào', 'xa_ganh_hao', N'xã'),
 (31975, 96, N'Xã Đông Hải', 'xa_dong_hai', N'xã'),
 (31985, 96, N'Xã Long Điền', 'xa_long_dien', N'xã'),
 (31988, 96, N'Xã An Trạch', 'xa_an_trach', N'xã'),
 (31993, 96, N'Xã Định Thành', 'xa_dinh_thanh', N'xã'),
 (32002, 96, N'Phường An Xuyên', 'phuong_an_xuyen', N'phường'),
 (32014, 96, N'Phường Lý Văn Lâm', 'phuong_ly_van_lam', N'phường'),
 (32025, 96, N'Phường Tân Thành', 'phuong_tan_thanh', N'phường'),
 (32041, 96, N'Phường Hòa Thành', 'phuong_hoa_thanh', N'phường'),
 (32044, 96, N'Xã Nguyễn Phích', 'xa_nguyen_phich', N'xã'),
 (32047, 96, N'Xã U Minh', 'xa_u_minh', N'xã'),
 (32059, 96, N'Xã Khánh An', 'xa_khanh_an', N'xã'),
 (32062, 96, N'Xã Khánh Lâm', 'xa_khanh_lam', N'xã'),
 (32065, 96, N'Xã Thới Bình', 'xa_thoi_binh', N'xã'),
 (32069, 96, N'Xã Biển Bạch', 'xa_bien_bach', N'xã'),
 (32071, 96, N'Xã Trí Phải', 'xa_tri_phai', N'xã'),
 (32083, 96, N'Xã Tân Lộc', 'xa_tan_loc', N'xã'),
 (32092, 96, N'Xã Hồ Thị Kỷ', 'xa_ho_thi_ky', N'xã'),
 (32095, 96, N'Xã Trần Văn Thời', 'xa_tran_van_thoi', N'xã'),
 (32098, 96, N'Xã Sông Đốc', 'xa_song_doc', N'xã'),
 (32104, 96, N'Xã Đá Bạc', 'xa_da_bac', N'xã'),
 (32110, 96, N'Xã Khánh Bình', 'xa_khanh_binh', N'xã'),
 (32119, 96, N'Xã Khánh Hưng', 'xa_khanh_hung', N'xã'),
 (32128, 96, N'Xã Cái Nước', 'xa_cai_nuoc', N'xã'),
 (32134, 96, N'Xã Lương Thế Trân', 'xa_luong_the_tran', N'xã'),
 (32137, 96, N'Xã Tân Hưng', 'xa_tan_hung', N'xã'),
 (32140, 96, N'Xã Hưng Mỹ', 'xa_hung_my', N'xã'),
 (32152, 96, N'Xã Đầm Dơi', 'xa_dam_doi', N'xã'),
 (32155, 96, N'Xã Tạ An Khương', 'xa_ta_an_khuong', N'xã'),
 (32161, 96, N'Xã Trần Phán', 'xa_tran_phan', N'xã'),
 (32167, 96, N'Xã Tân Thuận', 'xa_tan_thuan', N'xã'),
 (32182, 96, N'Xã Quách Phẩm', 'xa_quach_pham', N'xã'),
 (32185, 96, N'Xã Thanh Tùng', 'xa_thanh_tung', N'xã'),
 (32188, 96, N'Xã Tân Tiến', 'xa_tan_tien', N'xã'),
 (32191, 96, N'Xã Năm Căn', 'xa_nam_can', N'xã'),
 (32201, 96, N'Xã Đất Mới', 'xa_dat_moi', N'xã'),
 (32206, 96, N'Xã Tam Giang', 'xa_tam_giang', N'xã'),
 (32212, 96, N'Xã Cái Đôi Vàm', 'xa_cai_doi_vam', N'xã'),
 (32214, 96, N'Xã Phú Mỹ', 'xa_phu_my', N'xã'),
 (32218, 96, N'Xã Phú Tân', 'xa_phu_tan', N'xã'),
 (32227, 96, N'Xã Nguyễn Việt Khái', 'xa_nguyen_viet_khai', N'xã'),
 (32236, 96, N'Xã Tân Ân', 'xa_tan_an', N'xã'),
 (32244, 96, N'Xã Phan Ngọc Hiển', 'xa_phan_ngoc_hien', N'xã'),
 (32248, 96, N'Xã Đất Mũi', 'xa_dat_mui', N'xã');

BEGIN TRANSACTION;

MERGE dbo.Provinces AS t
USING #Provinces AS s ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET Name = s.Name, Codename = s.Codename, DivisionType = s.DivisionType,
    PhoneCode = s.PhoneCode, IsActive = 1, LastSyncedAt = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET THEN INSERT (Code, Name, Codename, DivisionType, PhoneCode, IsActive, LastSyncedAt)
    VALUES (s.Code, s.Name, s.Codename, s.DivisionType, s.PhoneCode, 1, SYSUTCDATETIME())
WHEN NOT MATCHED BY SOURCE AND t.IsActive = 1 THEN UPDATE SET IsActive = 0, LastSyncedAt = SYSUTCDATETIME();

MERGE dbo.Wards AS t
USING #Wards AS s ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET ProvinceCode = s.ProvinceCode, Name = s.Name, Codename = s.Codename,
    DivisionType = s.DivisionType, IsActive = 1, LastSyncedAt = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET THEN INSERT (Code, ProvinceCode, Name, Codename, DivisionType, IsActive, LastSyncedAt)
    VALUES (s.Code, s.ProvinceCode, s.Name, s.Codename, s.DivisionType, 1, SYSUTCDATETIME())
WHEN NOT MATCHED BY SOURCE AND t.IsActive = 1 THEN UPDATE SET IsActive = 0, LastSyncedAt = SYSUTCDATETIME();

COMMIT TRANSACTION;

DECLARE @P INT = (SELECT COUNT(*) FROM dbo.Provinces WHERE IsActive = 1);
DECLARE @W INT = (SELECT COUNT(*) FROM dbo.Wards WHERE IsActive = 1);
PRINT CONCAT(N'Provinces đang dùng: ', @P, N'; Wards đang dùng: ', @W);

DROP TABLE #Provinces;
DROP TABLE #Wards;
GO

/* =====================================================================
   PHẦN 2. DANH MỤC (MERGE theo khóa tự nhiên, Id cố định dạng UUIDv7
   0193a000-0000-7000-8000-000000000NNN: 001-003 Roles, 1xx Industries,
   2xx-3xx Skills, 4xx Universities, 5xx Majors, 6xx RecruitmentTags; 7xx quảng cáo mẫu ở phần 4)
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;   -- bắt buộc khi ghi vào bảng có filtered index (sqlcmd mặc định OFF, hãy chạy với -I)

BEGIN TRANSACTION;

-- ---------------------------------------------------------------- Roles
MERGE dbo.Roles AS t
USING (VALUES
    ('0193a000-0000-7000-8000-000000000001', N'Admin',    N'ADMIN'),
    ('0193a000-0000-7000-8000-000000000002', N'Employer', N'EMPLOYER'),
    ('0193a000-0000-7000-8000-000000000003', N'Student',  N'STUDENT')
) AS s (Id, Name, NormalizedName)
ON t.NormalizedName = s.NormalizedName
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, NormalizedName, ConcurrencyStamp) VALUES (s.Id, s.Name, s.NormalizedName, CONVERT(NVARCHAR(36), NEWID()));

-- ---------------------------------------------------------------- ApplicationStatuses
MERGE dbo.ApplicationStatuses AS t
USING (VALUES
    (1, 'SUBMITTED',    N'Đã nộp',       N'Submitted',    1, 0),
    (2, 'REVIEWING',    N'Đang xem xét', N'Reviewing',    2, 0),
    (3, 'INTERVIEWING', N'Phỏng vấn',    N'Interviewing', 3, 0),
    (4, 'OFFERED',      N'Đã gửi đề nghị nhận việc', N'Job offer sent', 4, 0),
    (5, 'HIRED',        N'Đã tuyển',     N'Hired',        5, 1),
    (6, 'REJECTED',     N'Từ chối',      N'Rejected',     6, 1),
    (7, 'WITHDRAWN',    N'Đã rút hồ sơ', N'Withdrawn',    7, 1)
) AS s (Id, Code, NameVi, NameEn, SortOrder, IsFinal)
ON t.Id = s.Id
WHEN MATCHED THEN UPDATE SET Code = s.Code, NameVi = s.NameVi, NameEn = s.NameEn, SortOrder = s.SortOrder, IsFinal = s.IsFinal
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Code, NameVi, NameEn, SortOrder, IsFinal) VALUES (s.Id, s.Code, s.NameVi, s.NameEn, s.SortOrder, s.IsFinal);

-- ---------------------------------------------------------------- Industries
MERGE dbo.Industries AS t
USING (VALUES
    ('0193a000-0000-7000-8000-000000000101', 'IT', N'Công nghệ thông tin', N'Information Technology'),
    ('0193a000-0000-7000-8000-000000000102', 'FINANCE', N'Tài chính - Ngân hàng', N'Finance & Banking'),
    ('0193a000-0000-7000-8000-000000000103', 'MARKETING', N'Marketing - Truyền thông', N'Marketing & Communications'),
    ('0193a000-0000-7000-8000-000000000104', 'ACCOUNTING', N'Kế toán - Kiểm toán', N'Accounting & Auditing'),
    ('0193a000-0000-7000-8000-000000000105', 'EDUCATION', N'Giáo dục - Đào tạo', N'Education & Training'),
    ('0193a000-0000-7000-8000-000000000106', 'MANUFACTURING', N'Sản xuất', N'Manufacturing'),
    ('0193a000-0000-7000-8000-000000000107', 'LOGISTICS', N'Logistics - Vận tải', N'Logistics & Transport'),
    ('0193a000-0000-7000-8000-000000000108', 'HOSPITALITY', N'Nhà hàng - Khách sạn', N'Hospitality'),
    ('0193a000-0000-7000-8000-000000000109', 'HEALTHCARE', N'Y tế', N'Healthcare'),
    ('0193a000-0000-7000-8000-000000000110', 'OTHER', N'Khác', N'Other'),
    ('0193a000-0000-7000-8000-000000000111', 'ECOMMERCE', N'Thương mại điện tử - Bán lẻ', N'E-commerce & Retail'),
    ('0193a000-0000-7000-8000-000000000112', 'TELECOM', N'Viễn thông', N'Telecommunications'),
    ('0193a000-0000-7000-8000-000000000113', 'CONSTRUCTION', N'Xây dựng - Kiến trúc', N'Construction & Architecture'),
    ('0193a000-0000-7000-8000-000000000114', 'REAL_ESTATE', N'Bất động sản', N'Real Estate'),
    ('0193a000-0000-7000-8000-000000000115', 'DESIGN', N'Thiết kế - Sáng tạo', N'Design & Creative')
) AS s (Id, Code, NameVi, NameEn)
ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET NameVi = s.NameVi, NameEn = s.NameEn
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Code, NameVi, NameEn, IsActive) VALUES (s.Id, s.Code, s.NameVi, s.NameEn, 1);

-- ---------------------------------------------------------------- Universities
MERGE dbo.Universities AS t
USING (
    SELECT v.Id, v.Code, v.NameVi, v.NameEn, p.Code AS ProvinceCode
    FROM (VALUES
        ('0193a000-0000-7000-8000-000000000401', 'HUST', N'Đại học Bách khoa Hà Nội', N'Hanoi University of Science and Technology', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000402', 'VNU-UET', N'Trường Đại học Công nghệ - ĐHQG Hà Nội', N'VNU University of Engineering and Technology', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000403', 'VNU-HUS', N'Trường Đại học Khoa học Tự nhiên - ĐHQG Hà Nội', N'VNU University of Science', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000404', 'VNU-ULIS', N'Trường Đại học Ngoại ngữ - ĐHQG Hà Nội', N'VNU University of Languages and International Studies', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000405', 'NEU', N'Đại học Kinh tế Quốc dân', N'National Economics University', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000406', 'FTU', N'Trường Đại học Ngoại thương', N'Foreign Trade University', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000407', 'PTIT', N'Học viện Công nghệ Bưu chính Viễn thông', N'Posts and Telecommunications Institute of Technology', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000408', 'HANU', N'Trường Đại học Hà Nội', N'Hanoi University', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000409', 'TMU', N'Trường Đại học Thương mại', N'Thuongmai University', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000410', 'AOF', N'Học viện Tài chính', N'Academy of Finance', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000411', 'BAV', N'Học viện Ngân hàng', N'Banking Academy of Vietnam', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000412', 'HUCE', N'Trường Đại học Xây dựng Hà Nội', N'Hanoi University of Civil Engineering', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000413', 'HMU', N'Trường Đại học Y Hà Nội', N'Hanoi Medical University', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000414', 'FPTU', N'Trường Đại học FPT', N'FPT University', 'ha_noi'),
        ('0193a000-0000-7000-8000-000000000415', 'HCMUT', N'Trường Đại học Bách khoa - ĐHQG TP.HCM', N'Ho Chi Minh City University of Technology', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000416', 'HCMUS', N'Trường Đại học Khoa học Tự nhiên - ĐHQG TP.HCM', N'University of Science, VNU-HCM', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000417', 'UIT', N'Trường Đại học Công nghệ Thông tin - ĐHQG TP.HCM', N'University of Information Technology, VNU-HCM', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000418', 'IU', N'Trường Đại học Quốc tế - ĐHQG TP.HCM', N'International University, VNU-HCM', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000419', 'UEL', N'Trường Đại học Kinh tế - Luật - ĐHQG TP.HCM', N'University of Economics and Law, VNU-HCM', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000420', 'UEH', N'Đại học Kinh tế TP.HCM', N'University of Economics Ho Chi Minh City', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000421', 'HCMUTE', N'Trường Đại học Sư phạm Kỹ thuật TP.HCM', N'HCMC University of Technology and Education', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000422', 'TDTU', N'Trường Đại học Tôn Đức Thắng', N'Ton Duc Thang University', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000423', 'HUFLIT', N'Trường Đại học Ngoại ngữ - Tin học TP.HCM', N'HCMC University of Foreign Languages and Information Technology', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000424', 'OU', N'Trường Đại học Mở TP.HCM', N'Ho Chi Minh City Open University', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000425', 'HUTECH', N'Trường Đại học Công nghệ TP.HCM', N'HCMC University of Technology', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000426', 'IUH', N'Trường Đại học Công nghiệp TP.HCM', N'Industrial University of Ho Chi Minh City', 'ho_chi_minh'),
        ('0193a000-0000-7000-8000-000000000427', 'DUT', N'Trường Đại học Bách khoa - Đại học Đà Nẵng', N'University of Science and Technology - The University of Da Nang', 'da_nang'),
        ('0193a000-0000-7000-8000-000000000428', 'DUE', N'Trường Đại học Kinh tế - Đại học Đà Nẵng', N'University of Economics - The University of Da Nang', 'da_nang'),
        ('0193a000-0000-7000-8000-000000000429', 'DTU', N'Trường Đại học Duy Tân', N'Duy Tan University', 'da_nang'),
        ('0193a000-0000-7000-8000-000000000430', 'HUSC', N'Trường Đại học Khoa học - Đại học Huế', N'University of Sciences - Hue University', 'hue'),
        ('0193a000-0000-7000-8000-000000000431', 'CTU', N'Trường Đại học Cần Thơ', N'Can Tho University', 'can_tho'),
        ('0193a000-0000-7000-8000-000000000432', 'VMU', N'Trường Đại học Hàng hải Việt Nam', N'Vietnam Maritime University', 'hai_phong'),
        ('0193a000-0000-7000-8000-000000000433', 'UEF', N'Trường Đại học Kinh tế - Tài chính TP.HCM', N'University of Economics and Finance', 'ho_chi_minh')
    ) AS v (Id, Code, NameVi, NameEn, ProvinceCodename)
    LEFT JOIN dbo.Provinces AS p ON p.Codename = v.ProvinceCodename
) AS s
ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET NameVi = s.NameVi, NameEn = s.NameEn, ProvinceCode = COALESCE(s.ProvinceCode, t.ProvinceCode)
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Code, NameVi, NameEn, ProvinceCode, IsActive) VALUES (s.Id, s.Code, s.NameVi, s.NameEn, s.ProvinceCode, 1);

-- ---------------------------------------------------------------- Majors
MERGE dbo.Majors AS t
USING (VALUES
    ('0193a000-0000-7000-8000-000000000501', '7480201', N'Công nghệ thông tin', N'Information Technology'),
    ('0193a000-0000-7000-8000-000000000502', '7480101', N'Khoa học máy tính', N'Computer Science'),
    ('0193a000-0000-7000-8000-000000000503', '7480103', N'Kỹ thuật phần mềm', N'Software Engineering'),
    ('0193a000-0000-7000-8000-000000000504', '7480102', N'Mạng máy tính và truyền thông dữ liệu', N'Computer Networks and Data Communications'),
    ('0193a000-0000-7000-8000-000000000505', '7480104', N'Hệ thống thông tin', N'Information Systems'),
    ('0193a000-0000-7000-8000-000000000506', '7480202', N'An toàn thông tin', N'Information Security'),
    ('0193a000-0000-7000-8000-000000000507', '7480107', N'Trí tuệ nhân tạo', N'Artificial Intelligence'),
    ('0193a000-0000-7000-8000-000000000508', '7460108', N'Khoa học dữ liệu', N'Data Science'),
    ('0193a000-0000-7000-8000-000000000509', '7340101', N'Quản trị kinh doanh', N'Business Administration'),
    ('0193a000-0000-7000-8000-000000000510', '7340115', N'Marketing', N'Marketing'),
    ('0193a000-0000-7000-8000-000000000511', '7340120', N'Kinh doanh quốc tế', N'International Business'),
    ('0193a000-0000-7000-8000-000000000512', '7340121', N'Kinh doanh thương mại', N'Commerce'),
    ('0193a000-0000-7000-8000-000000000513', '7340122', N'Thương mại điện tử', N'E-commerce'),
    ('0193a000-0000-7000-8000-000000000514', '7340201', N'Tài chính - Ngân hàng', N'Finance and Banking'),
    ('0193a000-0000-7000-8000-000000000515', '7340301', N'Kế toán', N'Accounting'),
    ('0193a000-0000-7000-8000-000000000516', '7340302', N'Kiểm toán', N'Auditing'),
    ('0193a000-0000-7000-8000-000000000517', '7340404', N'Quản trị nhân lực', N'Human Resource Management'),
    ('0193a000-0000-7000-8000-000000000518', '7310101', N'Kinh tế', N'Economics'),
    ('0193a000-0000-7000-8000-000000000519', '7310106', N'Kinh tế quốc tế', N'International Economics'),
    ('0193a000-0000-7000-8000-000000000520', '7380101', N'Luật', N'Law'),
    ('0193a000-0000-7000-8000-000000000521', '7220201', N'Ngôn ngữ Anh', N'English Language'),
    ('0193a000-0000-7000-8000-000000000522', '7220204', N'Ngôn ngữ Trung Quốc', N'Chinese Language'),
    ('0193a000-0000-7000-8000-000000000523', '7220209', N'Ngôn ngữ Nhật', N'Japanese Language'),
    ('0193a000-0000-7000-8000-000000000524', '7140231', N'Sư phạm Tiếng Anh', N'English Language Teacher Education'),
    ('0193a000-0000-7000-8000-000000000525', '7320104', N'Truyền thông đa phương tiện', N'Multimedia Communications'),
    ('0193a000-0000-7000-8000-000000000526', '7320108', N'Quan hệ công chúng', N'Public Relations'),
    ('0193a000-0000-7000-8000-000000000527', '7210403', N'Thiết kế đồ họa', N'Graphic Design'),
    ('0193a000-0000-7000-8000-000000000528', '7510605', N'Logistics và Quản lý chuỗi cung ứng', N'Logistics and Supply Chain Management'),
    ('0193a000-0000-7000-8000-000000000529', '7520207', N'Kỹ thuật điện tử - viễn thông', N'Electronics and Telecommunications Engineering'),
    ('0193a000-0000-7000-8000-000000000530', '7520201', N'Kỹ thuật điện', N'Electrical Engineering'),
    ('0193a000-0000-7000-8000-000000000531', '7520103', N'Kỹ thuật cơ khí', N'Mechanical Engineering'),
    ('0193a000-0000-7000-8000-000000000532', '7520216', N'Kỹ thuật điều khiển và tự động hóa', N'Control and Automation Engineering'),
    ('0193a000-0000-7000-8000-000000000533', '7580201', N'Kỹ thuật xây dựng', N'Civil Engineering'),
    ('0193a000-0000-7000-8000-000000000534', '7810103', N'Quản trị dịch vụ du lịch và lữ hành', N'Tourism and Travel Services Management'),
    ('0193a000-0000-7000-8000-000000000535', '7810201', N'Quản trị khách sạn', N'Hotel Management'),
    ('0193a000-0000-7000-8000-000000000536', '7720201', N'Dược học', N'Pharmacy'),
    ('0193a000-0000-7000-8000-000000000537', '7720301', N'Điều dưỡng', N'Nursing')
) AS s (Id, Code, NameVi, NameEn)
ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET NameVi = s.NameVi, NameEn = s.NameEn
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Code, NameVi, NameEn, IsActive) VALUES (s.Id, s.Code, s.NameVi, s.NameEn, 1);

-- ---------------------------------------------------------------- Skills (Category: 1 Technical, 2 Soft, 3 Language, 4 Tool)
MERGE dbo.Skills AS t
USING (VALUES
    ('0193a000-0000-7000-8000-000000000201', N'C#', N'C#', 1),
    ('0193a000-0000-7000-8000-000000000202', N'ASP.NET Core', N'ASP.NET CORE', 1),
    ('0193a000-0000-7000-8000-000000000203', N'SQL Server', N'SQL SERVER', 1),
    ('0193a000-0000-7000-8000-000000000204', N'JavaScript', N'JAVASCRIPT', 1),
    ('0193a000-0000-7000-8000-000000000205', N'React', N'REACT', 1),
    ('0193a000-0000-7000-8000-000000000206', N'Python', N'PYTHON', 1),
    ('0193a000-0000-7000-8000-000000000207', N'Git', N'GIT', 4),
    ('0193a000-0000-7000-8000-000000000208', N'Giao tiếp', N'GIAO TIẾP', 2),
    ('0193a000-0000-7000-8000-000000000209', N'Làm việc nhóm', N'LÀM VIỆC NHÓM', 2),
    ('0193a000-0000-7000-8000-000000000210', N'Tiếng Anh', N'TIẾNG ANH', 3),
    ('0193a000-0000-7000-8000-000000000211', N'Entity Framework Core', N'ENTITY FRAMEWORK CORE', 1),
    ('0193a000-0000-7000-8000-000000000212', N'Java', N'JAVA', 1),
    ('0193a000-0000-7000-8000-000000000213', N'Spring Boot', N'SPRING BOOT', 1),
    ('0193a000-0000-7000-8000-000000000214', N'Kotlin', N'KOTLIN', 1),
    ('0193a000-0000-7000-8000-000000000215', N'Django', N'DJANGO', 1),
    ('0193a000-0000-7000-8000-000000000216', N'FastAPI', N'FASTAPI', 1),
    ('0193a000-0000-7000-8000-000000000217', N'TypeScript', N'TYPESCRIPT', 1),
    ('0193a000-0000-7000-8000-000000000218', N'HTML/CSS', N'HTML/CSS', 1),
    ('0193a000-0000-7000-8000-000000000219', N'Angular', N'ANGULAR', 1),
    ('0193a000-0000-7000-8000-000000000220', N'Vue.js', N'VUE.JS', 1),
    ('0193a000-0000-7000-8000-000000000221', N'Next.js', N'NEXT.JS', 1),
    ('0193a000-0000-7000-8000-000000000222', N'Node.js', N'NODE.JS', 1),
    ('0193a000-0000-7000-8000-000000000223', N'PHP', N'PHP', 1),
    ('0193a000-0000-7000-8000-000000000224', N'Laravel', N'LARAVEL', 1),
    ('0193a000-0000-7000-8000-000000000225', N'Go', N'GO', 1),
    ('0193a000-0000-7000-8000-000000000226', N'Swift', N'SWIFT', 1),
    ('0193a000-0000-7000-8000-000000000227', N'Flutter', N'FLUTTER', 1),
    ('0193a000-0000-7000-8000-000000000228', N'React Native', N'REACT NATIVE', 1),
    ('0193a000-0000-7000-8000-000000000229', N'Android', N'ANDROID', 1),
    ('0193a000-0000-7000-8000-000000000230', N'iOS', N'IOS', 1),
    ('0193a000-0000-7000-8000-000000000231', N'MySQL', N'MYSQL', 1),
    ('0193a000-0000-7000-8000-000000000232', N'PostgreSQL', N'POSTGRESQL', 1),
    ('0193a000-0000-7000-8000-000000000233', N'MongoDB', N'MONGODB', 1),
    ('0193a000-0000-7000-8000-000000000234', N'Redis', N'REDIS', 1),
    ('0193a000-0000-7000-8000-000000000235', N'REST API', N'REST API', 1),
    ('0193a000-0000-7000-8000-000000000236', N'GraphQL', N'GRAPHQL', 1),
    ('0193a000-0000-7000-8000-000000000237', N'Microservices', N'MICROSERVICES', 1),
    ('0193a000-0000-7000-8000-000000000238', N'Lập trình hướng đối tượng', N'LẬP TRÌNH HƯỚNG ĐỐI TƯỢNG', 1),
    ('0193a000-0000-7000-8000-000000000239', N'Cấu trúc dữ liệu và giải thuật', N'CẤU TRÚC DỮ LIỆU VÀ GIẢI THUẬT', 1),
    ('0193a000-0000-7000-8000-000000000240', N'Kiểm thử phần mềm', N'KIỂM THỬ PHẦN MỀM', 1),
    ('0193a000-0000-7000-8000-000000000241', N'Kiểm thử tự động', N'KIỂM THỬ TỰ ĐỘNG', 1),
    ('0193a000-0000-7000-8000-000000000242', N'Unit Testing', N'UNIT TESTING', 1),
    ('0193a000-0000-7000-8000-000000000243', N'Docker', N'DOCKER', 1),
    ('0193a000-0000-7000-8000-000000000244', N'Kubernetes', N'KUBERNETES', 1),
    ('0193a000-0000-7000-8000-000000000245', N'CI/CD', N'CI/CD', 1),
    ('0193a000-0000-7000-8000-000000000246', N'Linux', N'LINUX', 1),
    ('0193a000-0000-7000-8000-000000000247', N'AWS', N'AWS', 1),
    ('0193a000-0000-7000-8000-000000000248', N'Microsoft Azure', N'MICROSOFT AZURE', 1),
    ('0193a000-0000-7000-8000-000000000249', N'Quản trị mạng', N'QUẢN TRỊ MẠNG', 1),
    ('0193a000-0000-7000-8000-000000000250', N'An ninh mạng', N'AN NINH MẠNG', 1),
    ('0193a000-0000-7000-8000-000000000251', N'Phân tích dữ liệu', N'PHÂN TÍCH DỮ LIỆU', 1),
    ('0193a000-0000-7000-8000-000000000252', N'SQL', N'SQL', 1),
    ('0193a000-0000-7000-8000-000000000253', N'Machine Learning', N'MACHINE LEARNING', 1),
    ('0193a000-0000-7000-8000-000000000254', N'Deep Learning', N'DEEP LEARNING', 1),
    ('0193a000-0000-7000-8000-000000000255', N'Xử lý ngôn ngữ tự nhiên', N'XỬ LÝ NGÔN NGỮ TỰ NHIÊN', 1),
    ('0193a000-0000-7000-8000-000000000256', N'Thị giác máy tính', N'THỊ GIÁC MÁY TÍNH', 1),
    ('0193a000-0000-7000-8000-000000000257', N'Pandas', N'PANDAS', 1),
    ('0193a000-0000-7000-8000-000000000258', N'TensorFlow', N'TENSORFLOW', 1),
    ('0193a000-0000-7000-8000-000000000259', N'PyTorch', N'PYTORCH', 1),
    ('0193a000-0000-7000-8000-000000000260', N'Thống kê', N'THỐNG KÊ', 1),
    ('0193a000-0000-7000-8000-000000000261', N'Thiết kế UI/UX', N'THIẾT KẾ UI/UX', 1),
    ('0193a000-0000-7000-8000-000000000262', N'Thiết kế đồ họa', N'THIẾT KẾ ĐỒ HỌA', 1),
    ('0193a000-0000-7000-8000-000000000263', N'Dựng video', N'DỰNG VIDEO', 1),
    ('0193a000-0000-7000-8000-000000000264', N'Digital Marketing', N'DIGITAL MARKETING', 1),
    ('0193a000-0000-7000-8000-000000000265', N'SEO', N'SEO', 1),
    ('0193a000-0000-7000-8000-000000000266', N'Google Ads', N'GOOGLE ADS', 1),
    ('0193a000-0000-7000-8000-000000000267', N'Facebook Ads', N'FACEBOOK ADS', 1),
    ('0193a000-0000-7000-8000-000000000268', N'Content Marketing', N'CONTENT MARKETING', 1),
    ('0193a000-0000-7000-8000-000000000269', N'Viết nội dung', N'VIẾT NỘI DUNG', 1),
    ('0193a000-0000-7000-8000-000000000270', N'Quản lý mạng xã hội', N'QUẢN LÝ MẠNG XÃ HỘI', 1),
    ('0193a000-0000-7000-8000-000000000271', N'Nghiên cứu thị trường', N'NGHIÊN CỨU THỊ TRƯỜNG', 1),
    ('0193a000-0000-7000-8000-000000000272', N'Quan hệ công chúng', N'QUAN HỆ CÔNG CHÚNG', 1),
    ('0193a000-0000-7000-8000-000000000273', N'Tổ chức sự kiện', N'TỔ CHỨC SỰ KIỆN', 1),
    ('0193a000-0000-7000-8000-000000000274', N'Bán hàng', N'BÁN HÀNG', 1),
    ('0193a000-0000-7000-8000-000000000275', N'Phân tích nghiệp vụ', N'PHÂN TÍCH NGHIỆP VỤ', 1),
    ('0193a000-0000-7000-8000-000000000276', N'Quản lý dự án', N'QUẢN LÝ DỰ ÁN', 1),
    ('0193a000-0000-7000-8000-000000000277', N'Tuyển dụng', N'TUYỂN DỤNG', 1),
    ('0193a000-0000-7000-8000-000000000278', N'Quản trị nhân sự', N'QUẢN TRỊ NHÂN SỰ', 1),
    ('0193a000-0000-7000-8000-000000000279', N'Thương mại điện tử', N'THƯƠNG MẠI ĐIỆN TỬ', 1),
    ('0193a000-0000-7000-8000-000000000280', N'Kế toán tổng hợp', N'KẾ TOÁN TỔNG HỢP', 1),
    ('0193a000-0000-7000-8000-000000000281', N'Kế toán thuế', N'KẾ TOÁN THUẾ', 1),
    ('0193a000-0000-7000-8000-000000000282', N'Kiểm toán', N'KIỂM TOÁN', 1),
    ('0193a000-0000-7000-8000-000000000283', N'Lập báo cáo tài chính', N'LẬP BÁO CÁO TÀI CHÍNH', 1),
    ('0193a000-0000-7000-8000-000000000284', N'Phân tích tài chính', N'PHÂN TÍCH TÀI CHÍNH', 1),
    ('0193a000-0000-7000-8000-000000000285', N'Thẩm định tín dụng', N'THẨM ĐỊNH TÍN DỤNG', 1),
    ('0193a000-0000-7000-8000-000000000286', N'Quản lý rủi ro', N'QUẢN LÝ RỦI RO', 1),
    ('0193a000-0000-7000-8000-000000000287', N'IFRS', N'IFRS', 1),
    ('0193a000-0000-7000-8000-000000000288', N'Xuất nhập khẩu', N'XUẤT NHẬP KHẨU', 1),
    ('0193a000-0000-7000-8000-000000000289', N'Khai báo hải quan', N'KHAI BÁO HẢI QUAN', 1),
    ('0193a000-0000-7000-8000-000000000290', N'Quản lý kho', N'QUẢN LÝ KHO', 1),
    ('0193a000-0000-7000-8000-000000000291', N'Quản lý chuỗi cung ứng', N'QUẢN LÝ CHUỖI CUNG ỨNG', 1),
    ('0193a000-0000-7000-8000-000000000292', N'Incoterms', N'INCOTERMS', 1),
    ('0193a000-0000-7000-8000-000000000293', N'Quản lý chất lượng QA/QC', N'QUẢN LÝ CHẤT LƯỢNG QA/QC', 1),
    ('0193a000-0000-7000-8000-000000000294', N'Lean Manufacturing', N'LEAN MANUFACTURING', 1),
    ('0193a000-0000-7000-8000-000000000295', N'Lập trình PLC', N'LẬP TRÌNH PLC', 1),
    ('0193a000-0000-7000-8000-000000000296', N'Thiết kế cơ khí', N'THIẾT KẾ CƠ KHÍ', 1),
    ('0193a000-0000-7000-8000-000000000297', N'Đọc bản vẽ kỹ thuật', N'ĐỌC BẢN VẼ KỸ THUẬT', 1),
    ('0193a000-0000-7000-8000-000000000298', N'Dự toán công trình', N'DỰ TOÁN CÔNG TRÌNH', 1),
    ('0193a000-0000-7000-8000-000000000299', N'Lễ tân khách sạn', N'LỄ TÂN KHÁCH SẠN', 1),
    ('0193a000-0000-7000-8000-000000000300', N'Nghiệp vụ nhà hàng', N'NGHIỆP VỤ NHÀ HÀNG', 1),
    ('0193a000-0000-7000-8000-000000000301', N'Điều hành tour', N'ĐIỀU HÀNH TOUR', 1),
    ('0193a000-0000-7000-8000-000000000302', N'Tư vấn dược', N'TƯ VẤN DƯỢC', 1),
    ('0193a000-0000-7000-8000-000000000303', N'Chăm sóc người bệnh', N'CHĂM SÓC NGƯỜI BỆNH', 1),
    ('0193a000-0000-7000-8000-000000000304', N'Giảng dạy', N'GIẢNG DẠY', 1),
    ('0193a000-0000-7000-8000-000000000305', N'Thiết kế bài giảng', N'THIẾT KẾ BÀI GIẢNG', 1),
    ('0193a000-0000-7000-8000-000000000306', N'Jira', N'JIRA', 4),
    ('0193a000-0000-7000-8000-000000000307', N'Postman', N'POSTMAN', 4),
    ('0193a000-0000-7000-8000-000000000308', N'Visual Studio Code', N'VISUAL STUDIO CODE', 4),
    ('0193a000-0000-7000-8000-000000000309', N'Figma', N'FIGMA', 4),
    ('0193a000-0000-7000-8000-000000000310', N'Adobe Photoshop', N'ADOBE PHOTOSHOP', 4),
    ('0193a000-0000-7000-8000-000000000311', N'Adobe Illustrator', N'ADOBE ILLUSTRATOR', 4),
    ('0193a000-0000-7000-8000-000000000312', N'Adobe Premiere Pro', N'ADOBE PREMIERE PRO', 4),
    ('0193a000-0000-7000-8000-000000000313', N'Canva', N'CANVA', 4),
    ('0193a000-0000-7000-8000-000000000314', N'Microsoft Excel', N'MICROSOFT EXCEL', 4),
    ('0193a000-0000-7000-8000-000000000315', N'Microsoft Word', N'MICROSOFT WORD', 4),
    ('0193a000-0000-7000-8000-000000000316', N'Microsoft PowerPoint', N'MICROSOFT POWERPOINT', 4),
    ('0193a000-0000-7000-8000-000000000317', N'Power BI', N'POWER BI', 4),
    ('0193a000-0000-7000-8000-000000000318', N'Tableau', N'TABLEAU', 4),
    ('0193a000-0000-7000-8000-000000000319', N'Google Analytics', N'GOOGLE ANALYTICS', 4),
    ('0193a000-0000-7000-8000-000000000320', N'MISA', N'MISA', 4),
    ('0193a000-0000-7000-8000-000000000321', N'SAP', N'SAP', 4),
    ('0193a000-0000-7000-8000-000000000322', N'AutoCAD', N'AUTOCAD', 4),
    ('0193a000-0000-7000-8000-000000000323', N'SolidWorks', N'SOLIDWORKS', 4),
    ('0193a000-0000-7000-8000-000000000324', N'Revit', N'REVIT', 4),
    ('0193a000-0000-7000-8000-000000000325', N'Giải quyết vấn đề', N'GIẢI QUYẾT VẤN ĐỀ', 2),
    ('0193a000-0000-7000-8000-000000000326', N'Tư duy phản biện', N'TƯ DUY PHẢN BIỆN', 2),
    ('0193a000-0000-7000-8000-000000000327', N'Quản lý thời gian', N'QUẢN LÝ THỜI GIAN', 2),
    ('0193a000-0000-7000-8000-000000000328', N'Thuyết trình', N'THUYẾT TRÌNH', 2),
    ('0193a000-0000-7000-8000-000000000329', N'Lãnh đạo', N'LÃNH ĐẠO', 2),
    ('0193a000-0000-7000-8000-000000000330', N'Tự học', N'TỰ HỌC', 2),
    ('0193a000-0000-7000-8000-000000000331', N'Chịu được áp lực', N'CHỊU ĐƯỢC ÁP LỰC', 2),
    ('0193a000-0000-7000-8000-000000000332', N'Sáng tạo', N'SÁNG TẠO', 2),
    ('0193a000-0000-7000-8000-000000000333', N'Đàm phán', N'ĐÀM PHÁN', 2),
    ('0193a000-0000-7000-8000-000000000334', N'Chăm sóc khách hàng', N'CHĂM SÓC KHÁCH HÀNG', 2),
    ('0193a000-0000-7000-8000-000000000335', N'Cẩn thận, tỉ mỉ', N'CẨN THẬN, TỈ MỈ', 2),
    ('0193a000-0000-7000-8000-000000000336', N'Tiếng Nhật', N'TIẾNG NHẬT', 3),
    ('0193a000-0000-7000-8000-000000000337', N'Tiếng Hàn', N'TIẾNG HÀN', 3),
    ('0193a000-0000-7000-8000-000000000338', N'Tiếng Trung', N'TIẾNG TRUNG', 3),
    ('0193a000-0000-7000-8000-000000000339', N'Tiếng Pháp', N'TIẾNG PHÁP', 3),
    ('0193a000-0000-7000-8000-000000000340', N'Tiếng Đức', N'TIẾNG ĐỨC', 3)
) AS s (Id, Name, NormalizedName, Category)
ON t.NormalizedName = s.NormalizedName
WHEN MATCHED THEN UPDATE SET Name = s.Name, Category = s.Category, IsApproved = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, NormalizedName, Category, IsApproved, IsActive) VALUES (s.Id, s.Name, s.NormalizedName, s.Category, 1, 1);

-- ---------------------------------------------------------------- RecruitmentTags (tag tuyển dụng theo nhóm ngành)
MERGE dbo.RecruitmentTags AS t
USING (VALUES
    ('0193a000-0000-7000-8000-000000000601', 'LAP_TRINH',   N'Lập trình phần mềm',        N'Software development',     1),
    ('0193a000-0000-7000-8000-000000000602', 'KIEM_THU',    N'Kiểm thử phần mềm',         N'Software testing',         2),
    ('0193a000-0000-7000-8000-000000000603', 'DU_LIEU_AI',  N'Dữ liệu và AI',             N'Data and AI',              3),
    ('0193a000-0000-7000-8000-000000000604', 'THIET_KE',    N'Thiết kế UI/UX',            N'UI/UX design',             4),
    ('0193a000-0000-7000-8000-000000000605', 'MARKETING',   N'Marketing',                 N'Marketing',                5),
    ('0193a000-0000-7000-8000-000000000606', 'TMDT',        N'Thương mại điện tử',        N'E-commerce',               6),
    ('0193a000-0000-7000-8000-000000000607', 'KINH_DOANH',  N'Kinh doanh - Bán hàng',     N'Sales',                    7),
    ('0193a000-0000-7000-8000-000000000608', 'KE_TOAN',     N'Kế toán - Kiểm toán',       N'Accounting and audit',     8),
    ('0193a000-0000-7000-8000-000000000609', 'TAI_CHINH',   N'Tài chính - Ngân hàng',     N'Finance and banking',      9),
    ('0193a000-0000-7000-8000-000000000610', 'LOGISTICS',   N'Xuất nhập khẩu - Logistics', N'Import-export and logistics', 10),
    ('0193a000-0000-7000-8000-000000000611', 'CO_KHI',      N'Cơ khí - Sản xuất',         N'Mechanical engineering',   11),
    ('0193a000-0000-7000-8000-000000000612', 'KHACH_SAN',   N'Du lịch - Khách sạn',       N'Hospitality and tourism',  12),
    ('0193a000-0000-7000-8000-000000000613', 'GIAO_DUC',    N'Giáo dục - Đào tạo',        N'Education',                13),
    ('0193a000-0000-7000-8000-000000000614', 'Y_DUOC',      N'Y tế - Dược',               N'Healthcare and pharmacy',  14)
) AS s (Id, Code, NameVi, NameEn, SortOrder)
ON t.Code = s.Code
WHEN MATCHED THEN UPDATE SET NameVi = s.NameVi, NameEn = s.NameEn, SortOrder = s.SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Code, NameVi, NameEn, SortOrder, IsActive) VALUES (s.Id, s.Code, s.NameVi, s.NameEn, s.SortOrder, 1);

-- ---------------------------------------------------------------- AdSlots (vị trí quảng cáo; giữ nguyên số lượng đã đặt)
MERGE dbo.AdSlots AS t
USING (VALUES (1, 1), (2, 1), (3, 2), (4, 1), (5, 1), (6, 1), (7, 1), (8, 1), (9, 1), (10, 1)) AS s (Code, MaxVisible)
ON t.Code = s.Code
WHEN NOT MATCHED BY TARGET THEN INSERT (Code, MaxVisible) VALUES (s.Code, s.MaxVisible);

COMMIT TRANSACTION;

DECLARE @Summary NVARCHAR(200) = CONCAT(N'Industries: ', (SELECT COUNT(*) FROM dbo.Industries),
    N'; Universities: ', (SELECT COUNT(*) FROM dbo.Universities),
    N'; Majors: ', (SELECT COUNT(*) FROM dbo.Majors),
    N'; Skills: ', (SELECT COUNT(*) FROM dbo.Skills),
    N'; RecruitmentTags: ', (SELECT COUNT(*) FROM dbo.RecruitmentTags));
PRINT @Summary;
GO

/* =====================================================================
   PHẦN 3. DỮ LIỆU DEMO (khoảng 50 dòng mỗi bảng)
   - Ngẫu nhiên có seed: cùng @Seed thì sinh ra cùng dữ liệu.
   - Đã có tài khoản demo (@example.com) thì bỏ qua phần này; đặt @Reset = 1 để xóa và tạo lại.
   - Mọi tài khoản demo có mật khẩu: Demo@12345
   ===================================================================== */

-- Hàm phụ trợ (xóa ở cuối file): số ngẫu nhiên [0, 1) theo khóa, và UUIDv7 theo thời điểm + khóa.
CREATE OR ALTER FUNCTION dbo.SeedDemo_Rand (@Seed INT, @Key NVARCHAR(400))
RETURNS FLOAT
AS
BEGIN
    RETURN CAST(CAST(SUBSTRING(HASHBYTES('SHA2_256', CONCAT(@Seed, N'|', @Key)), 1, 4) AS BIGINT) AS FLOAT) / 4294967296.0;
END;
GO

CREATE OR ALTER FUNCTION dbo.SeedDemo_Uuid (@At DATETIME2(3), @Key NVARCHAR(400))
RETURNS UNIQUEIDENTIFIER
AS
BEGIN
    DECLARE @Ts VARCHAR(16) = CONVERT(VARCHAR(16), CAST(DATEDIFF_BIG(MILLISECOND, '19700101', @At) AS BINARY(8)), 2);
    DECLARE @Hash VARBINARY(32) = HASHBYTES('SHA2_256', @Key);
    DECLARE @Hex VARCHAR(64) = CONVERT(VARCHAR(64), @Hash, 2);
    -- 48 bit thời gian | phiên bản 7 | biến thể 10xx | phần ngẫu nhiên
    RETURN CAST(CONCAT(SUBSTRING(@Ts, 5, 8), '-', SUBSTRING(@Ts, 13, 4), '-7', SUBSTRING(@Hex, 1, 3), '-',
        SUBSTRING('89AB', CAST(SUBSTRING(@Hash, 20, 1) AS INT) % 4 + 1, 1), SUBSTRING(@Hex, 4, 3), '-',
        SUBSTRING(@Hex, 7, 12)) AS UNIQUEIDENTIFIER);
END;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @Seed  INT = 2026;  -- đổi số này để có bộ dữ liệu khác
DECLARE @Reset BIT = 0;     -- 1 = XÓA TOÀN BỘ dữ liệu nghiệp vụ (người dùng, công ty, tin, hồ sơ...) rồi tạo lại; giữ danh mục
-- Hash ASP.NET Core Identity (V3, PBKDF2-HMAC-SHA512, 100.000 vòng) của mật khẩu "Demo@12345"
DECLARE @PasswordHash NVARCHAR(MAX) = N'AQAAAAIAAYagAAAAEDAxMjM0NTY3ODk6Ozw9Pj+Hx1FgdOIFTVliVnfIgWC8i9SkXJTO58z6yw3Hv4a7UA==';

DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
DECLARE @Today DATE = CAST(DATEADD(HOUR, 7, @Now) AS DATE);   -- ngày theo giờ Việt Nam
DECLARE @SuspendAt DATETIME2(0) = DATEADD(DAY, -20, @Now);    -- thời điểm đình chỉ công ty demo
DECLARE @RoleAdmin    UNIQUEIDENTIFIER = '0193a000-0000-7000-8000-000000000001';
DECLARE @RoleEmployer UNIQUEIDENTIFIER = '0193a000-0000-7000-8000-000000000002';
DECLARE @RoleStudent  UNIQUEIDENTIFIER = '0193a000-0000-7000-8000-000000000003';

IF @Reset = 0 AND EXISTS (SELECT 1 FROM dbo.Users WHERE NormalizedEmail LIKE N'%@EXAMPLE.COM')
BEGIN
    PRINT N'Đã có dữ liệu demo (tài khoản @example.com): bỏ qua phần demo. Đặt @Reset = 1 để xóa và tạo lại.';
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Wards) OR (SELECT COUNT(*) FROM dbo.Skills) < 100
BEGIN
    RAISERROR(N'Thiếu dữ liệu danh mục (phần 1 và 2 của file này chưa chạy thành công).', 16, 1);
    RETURN;
END;

BEGIN TRANSACTION;

IF @Reset = 1
BEGIN
    DELETE FROM dbo.AISuggestions;
    DELETE FROM dbo.MatchingResultSkills;
    DELETE FROM dbo.MatchingResults;
    DELETE FROM dbo.Messages;
    UPDATE dbo.Interviews SET SelectedSlotId = NULL;
    DELETE FROM dbo.InterviewSlots;
    DELETE FROM dbo.Interviews;
    DELETE FROM dbo.ApplicationStatusHistory;
    DELETE FROM dbo.Applications;
    DELETE FROM dbo.CVParsedSkills;
    DELETE FROM dbo.CVTags;
    DELETE FROM dbo.CVs;
    DELETE FROM dbo.StudentSkills;
    DELETE FROM dbo.StudentExperiences;
    DELETE FROM dbo.StudentEducations;
    DELETE FROM dbo.StudentProfiles;
    DELETE FROM dbo.ExportLogs;
    DELETE FROM dbo.JobPostingReviews;
    DELETE FROM dbo.JobPostingSkills;
    DELETE FROM dbo.JobPostingTags;
    DELETE FROM dbo.JobPostingTranslations;
    DELETE FROM dbo.JobPostings;
    DELETE FROM dbo.CompanyRecruiters;
    DELETE FROM dbo.CompanyVerifications;
    DELETE FROM dbo.Companies;
    DELETE FROM dbo.EmployerProfiles;
    DELETE FROM dbo.Notifications;
    DELETE FROM dbo.EmailOutbox;
    DELETE FROM dbo.AuditLogs;
    DELETE FROM dbo.UserConsents;
    DELETE FROM dbo.UserRoles;
    DELETE FROM dbo.UserLogins;
    DELETE FROM dbo.UserTokens;
    DELETE FROM dbo.UserClaims;
    DELETE FROM dbo.Users;
    PRINT N'Đã xóa dữ liệu nghiệp vụ cũ.';
END;

/* ---------------------------------------------------------------------
   3.1 Kho văn bản
   --------------------------------------------------------------------- */

SELECT TOP (2000) n = CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS INT)
INTO #N FROM sys.all_objects a CROSS JOIN sys.all_objects b;

-- Họ (có trọng số: Nguyễn phổ biến nhất)
SELECT i = CAST(ROW_NUMBER() OVER (ORDER BY v.Ord, x.n) AS INT), v.Name
INTO #Fam
FROM (VALUES (1, N'Nguyễn', 38), (2, N'Trần', 11), (3, N'Lê', 9), (4, N'Phạm', 7), (5, N'Hoàng', 5), (6, N'Huỳnh', 4),
             (7, N'Phan', 4), (8, N'Vũ', 4), (9, N'Võ', 4), (10, N'Đặng', 2), (11, N'Bùi', 2), (12, N'Đỗ', 2), (13, N'Hồ', 2),
             (14, N'Ngô', 2), (15, N'Dương', 1), (16, N'Lý', 1)) v (Ord, Name, W)
JOIN #N x ON x.n <= v.W;
DECLARE @FamCnt INT = (SELECT COUNT(*) FROM #Fam);

-- Tên đệm / tên theo giới tính: MM, FM = tên đệm nam / nữ; MG, FG = tên nam / nữ
SELECT v.Kind, i = CAST(ROW_NUMBER() OVER (PARTITION BY v.Kind ORDER BY s.value) AS INT), Name = s.value
INTO #Nm
FROM (VALUES
    ('MM', N'Văn,Minh,Đức,Quang,Hoàng,Thành,Tuấn,Gia,Hữu,Công,Anh,Trọng'),
    ('FM', N'Thị,Ngọc,Thu,Thanh,Phương,Minh,Bảo,Khánh,Hồng,Mai,Diệu,Quỳnh'),
    ('MG', N'An,Bảo,Bình,Cường,Dũng,Duy,Đạt,Hải,Hiếu,Hoàng,Huy,Hùng,Khang,Khoa,Kiên,Long,Lâm,Minh,Nam,Nghĩa,Nhân,Phát,Phong,Phúc,Quân,Sơn,Tài,Thắng,Thịnh,Tiến,Trung,Tuấn,Việt,Vinh,Vũ'),
    ('FG', N'Anh,Châu,Chi,Diệp,Dung,Giang,Hà,Hạnh,Hằng,Hiền,Hoa,Huyền,Hương,Lan,Linh,Ly,Mai,My,Nga,Ngân,Ngọc,Nhi,Nhung,Oanh,Phương,Quỳnh,Tâm,Thảo,Thư,Trang,Trâm,Uyên,Vân,Vy,Yến')
) v (Kind, List)
CROSS APPLY STRING_SPLIT(v.List, ',') s;
SELECT Kind, Cnt = COUNT(*) INTO #NmCnt FROM #Nm GROUP BY Kind;

SELECT i = CAST(ROW_NUMBER() OVER (ORDER BY s.value) AS INT), Name = s.value
INTO #Street
FROM STRING_SPLIT(N'Lê Lợi,Nguyễn Huệ,Trần Hưng Đạo,Hai Bà Trưng,Lý Thường Kiệt,Nguyễn Trãi,Điện Biên Phủ,Cách Mạng Tháng Tám,Võ Văn Kiệt,Phạm Văn Đồng,Nguyễn Văn Linh,Lê Duẩn,Hoàng Quốc Việt,Xuân Thủy,Cầu Giấy,Nguyễn Thị Minh Khai,Pasteur,Bạch Đằng,Hùng Vương,Quang Trung', ',') s;

-- Phường / xã đang dùng, đánh số theo tỉnh để chọn ngẫu nhiên
SELECT w.ProvinceCode, w.Code, rn = CAST(ROW_NUMBER() OVER (PARTITION BY w.ProvinceCode ORDER BY w.Code) AS INT),
       Cnt = COUNT(*) OVER (PARTITION BY w.ProvinceCode)
INTO #W FROM dbo.Wards w WHERE w.IsActive = 1;

DECLARE @HN INT = (SELECT Code FROM dbo.Provinces WHERE Codename = 'ha_noi');
DECLARE @HCM INT = (SELECT Code FROM dbo.Provinces WHERE Codename = 'ho_chi_minh');

-- Thông tin theo lĩnh vực để đặt tên công ty (tên giả) và số công ty mỗi lĩnh vực (tổng 45)
SELECT v.*
INTO #IndInfo
FROM (VALUES
    (1,  'IT',            15, N'Phần mềm',            N'Software',            N'Software',  N'phát triển phần mềm, ứng dụng web và di động cho khách hàng trong và ngoài nước'),
    (2,  'FINANCE',       4,  N'Tài chính',           N'Finance',             N'Finance',   N'cung cấp dịch vụ tài chính cá nhân và cho vay tiêu dùng'),
    (3,  'ACCOUNTING',    4,  N'Kế toán Kiểm toán',   N'Accounting & Audit',  N'Audit',     N'cung cấp dịch vụ kế toán, kiểm toán và tư vấn thuế'),
    (4,  'MARKETING',     5,  N'Truyền thông',        N'Media',               N'Media',     N'là agency truyền thông số: sản xuất nội dung, quảng cáo và tổ chức sự kiện'),
    (5,  'ECOMMERCE',     4,  N'Thương mại điện tử',  N'E-commerce',          N'Shop',      N'vận hành gian hàng chính hãng trên các sàn thương mại điện tử'),
    (6,  'LOGISTICS',     4,  N'Logistics',           N'Logistics',           N'Logistics', N'cung cấp dịch vụ kho bãi, vận tải và thủ tục hải quan'),
    (7,  'MANUFACTURING', 3,  N'Cơ khí Chính xác',    N'Precision Engineering', N'Precision', N'gia công linh kiện cơ khí chính xác cho nhà máy điện tử'),
    (8,  'HOSPITALITY',   2,  N'Du lịch và Khách sạn', N'Hotels & Travel',    N'Hotels',    N'vận hành khách sạn và dịch vụ lữ hành'),
    (9,  'EDUCATION',     2,  N'Giáo dục',            N'Education',           N'Education', N'vận hành hệ thống trung tâm ngoại ngữ'),
    (10, 'HEALTHCARE',    2,  N'Dược phẩm',           N'Pharma',              N'Pharma',    N'sản xuất, phân phối dược phẩm và vận hành chuỗi nhà thuốc')
) v (IndOrd, IndustryCode, CompanyCount, TypeVi, TypeEn, ShortSuffix, About);

-- Thương hiệu giả (tên Việt + slug không dấu cho email / website)
SELECT i = CAST(ROW_NUMBER() OVER (ORDER BY v.Ord) AS INT), v.Brand, v.Slug
INTO #Brand
FROM (VALUES
    (1, N'Sao Khuê', 'saokhue'), (2, N'Lam Giang', 'lamgiang'), (3, N'Nắng Mai', 'nangmai'), (4, N'Hải Âu', 'haiau'),
    (5, N'Cánh Cam', 'canhcam'), (6, N'Mây Xanh', 'mayxanh'), (7, N'Trúc Lâm', 'truclam'), (8, N'Thành Đồng', 'thanhdong'),
    (9, N'Phú Quý', 'phuquy'), (10, N'Minh Bạch', 'minhbach'), (11, N'Tín Việt', 'tinviet'), (12, N'Bông Lau', 'bonglau'),
    (13, N'Tia Chớp', 'tiachop'), (14, N'Chợ Phố', 'chopho'), (15, N'Cảng Xanh', 'cangxanh'), (16, N'Đông Hải', 'donghai'),
    (17, N'Tiến Phát', 'tienphat'), (18, N'Biển Ngọc', 'bienngoc'), (19, N'Ngôi Sao Nhỏ', 'ngoisaonho'), (20, N'Phúc Lâm', 'phuclam'),
    (21, N'Hoa Gạo', 'hoagao'), (22, N'Cỏ May', 'comay'), (23, N'Vầng Trăng', 'vangtrang'), (24, N'Gió Nam', 'gionam'),
    (25, N'Đồi Thông', 'doithong'), (26, N'Hạt Mầm', 'hatmam'), (27, N'Ngọc Lan', 'ngoclan'), (28, N'Thiên Hà', 'thienha'),
    (29, N'Lá Chắn', 'lachan'), (30, N'Tre Xanh', 'trexanh'), (31, N'Cầu Vồng', 'cauvong'), (32, N'Ánh Sao', 'anhsao'),
    (33, N'Phố Hội', 'phohoi'), (34, N'Đỉnh Cao', 'dinhcao'), (35, N'Hải Đăng', 'haidang'), (36, N'Bình An', 'binhan'),
    (37, N'Tân Tiến', 'tantien'), (38, N'Kim Cương', 'kimcuong'), (39, N'Thảo Nguyên', 'thaonguyen'), (40, N'Mai Vàng', 'maivang'),
    (41, N'Sương Mai', 'suongmai'), (42, N'Lục Bình', 'lucbinh'), (43, N'An Nhiên', 'annhien'), (44, N'Hướng Dương', 'huongduong'),
    (45, N'Vân Sơn', 'vanson')
) v (Ord, Brand, Slug);

-- Tỉnh đặt trụ sở công ty (xoay vòng, TP.HCM và Hà Nội nhiều nhất)
SELECT i = CAST(ROW_NUMBER() OVER (ORDER BY v.Ord) AS INT), p.Code AS ProvinceCode
INTO #CoProv
FROM (VALUES (1, 'ho_chi_minh'), (2, 'ha_noi'), (3, 'ho_chi_minh'), (4, 'da_nang'), (5, 'ha_noi'), (6, 'ho_chi_minh'),
             (7, 'hai_phong'), (8, 'ha_noi'), (9, 'ho_chi_minh'), (10, 'can_tho'), (11, 'ha_noi'), (12, 'ho_chi_minh'),
             (13, 'bac_ninh'), (14, 'ha_noi'), (15, 'ho_chi_minh'), (16, 'hue')) v (Ord, Codename)
JOIN dbo.Provinces p ON p.Codename = v.Codename;
DECLARE @CoProvCnt INT = (SELECT COUNT(*) FROM #CoProv);

-- Mẫu tin tuyển dụng. Kỹ năng phân tách bằng ';' và phải trùng tên trong dbo.Skills.
SELECT v.*
INTO #Tpl
FROM (VALUES
    ('dotnet', 'IT', N'Lập trình viên .NET', N'.NET Developer', N'C#;ASP.NET Core;SQL Server;Entity Framework Core', N'Git;REST API;Tiếng Anh',
        N'Phát triển API và tính năng mới cho hệ thống quản trị doanh nghiệp|Viết unit test, tham gia review code|Tối ưu truy vấn SQL Server',
        N'Build APIs and features for our ERP platform|Write unit tests and review code|Tune SQL Server queries', 12000000, 30000000),
    ('java', 'IT', N'Lập trình viên Java', N'Java Developer', N'Java;Spring Boot;MySQL;REST API', N'Git;Docker',
        N'Phát triển dịch vụ thanh toán bằng Spring Boot|Thiết kế cơ sở dữ liệu và API|Phối hợp với QA sửa lỗi',
        N'Develop payment services with Spring Boot|Design databases and APIs|Work with QA to fix defects', 13000000, 32000000),
    ('frontend', 'IT,ECOMMERCE', N'Lập trình viên Front-end (ReactJS)', N'Front-end Developer (ReactJS)', N'JavaScript;TypeScript;React;HTML/CSS', N'Git;Figma',
        N'Xây dựng giao diện web từ thiết kế Figma|Tối ưu hiệu năng và trải nghiệm người dùng|Kết nối API với đội Back-end',
        N'Build web UIs from Figma designs|Improve performance and UX|Integrate APIs with the back-end team', 12000000, 28000000),
    ('mobile', 'IT', N'Lập trình viên Mobile (Flutter)', N'Mobile Developer (Flutter)', N'Flutter;Android;REST API', N'Kotlin;Git',
        N'Phát triển ứng dụng đa nền tảng bằng Flutter|Phát hành ứng dụng lên App Store, Google Play|Theo dõi crash và sửa lỗi',
        N'Build cross-platform apps with Flutter|Ship releases to the stores|Monitor crashes and fix bugs', 12000000, 28000000),
    ('tester', 'IT', N'Kiểm thử phần mềm (Tester)', N'QA/QC Tester', N'Kiểm thử phần mềm;Postman;SQL', N'Jira;Cẩn thận, tỉ mỉ',
        N'Viết test case và kiểm thử chức năng|Kiểm thử API bằng Postman|Báo lỗi và theo dõi trên Jira',
        N'Write test cases and run functional tests|Test APIs with Postman|Report and track bugs in Jira', 9000000, 22000000),
    ('data_analyst', 'IT,ECOMMERCE,FINANCE', N'Chuyên viên Phân tích dữ liệu', N'Data Analyst', N'SQL;Phân tích dữ liệu;Power BI;Microsoft Excel', N'Python;Thống kê',
        N'Xây dựng dashboard theo dõi chỉ số kinh doanh|Truy vấn và làm sạch dữ liệu|Đề xuất cải tiến dựa trên dữ liệu',
        N'Build KPI dashboards|Query and clean data|Recommend improvements from data', 11000000, 25000000),
    ('ai_engineer', 'IT', N'Kỹ sư AI / Machine Learning', N'AI / Machine Learning Engineer', N'Python;Machine Learning;Deep Learning;PyTorch', N'Xử lý ngôn ngữ tự nhiên;Tiếng Anh',
        N'Huấn luyện và đánh giá mô hình học máy|Xây dựng pipeline xử lý dữ liệu|Đưa mô hình vào sản phẩm qua API',
        N'Train and evaluate ML models|Build data pipelines|Serve models through APIs', 18000000, 40000000),
    ('uiux', 'IT,ECOMMERCE', N'Thiết kế UI/UX', N'UI/UX Designer', N'Thiết kế UI/UX;Figma', N'Adobe Photoshop;Sáng tạo',
        N'Thiết kế giao diện web và ứng dụng|Phỏng vấn người dùng, dựng wireframe|Bàn giao thiết kế cho lập trình viên',
        N'Design web and mobile interfaces|Run user interviews and wireframes|Hand off designs to developers', 10000000, 25000000),
    ('digital_marketing', 'MARKETING,ECOMMERCE', N'Chuyên viên Digital Marketing', N'Digital Marketing Executive', N'Digital Marketing;Facebook Ads;Google Ads', N'SEO;Canva',
        N'Lên kế hoạch và chạy quảng cáo đa kênh|Theo dõi chỉ số, tối ưu ngân sách|Báo cáo hiệu quả chiến dịch hằng tuần',
        N'Plan and run multi-channel ads|Track metrics and optimise budget|Report weekly results', 9000000, 20000000),
    ('content', 'MARKETING,EDUCATION', N'Chuyên viên Content Marketing', N'Content Marketing Executive', N'Content Marketing;Viết nội dung;Quản lý mạng xã hội', N'SEO;Canva',
        N'Viết bài cho website, fanpage|Lên ý tưởng video ngắn|Quản lý lịch đăng bài',
        N'Write website and fanpage content|Pitch short-video ideas|Manage the posting calendar', 8000000, 18000000),
    ('ecommerce_ops', 'ECOMMERCE', N'Chuyên viên Vận hành sàn TMĐT', N'E-commerce Operations Executive', N'Thương mại điện tử;Microsoft Excel;Chăm sóc khách hàng', N'Facebook Ads',
        N'Quản lý gian hàng trên các sàn|Lên chương trình khuyến mãi|Theo dõi tồn kho và đơn hàng',
        N'Manage marketplace stores|Plan promotions|Track stock and orders', 8000000, 18000000),
    ('accountant', 'ACCOUNTING,MANUFACTURING,HEALTHCARE', N'Kế toán tổng hợp', N'General Accountant', N'Kế toán tổng hợp;Lập báo cáo tài chính;MISA;Microsoft Excel', N'Kế toán thuế',
        N'Hạch toán nghiệp vụ phát sinh|Lập báo cáo thuế tháng, quý|Đối chiếu công nợ',
        N'Record daily transactions|Prepare tax reports|Reconcile receivables and payables', 9000000, 18000000),
    ('auditor', 'ACCOUNTING', N'Trợ lý Kiểm toán', N'Audit Associate', N'Kiểm toán;Lập báo cáo tài chính;Microsoft Excel', N'IFRS;Tiếng Anh',
        N'Tham gia kiểm toán báo cáo tài chính|Kiểm tra chứng từ, lập giấy tờ làm việc|Hỗ trợ trưởng nhóm kiểm toán',
        N'Take part in financial audits|Check vouchers and prepare working papers|Support the audit senior', 9000000, 20000000),
    ('credit', 'FINANCE', N'Chuyên viên Thẩm định tín dụng', N'Credit Officer', N'Thẩm định tín dụng;Phân tích tài chính;Microsoft Excel', N'Quản lý rủi ro;Giao tiếp',
        N'Thẩm định hồ sơ vay khách hàng cá nhân|Đánh giá khả năng trả nợ|Theo dõi khoản vay sau giải ngân',
        N'Assess personal loan applications|Evaluate repayment capacity|Monitor loans after disbursement', 10000000, 22000000),
    ('import_export', 'LOGISTICS,MANUFACTURING', N'Nhân viên Xuất nhập khẩu', N'Import-Export Executive', N'Xuất nhập khẩu;Khai báo hải quan;Incoterms;Tiếng Anh', N'Đàm phán',
        N'Chuẩn bị bộ chứng từ xuất nhập khẩu|Khai báo hải quan điện tử|Làm việc với hãng tàu, forwarder',
        N'Prepare import-export documents|File customs declarations|Work with shipping lines', 9000000, 20000000),
    ('warehouse', 'LOGISTICS,ECOMMERCE', N'Nhân viên Quản lý kho', N'Warehouse Executive', N'Quản lý kho;Microsoft Excel;Quản lý chuỗi cung ứng', N'SAP',
        N'Quản lý nhập, xuất, tồn kho|Kiểm kê định kỳ|Tối ưu vị trí lưu kho',
        N'Manage inbound, outbound and stock|Run stock counts|Optimise storage locations', 8000000, 16000000),
    ('mech', 'MANUFACTURING', N'Kỹ sư Thiết kế cơ khí', N'Mechanical Design Engineer', N'Thiết kế cơ khí;SolidWorks;AutoCAD;Đọc bản vẽ kỹ thuật', N'Tiếng Nhật',
        N'Thiết kế đồ gá, khuôn mẫu|Lập bản vẽ gia công|Phối hợp sản xuất xử lý lỗi kỹ thuật',
        N'Design jigs and moulds|Prepare machining drawings|Fix technical issues with production', 11000000, 25000000),
    ('receptionist', 'HOSPITALITY', N'Nhân viên Lễ tân', N'Front Office Agent', N'Lễ tân khách sạn;Tiếng Anh;Giao tiếp', N'Tiếng Hàn',
        N'Làm thủ tục nhận và trả phòng|Giải đáp yêu cầu của khách|Phối hợp bộ phận buồng phòng',
        N'Handle check-in and check-out|Answer guest requests|Coordinate with housekeeping', 7000000, 13000000),
    ('teacher', 'EDUCATION', N'Trợ giảng Tiếng Anh', N'English Teaching Assistant', N'Tiếng Anh;Giảng dạy;Giao tiếp', N'Thiết kế bài giảng',
        N'Hỗ trợ giáo viên bản ngữ trên lớp|Chấm bài, theo dõi tiến độ học viên|Liên lạc với phụ huynh',
        N'Assist native teachers in class|Mark homework and track progress|Keep in touch with parents', 7000000, 14000000),
    ('pharma', 'HEALTHCARE', N'Dược sĩ tư vấn', N'Pharmacist Consultant', N'Tư vấn dược;Giao tiếp;Chăm sóc khách hàng', N'Cẩn thận, tỉ mỉ',
        N'Tư vấn sử dụng thuốc cho khách hàng|Quản lý thuốc theo chuẩn GPP|Nhập đơn thuốc trên phần mềm',
        N'Advise customers on medicine use|Manage stock to GPP standards|Enter prescriptions in the system', 8000000, 16000000),
    ('sales', 'FINANCE,LOGISTICS,HOSPITALITY,HEALTHCARE,EDUCATION', N'Nhân viên Kinh doanh', N'Sales Executive', N'Bán hàng;Đàm phán;Giao tiếp', N'Chăm sóc khách hàng;Microsoft Excel',
        N'Tìm kiếm khách hàng mới|Tư vấn, báo giá và chốt hợp đồng|Chăm sóc khách hàng hiện có',
        N'Find new customers|Advise, quote and close deals|Look after existing accounts', 8000000, 20000000)
) v (TplKey, Industries, RoleVi, RoleEn, Req, Pref, DutiesVi, DutiesEn, FtMin, FtMax);

SELECT t.TplKey, IndustryCode = s.value,
       rn = CAST(ROW_NUMBER() OVER (PARTITION BY s.value ORDER BY t.TplKey) AS INT), Cnt = COUNT(*) OVER (PARTITION BY s.value)
INTO #TplInd FROM #Tpl t CROSS APPLY STRING_SPLIT(t.Industries, ',') s;

SELECT x.TplKey, sk.Id AS SkillId, sk.Name AS SkillName, x.IsRequired
INTO #TplSkill
FROM (SELECT t.TplKey, Name = s.value, IsRequired = CAST(1 AS BIT) FROM #Tpl t CROSS APPLY STRING_SPLIT(t.Req, ';') s
      UNION ALL
      SELECT t.TplKey, s.value, CAST(0 AS BIT) FROM #Tpl t CROSS APPLY STRING_SPLIT(t.Pref, ';') s) x
LEFT JOIN dbo.Skills sk ON sk.Name = x.Name;
IF EXISTS (SELECT 1 FROM #TplSkill WHERE SkillId IS NULL)
BEGIN
    DECLARE @BadSkill NVARCHAR(100) = (SELECT TOP 1 TplKey FROM #TplSkill WHERE SkillId IS NULL);
    RAISERROR(N'Mẫu tin "%s" có kỹ năng không có trong dbo.Skills.', 16, 1, @BadSkill);
    ROLLBACK TRANSACTION;
    RETURN;
END;

-- Định hướng nghề của sinh viên: ngành, trường, kỹ năng, dòng giới thiệu, dự án
SELECT v.*
INTO #Tr
FROM (VALUES
    ('dev', 0.36, N'Lập trình viên', '7480201,7480103,7480101,7480104', 'UIT,HCMUT,HCMUS,HUST,PTIT,VNU-UET,FPTU,DUT,TDTU',
        N'C#;ASP.NET Core;Entity Framework Core;SQL Server;Java;Spring Boot;Python;JavaScript;TypeScript;HTML/CSS;React;Flutter;Android;Kotlin;MySQL;REST API;Git;Docker;Lập trình hướng đối tượng;Kiểm thử phần mềm;Postman;Jira;SQL;Tiếng Anh;Làm việc nhóm;Tự học',
        N'Sinh viên năm 4 ngành CNTT, định hướng Back-end|Lập trình viên Front-end tương lai, yêu thích React|Sinh viên Kỹ thuật phần mềm tìm vị trí thực tập .NET',
        N'Website thương mại điện tử (đồ án môn học)|Ứng dụng quản lý thư viện bằng ASP.NET Core|Ứng dụng đặt lịch khám bệnh trên di động|Hệ thống quản lý ký túc xá'),
    ('data', 0.12, N'Phân tích dữ liệu', '7460108,7480107,7480101', 'HCMUS,UIT,HUST,NEU,IU',
        N'Python;SQL;Phân tích dữ liệu;Machine Learning;Deep Learning;PyTorch;Xử lý ngôn ngữ tự nhiên;Thống kê;Power BI;Microsoft Excel;Git;Tiếng Anh;Tư duy phản biện',
        N'Sinh viên Khoa học dữ liệu yêu thích Machine Learning|Data Analyst tương lai, thành thạo SQL và Power BI',
        N'Dự báo doanh số bán lẻ bằng Machine Learning|Dashboard Power BI phân tích tuyển sinh|Phân loại cảm xúc bình luận tiếng Việt'),
    ('design', 0.06, N'Thiết kế', '7210403,7320104', 'HUFLIT,TDTU,FPTU,HUTECH',
        N'Thiết kế UI/UX;Figma;Adobe Photoshop;Canva;HTML/CSS;Sáng tạo;Giao tiếp;Tiếng Anh',
        N'Designer trẻ yêu thích UI/UX tối giản|Sinh viên Thiết kế đồ họa, mạnh về nhận diện thương hiệu',
        N'Thiết kế lại ứng dụng đặt đồ ăn (case study UX)|Bộ nhận diện thương hiệu cho quán cà phê'),
    ('marketing', 0.14, N'Marketing', '7340115,7340101,7320108,7340122', 'UEH,NEU,FTU,TMU,UEL,DUE',
        N'Digital Marketing;SEO;Google Ads;Facebook Ads;Content Marketing;Viết nội dung;Quản lý mạng xã hội;Thương mại điện tử;Canva;Microsoft Excel;Chăm sóc khách hàng;Giao tiếp;Sáng tạo;Tiếng Anh',
        N'Sinh viên Marketing năng động, yêu thích Digital|Content creator, viết bài chuẩn SEO',
        N'Chiến dịch truyền thông cho sản phẩm khởi nghiệp|Quản lý fanpage CLB 20.000 lượt theo dõi'),
    ('finance', 0.14, N'Kế toán - Tài chính', '7340201,7340301,7340302', 'NEU,AOF,BAV,UEH,FTU,CTU',
        N'Kế toán tổng hợp;Kế toán thuế;Kiểm toán;Lập báo cáo tài chính;Phân tích tài chính;Thẩm định tín dụng;Quản lý rủi ro;IFRS;Microsoft Excel;MISA;Power BI;Cẩn thận, tỉ mỉ;Tiếng Anh;Giao tiếp',
        N'Sinh viên Kế toán, thành thạo MISA và Excel|Sinh viên Tài chính - Ngân hàng định hướng tín dụng',
        N'Phân tích báo cáo tài chính doanh nghiệp niêm yết|Mô hình định giá cổ phiếu ngành bán lẻ'),
    ('logistics', 0.08, N'Xuất nhập khẩu', '7510605,7340120', 'FTU,VMU,UEH,IU',
        N'Xuất nhập khẩu;Khai báo hải quan;Quản lý kho;Quản lý chuỗi cung ứng;Incoterms;Microsoft Excel;SAP;Đàm phán;Bán hàng;Tiếng Anh;Giao tiếp',
        N'Sinh viên Logistics, nắm vững Incoterms 2020|Sinh viên Kinh doanh quốc tế định hướng xuất nhập khẩu',
        N'Tối ưu tuyến giao hàng chặng cuối|Mô phỏng quy trình khai báo hải quan điện tử'),
    ('engineering', 0.04, N'Kỹ sư cơ khí', '7520103,7520216', 'HUST,HCMUT,DUT,HCMUTE',
        N'AutoCAD;SolidWorks;Thiết kế cơ khí;Đọc bản vẽ kỹ thuật;Lập trình PLC;Microsoft Excel;Tiếng Nhật;Làm việc nhóm',
        N'Sinh viên Cơ khí, thành thạo SolidWorks',
        N'Thiết kế băng tải phân loại sản phẩm|Robot dò line (đồ án)'),
    ('service', 0.12, N'Dịch vụ khách hàng', '7810201,7220201,7140231,7720201', 'HANU,VNU-ULIS,HUFLIT,DUE,HMU',
        N'Lễ tân khách sạn;Tiếng Anh;Tiếng Hàn;Giảng dạy;Thiết kế bài giảng;Tư vấn dược;Chăm sóc khách hàng;Giao tiếp;Bán hàng;Đàm phán;Microsoft PowerPoint',
        N'Sinh viên Ngôn ngữ Anh, IELTS 7.5|Sinh viên Quản trị khách sạn, giao tiếp tốt',
        N'Giáo án tiếng Anh cho trẻ em|Kế hoạch kinh doanh homestay')
) v (TrackKey, Weight, Label, Majors, Unis, Skills, Headlines, Projects);

SELECT TrackKey, CumTo = SUM(Weight) OVER (ORDER BY TrackKey ROWS UNBOUNDED PRECEDING) INTO #TrCum FROM #Tr;
DECLARE @TrTotal FLOAT = (SELECT MAX(CumTo) FROM #TrCum);

-- Bảng "danh sách" của từng định hướng: Kind = MAJ, UNI, HEAD, PROJ
SELECT x.TrackKey, x.Kind, Value = s.value,
       i = CAST(ROW_NUMBER() OVER (PARTITION BY x.TrackKey, x.Kind ORDER BY s.value) AS INT),
       Cnt = COUNT(*) OVER (PARTITION BY x.TrackKey, x.Kind)
INTO #TrList
FROM (SELECT TrackKey, 'MAJ' AS Kind, CAST(Majors AS NVARCHAR(MAX)) AS List, ',' AS Sep FROM #Tr
      UNION ALL SELECT TrackKey, 'UNI', Unis, ',' FROM #Tr
      UNION ALL SELECT TrackKey, 'HEAD', Headlines, '|' FROM #Tr
      UNION ALL SELECT TrackKey, 'PROJ', Projects, '|' FROM #Tr) x
CROSS APPLY STRING_SPLIT(x.List, x.Sep) s;

SELECT t.TrackKey, sk.Id AS SkillId, sk.Name
INTO #TrSkill
FROM #Tr t CROSS APPLY STRING_SPLIT(t.Skills, ';') s
JOIN dbo.Skills sk ON sk.Name = s.value;

-- Tag của từng mẫu tin tuyển dụng (TplKey) và từng định hướng nghề của sinh viên (TrackKey).
-- CV mang tag theo định hướng; tin mang tag theo mẫu. Ứng tuyển chỉ hợp lệ khi có ít nhất một tag trùng.
SELECT v.TplKey, tg.Id AS TagId
INTO #TplTag
FROM (VALUES ('dotnet', 'LAP_TRINH'), ('java', 'LAP_TRINH'), ('frontend', 'LAP_TRINH'), ('mobile', 'LAP_TRINH'),
             ('tester', 'KIEM_THU'), ('tester', 'LAP_TRINH'),
             ('data_analyst', 'DU_LIEU_AI'), ('ai_engineer', 'DU_LIEU_AI'), ('ai_engineer', 'LAP_TRINH'),
             ('uiux', 'THIET_KE'),
             ('digital_marketing', 'MARKETING'), ('content', 'MARKETING'), ('ecommerce_ops', 'TMDT'),
             ('accountant', 'KE_TOAN'), ('auditor', 'KE_TOAN'), ('credit', 'TAI_CHINH'),
             ('import_export', 'LOGISTICS'), ('warehouse', 'LOGISTICS'), ('mech', 'CO_KHI'),
             ('receptionist', 'KHACH_SAN'), ('teacher', 'GIAO_DUC'), ('pharma', 'Y_DUOC'), ('sales', 'KINH_DOANH')) v (TplKey, TagCode)
JOIN dbo.RecruitmentTags tg ON tg.Code = v.TagCode;

SELECT v.TrackKey, tg.Id AS TagId
INTO #TrTag
FROM (VALUES ('dev', 'LAP_TRINH'), ('dev', 'KIEM_THU'),
             ('data', 'DU_LIEU_AI'), ('data', 'LAP_TRINH'),
             ('design', 'THIET_KE'),
             ('marketing', 'MARKETING'), ('marketing', 'TMDT'), ('marketing', 'KINH_DOANH'),
             ('finance', 'KE_TOAN'), ('finance', 'TAI_CHINH'),
             ('logistics', 'LOGISTICS'),
             ('engineering', 'CO_KHI'),
             ('service', 'KHACH_SAN'), ('service', 'GIAO_DUC'), ('service', 'Y_DUOC'), ('service', 'KINH_DOANH')) v (TrackKey, TagCode)
JOIN dbo.RecruitmentTags tg ON tg.Code = v.TagCode;

SELECT i = CAST(ROW_NUMBER() OVER (ORDER BY v.Ord) AS INT), v.Vi, v.En
INTO #Benefit
FROM (VALUES (1, N'Lương tháng 13 và thưởng theo hiệu quả', N'13th-month salary and performance bonus'),
             (2, N'Bảo hiểm sức khỏe cao cấp', N'Premium health insurance'),
             (3, N'Làm việc từ thứ 2 đến thứ 6', N'Monday to Friday'),
             (4, N'Có người hướng dẫn riêng', N'One-to-one mentoring'),
             (5, N'Du lịch công ty hằng năm', N'Annual company trip'),
             (6, N'Hỗ trợ chi phí thi chứng chỉ', N'Certification fee support'),
             (7, N'Cơ hội thành nhân viên chính thức', N'Chance of a full-time offer'),
             (8, N'Phụ cấp ăn trưa và gửi xe', N'Lunch and parking allowance'),
             (9, N'Được cấp laptop làm việc', N'Company laptop'),
             (10, N'Lộ trình thăng tiến rõ ràng', N'Clear career path')) v (Ord, Vi, En);

/* ---------------------------------------------------------------------
   3.2 Công ty, nhà tuyển dụng, tài khoản
   45 công ty: 1-40 đã duyệt, 41-43 chờ duyệt, 44 bị từ chối, 45 bị đình chỉ.
   50 nhà tuyển dụng: 1-45 chủ công ty, 46-48 thành viên, 49 đang xin gia nhập, 50 đã rời công ty.
   --------------------------------------------------------------------- */

-- Chia 45 công ty theo lĩnh vực, xen kẽ lĩnh vực (công ty 1 là IT)
SELECT Ord = CAST(ROW_NUMBER() OVER (ORDER BY x.n, ii.IndOrd) AS INT), ii.IndustryCode, ii.TypeVi, ii.TypeEn, ii.ShortSuffix, ii.About
INTO #CoInd
FROM #IndInfo ii JOIN #N x ON x.n <= ii.CompanyCount;

SELECT c.Ord, b.Brand, b.Slug, c.IndustryCode, ind.Id AS IndustryId,
    NameVi = CONCAT(N'Công ty ', IIF(sz.Size >= 3, N'Cổ phần ', N'TNHH '), c.TypeVi, N' ', b.Brand),
    NameEn = CONCAT(b.Slug, N' ', c.TypeEn, IIF(sz.Size >= 3, N' JSC', N' Co., Ltd.')),
    ShortName = CONCAT(b.Brand, N' ', c.ShortSuffix),
    sz.Size,
    ProvinceCode = pv.ProvinceCode,
    Description = CONCAT(b.Brand, N' ', c.About, N'. Môi trường trẻ, có chương trình thực tập sinh hằng năm.'),
    VerStatus = CAST(CASE WHEN c.Ord BETWEEN 41 AND 43 THEN 0 WHEN c.Ord = 44 THEN 2 WHEN c.Ord = 45 THEN 3 ELSE 1 END AS TINYINT),
    CreatedAt = CAST(CASE WHEN c.Ord BETWEEN 41 AND 43 THEN DATEADD(MINUTE, -(2880 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'coc', c.Ord)) * 11520) AS INT)), @Now)
                          WHEN c.Ord = 44 THEN DATEADD(DAY, -40, @Now)
                          ELSE DATEADD(DAY, -(300 - 2 * c.Ord), @Now) END AS DATETIME2(0)),
    Id = CAST(NULL AS UNIQUEIDENTIFIER), WardCode = CAST(NULL AS INT), Street = CAST(NULL AS NVARCHAR(255))
INTO #Co
FROM #CoInd c
JOIN #Brand b ON b.i = c.Ord
JOIN dbo.Industries ind ON ind.Code = c.IndustryCode
CROSS APPLY (SELECT Size = CAST(IIF(c.Ord = 1, 4, 1 + FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'cosz', c.Ord)) * 4)) AS TINYINT)) sz
JOIN #CoProv pv ON pv.i = (c.Ord - 1) % @CoProvCnt + 1;

UPDATE c SET
    Id = dbo.SeedDemo_Uuid(c.CreatedAt, CONCAT(N'company', c.Ord)),
    WardCode = (SELECT w.Code FROM #W w WHERE w.ProvinceCode = c.ProvinceCode
                AND w.rn = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'cow', c.Ord)) * w.Cnt) AS INT)),
    Street = CONCAT(N'Số ', 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'con', c.Ord)) * 300) AS INT), N' đường ',
                (SELECT s.Name FROM #Street s WHERE s.i = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'cos', c.Ord)) * 20) AS INT)))
FROM #Co c;

-- Nhà tuyển dụng và vị trí trong công ty
SELECT e.Ord, e.CompanyOrd, e.IsOwner, e.JoinStatus,
    RequestedAt = CAST(CASE WHEN e.IsOwner = 1 THEN c.CreatedAt
                            WHEN e.JoinStatus = 0 THEN DATEADD(MINUTE, -(1440 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'erq', e.Ord)) * 2880) AS INT)), @Now)
                            ELSE DATEADD(DAY, 10 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'erq', e.Ord)) * 30) AS INT), c.CreatedAt) END AS DATETIME2(0))
INTO #E0
FROM (SELECT x.n AS Ord, x.n AS CompanyOrd, CAST(1 AS BIT) AS IsOwner, CAST(1 AS TINYINT) AS JoinStatus FROM #N x WHERE x.n <= 45
      UNION ALL
      SELECT v.Ord, v.CompanyOrd, 0, v.JoinStatus FROM (VALUES (46, 1, 1), (47, 1, 1), (48, 2, 1), (49, 1, 0), (50, 3, 3)) v (Ord, CompanyOrd, JoinStatus)) e
JOIN #Co c ON c.Ord = e.CompanyOrd;

SELECT e.*,
    StartedAt = CASE WHEN e.JoinStatus = 0 THEN NULL WHEN e.IsOwner = 1 THEN e.RequestedAt ELSE DATEADD(DAY, 1, e.RequestedAt) END,
    EndedAt = CASE WHEN e.JoinStatus = 3 THEN DATEADD(DAY, -30, @Now) END,
    UserCreatedAt = DATEADD(HOUR, -1, e.RequestedAt),
    Email = IIF(e.Ord = 1, N'employer@example.com', CONCAT(N'employer', RIGHT(CONCAT('0', e.Ord), 2), N'@example.com')),
    Gender = IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'eg', e.Ord)) < 0.5, 1, 2)
INTO #E
FROM #E0 e;

SELECT s.n AS Ord,
    CreatedAt = CAST(IIF(s.n = 1, DATEADD(DAY, -170, @Now),
                DATEADD(MINUTE, -(1440 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sc', s.n)) * 250560) AS INT)), @Now)) AS DATETIME2(0)),
    Email = IIF(s.n = 1, N'student@example.com', CONCAT(N'student', RIGHT(CONCAT('0', s.n), 2), N'@example.com')),
    Gender = IIF(s.n = 1, 1, IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sg', s.n)) < 0.5, 1, 2))
INTO #S0
FROM #N s WHERE s.n <= 50;

-- Họ tên cho nhà tuyển dụng (E) và sinh viên (S)
SELECT p.Kind, p.Ord, p.Gender,
    Family = (SELECT f.Name FROM #Fam f WHERE f.i = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(p.Kind, p.Ord, N'fam')) * @FamCnt) AS INT)),
    Middle = (SELECT m.Name FROM #Nm m JOIN #NmCnt k ON k.Kind = m.Kind WHERE m.Kind = IIF(p.Gender = 1, 'MM', 'FM')
              AND m.i = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(p.Kind, p.Ord, N'mid')) * k.Cnt) AS INT)),
    Given = (SELECT m.Name FROM #Nm m JOIN #NmCnt k ON k.Kind = m.Kind WHERE m.Kind = IIF(p.Gender = 1, 'MG', 'FG')
              AND m.i = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(p.Kind, p.Ord, N'giv')) * k.Cnt) AS INT))
INTO #Person
FROM (SELECT 'E' AS Kind, Ord, Gender FROM #E UNION ALL SELECT 'S', Ord, Gender FROM #S0) p;
UPDATE #Person SET Family = N'Trần', Middle = N'Thu', Given = N'Hà' WHERE Kind = 'E' AND Ord = 1;
UPDATE #Person SET Family = N'Nguyễn', Middle = N'Minh', Given = N'An' WHERE Kind = 'S' AND Ord = 1;

-- Tất cả tài khoản: 2 admin + 50 nhà tuyển dụng + 50 sinh viên
SELECT u.Kind, u.Ord, u.Email, u.RoleId, u.CreatedAt, u.AccountStatus,
       UserId = dbo.SeedDemo_Uuid(u.CreatedAt, CONCAT(N'user', u.Kind, u.Ord))
INTO #U
FROM (SELECT 'A' AS Kind, x.n AS Ord, IIF(x.n = 1, N'admin@example.com', N'admin2@example.com') AS Email, @RoleAdmin AS RoleId,
             CAST(DATEADD(DAY, -320, @Now) AS DATETIME2(0)) AS CreatedAt, CAST(1 AS TINYINT) AS AccountStatus
      FROM #N x WHERE x.n <= 2
      UNION ALL
      SELECT 'E', Ord, Email, @RoleEmployer, UserCreatedAt, 1 FROM #E
      UNION ALL
      SELECT 'S', Ord, Email, @RoleStudent, CreatedAt, CAST(IIF(Ord = 50, 2, 1) AS TINYINT) FROM #S0) u;  -- sinh viên 50 bị đình chỉ

DECLARE @Admin1 UNIQUEIDENTIFIER = (SELECT UserId FROM #U WHERE Kind = 'A' AND Ord = 1);
DECLARE @Admin2 UNIQUEIDENTIFIER = (SELECT UserId FROM #U WHERE Kind = 'A' AND Ord = 2);

INSERT INTO dbo.Users (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp,
    ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount, AccountStatus, CreatedAt)
SELECT u.UserId, u.Email, UPPER(u.Email), u.Email, UPPER(u.Email), 1, @PasswordHash,
    UPPER(REPLACE(CONVERT(VARCHAR(36), dbo.SeedDemo_Uuid(u.CreatedAt, CONCAT(N'stamp', u.Kind, u.Ord))), '-', '')),
    LOWER(CONVERT(VARCHAR(36), dbo.SeedDemo_Uuid(u.CreatedAt, CONCAT(N'concurrency', u.Kind, u.Ord)))),
    0, 0, 1, 0, u.AccountStatus, u.CreatedAt
FROM #U u;

INSERT INTO dbo.UserRoles (UserId, RoleId) SELECT UserId, RoleId FROM #U;

-- Hồ sơ nhà tuyển dụng
SELECT e.*, u.UserId, p.Family, p.Given, FullName = CONCAT(p.Family, N' ', p.Middle, N' ', p.Given),
       ProfileId = dbo.SeedDemo_Uuid(e.UserCreatedAt, CONCAT(N'employer', e.Ord))
INTO #Emp
FROM #E e
JOIN #U u ON u.Kind = 'E' AND u.Ord = e.Ord
JOIN #Person p ON p.Kind = 'E' AND p.Ord = e.Ord;

INSERT INTO dbo.EmployerProfiles (Id, UserId, FullName, JobTitle, PhoneNumber, CreatedAt)
SELECT e.ProfileId, e.UserId, e.FullName,
    CASE WHEN e.IsOwner = 1 THEN IIF(e.Ord % 3 = 0, N'Giám đốc', N'Trưởng phòng Nhân sự') ELSE IIF(e.Ord % 2 = 0, N'Chuyên viên Tuyển dụng', N'Team Leader') END,
    CONCAT('+8490001', RIGHT(CONCAT('0000', e.Ord), 4)), e.UserCreatedAt
FROM #Emp e;

INSERT INTO dbo.Companies (Id, NameVi, NameEn, ShortName, TaxIdentificationNumber, IndustryId, CompanySize, Email, PhoneNumber, Website,
    Description, ProvinceCode, WardCode, StreetAddress, VerificationStatus, CreatedByUserId, CreatedAt, UpdatedAt)
SELECT c.Id, c.NameVi, c.NameEn, c.ShortName,
    CONCAT('99', RIGHT(CONCAT('00000000', c.Ord), 8)),                      -- mã số thuế giả (đầu 99)
    c.IndustryId, c.Size, CONCAT('hr@', c.Slug, '.example.com'), CONCAT('+8490000', RIGHT(CONCAT('0000', c.Ord), 4)),
    CONCAT('https://', c.Slug, '.example.com'), c.Description, c.ProvinceCode, c.WardCode, c.Street, c.VerStatus,
    e.UserId, c.CreatedAt, IIF(c.VerStatus = 0, NULL, DATEADD(DAY, 1, c.CreatedAt))
FROM #Co c JOIN #Emp e ON e.CompanyOrd = c.Ord AND e.IsOwner = 1;

-- Lịch sử duyệt công ty: dòng "gửi duyệt" + dòng quyết định của admin
INSERT INTO dbo.CompanyVerifications (Id, CompanyId, Decision, Reason, DocumentUrl, SubmittedAt, ReviewedByUserId, ReviewedAt)
SELECT dbo.SeedDemo_Uuid(v.SubmittedAt, CONCAT(N'verify', c.Ord, N'.', v.Decision)), c.Id, v.Decision, v.Reason,
       v.DocumentUrl, v.SubmittedAt, v.ReviewedBy, v.ReviewedAt
FROM #Co c
CROSS APPLY (
    SELECT CAST(0 AS TINYINT) AS Decision, CAST(NULL AS NVARCHAR(1000)) AS Reason,
           CONCAT('company-docs/', c.Slug, '/giay-phep-kinh-doanh.pdf') AS DocumentUrl, c.CreatedAt AS SubmittedAt,
           CAST(NULL AS UNIQUEIDENTIFIER) AS ReviewedBy, CAST(NULL AS DATETIME2(0)) AS ReviewedAt
    UNION ALL
    SELECT 1, NULL, NULL, c.CreatedAt, IIF(c.Ord % 2 = 0, @Admin2, @Admin1), DATEADD(DAY, 1, c.CreatedAt) WHERE c.VerStatus IN (1, 3)
    UNION ALL
    SELECT 2, N'Giấy phép kinh doanh tải lên bị mờ, không đọc được mã số thuế.', NULL, c.CreatedAt, @Admin1, DATEADD(DAY, 1, c.CreatedAt) WHERE c.VerStatus = 2
    UNION ALL
    SELECT 3, N'Nhiều sinh viên phản ánh công ty thu phí đào tạo trước khi nhận việc; tạm đình chỉ để xác minh.', NULL, @SuspendAt, @Admin1, @SuspendAt WHERE c.VerStatus = 3
) v;

INSERT INTO dbo.CompanyRecruiters (Id, CompanyId, EmployerProfileId, IsOwner, JoinStatus, RequestedAt, ApprovedByEmployerProfileId, StartedAt, EndedAt)
SELECT dbo.SeedDemo_Uuid(e.RequestedAt, CONCAT(N'recruiter', e.Ord)), c.Id, e.ProfileId, e.IsOwner, e.JoinStatus, e.RequestedAt,
       IIF(e.IsOwner = 0 AND e.JoinStatus IN (1, 3), o.ProfileId, NULL), e.StartedAt, e.EndedAt
FROM #Emp e
JOIN #Co c ON c.Ord = e.CompanyOrd
JOIN #Emp o ON o.CompanyOrd = e.CompanyOrd AND o.IsOwner = 1;

/* ---------------------------------------------------------------------
   3.3 Tin tuyển dụng: 50 tin
   30 Published, 6 Closed, 4 Expired, 4 PendingReview, 3 Draft, 3 Rejected.
   Công ty 1 (employer@example.com) có tin ở mọi trạng thái.
   --------------------------------------------------------------------- */

SELECT x.n,
    Status = CAST(CASE WHEN x.n <= 30 THEN 2 WHEN x.n <= 36 THEN 4 WHEN x.n <= 40 THEN 5 WHEN x.n <= 44 THEN 1 WHEN x.n <= 47 THEN 0 ELSE 3 END AS TINYINT),
    ForcedCompany = CASE WHEN x.n <= 6 OR x.n IN (31, 37, 41, 45, 48) THEN 1 WHEN x.n = 36 THEN 45 WHEN x.n = 46 THEN 41 WHEN x.n = 47 THEN 42 END
INTO #P0 FROM #N x WHERE x.n <= 50;

SELECT Ord, CumTo = SUM(W) OVER (ORDER BY Ord ROWS UNBOUNDED PRECEDING)
INTO #CoW FROM (SELECT Ord, W = CAST(IIF(Ord = 1, 3, 1) AS FLOAT) FROM #Co WHERE VerStatus = 1) x;
DECLARE @CoWTotal FLOAT = (SELECT MAX(CumTo) FROM #CoW);

SELECT p.n, p.Status, c.Ord AS CompanyOrd, c.Id AS CompanyId, c.IndustryCode, c.IndustryId, c.ProvinceCode AS CoProvince,
       c.ShortName, c.Description AS CoDescription, c.CreatedAt AS CoCreatedAt, c.Street AS CoStreet
INTO #P1
FROM #P0 p
CROSS APPLY (SELECT CompanyOrd = COALESCE(p.ForcedCompany,
    (SELECT TOP 1 w.Ord FROM #CoW w WHERE w.CumTo > dbo.SeedDemo_Rand(@Seed, CONCAT(N'pco', p.n)) * @CoWTotal ORDER BY w.CumTo))) a
JOIN #Co c ON c.Ord = a.CompanyOrd;

SELECT p.*, t.TplKey, t.RoleVi, t.RoleEn, t.DutiesVi, t.DutiesEn, jt.JobType, lv.Lv,
    TitleVi = CASE jt.JobType WHEN 1 THEN CONCAT(N'Thực tập sinh ', t.RoleVi) WHEN 3 THEN CONCAT(t.RoleVi, N' (bán thời gian)')
              ELSE CONCAT(t.RoleVi, CASE lv.Lv WHEN 2 THEN N' (Fresher)' WHEN 3 THEN N' (Junior)' ELSE N' (Middle)' END) END,
    TitleEn = CASE jt.JobType WHEN 1 THEN CONCAT(t.RoleEn, N' Intern') WHEN 3 THEN CONCAT(N'Part-time ', t.RoleEn)
              ELSE CONCAT(CASE lv.Lv WHEN 2 THEN N'Fresher ' WHEN 3 THEN N'Junior ' ELSE N'Middle ' END, t.RoleEn) END,
    WorkMode = CAST(CASE WHEN r.rWm < 0.6 THEN 1 WHEN r.rWm < 0.9 THEN 3 ELSE 2 END AS TINYINT),
    IsNegotiable = CAST(IIF(r.rNeg < 0.12, 1, 0) AS BIT),
    SalaryMin = CAST(CASE WHEN r.rNeg < 0.12 THEN NULL
                     WHEN jt.JobType = 1 THEN 3000000 + FLOOR(r.rSal1 * 7) * 500000
                     WHEN jt.JobType = 3 THEN 25000 + FLOOR(r.rSal1 * 5) * 5000
                     ELSE ROUND((t.FtMin + (t.FtMax - t.FtMin) * CASE lv.Lv WHEN 2 THEN 0.0 WHEN 3 THEN 0.3 ELSE 0.6 END) / 500000.0, 0) * 500000 END AS DECIMAL(18, 2)),
    SalaryMax = CAST(CASE WHEN r.rNeg < 0.12 THEN NULL
                     WHEN jt.JobType = 1 THEN 3000000 + FLOOR(r.rSal1 * 7) * 500000 + (2 + FLOOR(r.rSal2 * 5)) * 500000
                     WHEN jt.JobType = 3 THEN 35000 + FLOOR(r.rSal1 * 5) * 5000
                     ELSE ROUND((t.FtMin + (t.FtMax - t.FtMin) * CASE lv.Lv WHEN 2 THEN 0.4 WHEN 3 THEN 0.7 ELSE 1.0 END) / 500000.0, 0) * 500000 END AS DECIMAL(18, 2)),
    SalaryPeriod = CAST(CASE WHEN r.rNeg < 0.12 THEN NULL WHEN jt.JobType = 3 THEN 2 ELSE 1 END AS TINYINT),
    Headcount = CAST(IIF(jt.JobType = 1, 2 + FLOOR(r.rHc * 4), 1 + FLOOR(r.rHc * 3)) AS SMALLINT),
    DurationMonths = CAST(CASE jt.JobType WHEN 1 THEN 2 + FLOOR(r.rHc * 5) WHEN 2 THEN 2 END AS TINYINT),
    ProvinceCode = pv.ProvinceCode,
    WardCode = (SELECT w.Code FROM #W w WHERE w.ProvinceCode = pv.ProvinceCode AND w.rn = 1 + CAST(FLOOR(r.rWard * w.Cnt) AS INT)),
    StreetAddress = IIF(pv.ProvinceCode = p.CoProvince, p.CoStreet,
                    CONCAT(N'Số ', 1 + CAST(FLOOR(r.rWard * 200) AS INT), N' đường ', (SELECT s.Name FROM #Street s WHERE s.i = 1 + CAST(FLOOR(r.rSal2 * 20) AS INT)))),
    d1.PublishedAt, d2.CreatedAt, d2.ClosedAt, d3.Deadline,
    ClosedReason = CAST(CASE p.Status WHEN 4 THEN IIF(p.CompanyOrd = 45, 3, 1) WHEN 5 THEN 2 END AS TINYINT),
    ViewCount = CASE WHEN p.Status = 2 THEN 50 + CAST(FLOOR(r.rView * 1450) AS INT) WHEN p.Status IN (4, 5) THEN 200 + CAST(FLOOR(r.rView * 2300) AS INT) ELSE 0 END,
    HasEnglish = CAST(IIF(p.CompanyOrd = 1 AND p.Status = 2, 1, 0) AS BIT),
    BenefitStart = 1 + CAST(FLOOR(r.rView * 10) AS INT),
    Id = CAST(NULL AS UNIQUEIDENTIFIER), CreatorOrd = CAST(NULL AS INT)
INTO #P
FROM #P1 p
CROSS APPLY (SELECT
    rTpl = dbo.SeedDemo_Rand(@Seed, CONCAT(N'ptpl', p.n)), rJt = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pjt', p.n)),
    rLv = dbo.SeedDemo_Rand(@Seed, CONCAT(N'plv', p.n)), rWm = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pwm', p.n)),
    rNeg = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pneg', p.n)), rSal1 = dbo.SeedDemo_Rand(@Seed, CONCAT(N'ps1', p.n)),
    rSal2 = dbo.SeedDemo_Rand(@Seed, CONCAT(N'ps2', p.n)), rHc = dbo.SeedDemo_Rand(@Seed, CONCAT(N'phc', p.n)),
    rProv = dbo.SeedDemo_Rand(@Seed, CONCAT(N'ppv', p.n)), rWard = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pwd', p.n)),
    rT1 = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pt1', p.n)), rT2 = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pt2', p.n)),
    rT3 = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pt3', p.n)), rView = dbo.SeedDemo_Rand(@Seed, CONCAT(N'pvw', p.n))) r
CROSS APPLY (SELECT TplKey = (SELECT ti.TplKey FROM #TplInd ti WHERE ti.IndustryCode = p.IndustryCode AND ti.rn = 1 + CAST(FLOOR(r.rTpl * ti.Cnt) AS INT))) tk
JOIN #Tpl t ON t.TplKey = tk.TplKey
CROSS APPLY (SELECT JobType = CAST(CASE WHEN r.rJt < 0.5 THEN 1 WHEN r.rJt < 0.85 THEN 2 ELSE 3 END AS TINYINT)) jt
CROSS APPLY (SELECT Lv = CAST(CASE jt.JobType WHEN 1 THEN 1 WHEN 3 THEN IIF(r.rLv < 0.6, 1, 2)
                    ELSE CASE WHEN r.rLv < 0.5 THEN 2 WHEN r.rLv < 0.85 THEN 3 ELSE 4 END END AS TINYINT)) lv
CROSS APPLY (SELECT ProvinceCode = CASE WHEN r.rProv < 0.8 THEN p.CoProvince WHEN r.rProv < 0.9 THEN @HN ELSE @HCM END) pv
CROSS APPLY (SELECT PublishedAt = CAST(CASE p.Status
        WHEN 2 THEN DATEADD(MINUTE, -(1440 + CAST(FLOOR(r.rT1 * 84960) AS INT)), @Now)                    -- 1-60 ngày trước
        WHEN 4 THEN IIF(p.CompanyOrd = 45, DATEADD(MINUTE, -(28800 + CAST(FLOOR(r.rT1 * 57600) AS INT)), @SuspendAt),
                        DATEADD(MINUTE, -(86400 + CAST(FLOOR(r.rT1 * 158400) AS INT)), @Now))           -- 60-170 ngày trước
        WHEN 5 THEN DATEADD(MINUTE, -(129600 + CAST(FLOOR(r.rT1 * 115200) AS INT)), @Now) END AS DATETIME2(0))) d1  -- 90-170 ngày trước
CROSS APPLY (SELECT
    CreatedAt = CAST(CASE WHEN d1.PublishedAt IS NOT NULL THEN DATEADD(MINUTE, -(1440 + CAST(FLOOR(r.rT2 * 2880) AS INT)), d1.PublishedAt)
                     WHEN p.Status = 1 THEN DATEADD(MINUTE, -(360 + CAST(FLOOR(r.rT2 * 6840) AS INT)), @Now)
                     WHEN p.Status = 3 THEN DATEADD(MINUTE, -(7200 + CAST(FLOOR(r.rT2 * 50400) AS INT)), @Now)
                     ELSE DATEADD(MINUTE, -CAST(FLOOR(r.rT2 * IIF(DATEDIFF(MINUTE, p.CoCreatedAt, @Now) < 28800, DATEDIFF(MINUTE, p.CoCreatedAt, @Now), 28800)) AS INT), @Now) END AS DATETIME2(0)),
    ClosedAt = CAST(CASE p.Status WHEN 4 THEN IIF(p.CompanyOrd = 45, @SuspendAt, DATEADD(MINUTE, 28800 + CAST(FLOOR(r.rT3 * 43200) AS INT), d1.PublishedAt)) END AS DATETIME2(0))) d2
CROSS APPLY (SELECT Deadline = CASE
        WHEN p.Status = 5 THEN DATEADD(DAY, 30 + CAST(FLOOR(r.rT3 * 15) AS INT), CAST(DATEADD(HOUR, 7, d1.PublishedAt) AS DATE))
        WHEN p.Status = 4 THEN DATEADD(DAY, 5 + CAST(FLOOR(r.rT3 * 15) AS INT), CAST(DATEADD(HOUR, 7, d2.ClosedAt) AS DATE))
        ELSE DATEADD(DAY, 7 + CAST(FLOOR(r.rT3 * 54) AS INT), @Today) END) d3;

-- Tin hết hạn: tự đóng lúc 17:00 UTC ngày hết hạn (= 00:00 giờ Việt Nam ngày hôm sau)
UPDATE #P SET ClosedAt = DATEADD(HOUR, 17, CAST(Deadline AS DATETIME2(0))) WHERE Status = 5;

UPDATE p SET
    Id = dbo.SeedDemo_Uuid(p.CreatedAt, CONCAT(N'posting', p.n)),
    CreatorOrd = (SELECT TOP 1 e.Ord FROM #Emp e
                  WHERE e.CompanyOrd = p.CompanyOrd AND e.JoinStatus IN (1, 3) AND e.StartedAt <= p.CreatedAt AND (e.EndedAt IS NULL OR e.EndedAt > p.CreatedAt)
                  ORDER BY dbo.SeedDemo_Rand(@Seed, CONCAT(N'pcr', p.n, N'.', e.Ord)))
FROM #P p;

INSERT INTO dbo.JobPostings (Id, CompanyId, CreatedByEmployerProfileId, IndustryId, JobType, WorkMode, ExperienceLevel, SalaryMin, SalaryMax,
    SalaryPeriod, IsSalaryNegotiable, Headcount, DurationMonths, ProvinceCode, WardCode, StreetAddress, ApplicationDeadline, Status,
    PublishedAt, ClosedAt, ClosedReason, ViewCount, CreatedAt, UpdatedAt)
SELECT p.Id, p.CompanyId, e.ProfileId, p.IndustryId, p.JobType, p.WorkMode, p.Lv, p.SalaryMin, p.SalaryMax, p.SalaryPeriod, p.IsNegotiable,
    p.Headcount, p.DurationMonths, p.ProvinceCode, p.WardCode, p.StreetAddress, p.Deadline, p.Status, p.PublishedAt, p.ClosedAt,
    p.ClosedReason, p.ViewCount, p.CreatedAt, COALESCE(p.ClosedAt, p.PublishedAt)
FROM #P p JOIN #Emp e ON e.Ord = p.CreatorOrd;

INSERT INTO dbo.JobPostingTranslations (JobPostingId, LanguageCode, Title, Description, Requirements, Benefits)
SELECT p.Id, 'vi', p.TitleVi,
    CONCAT(p.ShortName, N' tuyển ', p.TitleVi, N' làm việc tại ', pr.Name, N'.', CHAR(10), CHAR(10), N'Công việc chính:', CHAR(10),
           N'- ', REPLACE(p.DutiesVi, N'|', CONCAT(CHAR(10), N'- ')), CHAR(10), CHAR(10), N'Về chúng tôi: ', p.CoDescription),
    CONCAT(CASE p.Lv WHEN 1 THEN N'- Sinh viên năm 3, năm 4 hoặc mới tốt nghiệp các ngành liên quan.'
                     WHEN 2 THEN N'- Mới tốt nghiệp hoặc dưới 1 năm kinh nghiệm.'
                     WHEN 3 THEN N'- Từ 1 năm kinh nghiệm ở vị trí tương đương.'
                     ELSE N'- Từ 3 năm kinh nghiệm ở vị trí tương đương.' END, CHAR(10),
           N'- Thành thạo: ', (SELECT STRING_AGG(ts.SkillName, N', ') FROM #TplSkill ts JOIN #Tpl t ON t.TplKey = ts.TplKey WHERE t.RoleVi = p.RoleVi AND ts.IsRequired = 1), N'.', CHAR(10),
           N'- Ưu tiên biết: ', (SELECT STRING_AGG(ts.SkillName, N', ') FROM #TplSkill ts JOIN #Tpl t ON t.TplKey = ts.TplKey WHERE t.RoleVi = p.RoleVi AND ts.IsRequired = 0), N'.', CHAR(10),
           N'- Chủ động, ham học hỏi, có trách nhiệm.'),
    CONCAT(N'- ', b1.Vi, CHAR(10), N'- ', b2.Vi, CHAR(10), N'- ', b3.Vi)
FROM #P p
JOIN dbo.Provinces pr ON pr.Code = p.ProvinceCode
JOIN #Benefit b1 ON b1.i = p.BenefitStart
JOIN #Benefit b2 ON b2.i = (p.BenefitStart + 2) % 10 + 1
JOIN #Benefit b3 ON b3.i = (p.BenefitStart + 5) % 10 + 1
UNION ALL
SELECT p.Id, 'en', p.TitleEn,
    CONCAT(N'We are hiring a ', p.TitleEn, N' to join our team.', CHAR(10), CHAR(10), N'Responsibilities:', CHAR(10),
           N'- ', REPLACE(p.DutiesEn, N'|', CONCAT(CHAR(10), N'- '))),
    CONCAT(N'- Good command of: ', (SELECT STRING_AGG(ts.SkillName, N', ') FROM #TplSkill ts JOIN #Tpl t ON t.TplKey = ts.TplKey WHERE t.RoleVi = p.RoleVi AND ts.IsRequired = 1), N'.', CHAR(10),
           N'- Proactive and eager to learn.'),
    CONCAT(N'- ', b1.En, CHAR(10), N'- ', b2.En, CHAR(10), N'- ', b3.En)
FROM #P p
JOIN #Benefit b1 ON b1.i = p.BenefitStart
JOIN #Benefit b2 ON b2.i = (p.BenefitStart + 2) % 10 + 1
JOIN #Benefit b3 ON b3.i = (p.BenefitStart + 5) % 10 + 1
WHERE p.HasEnglish = 1;

SELECT p.n, ts.SkillId, ts.IsRequired, MinLevel = CAST(IIF(ts.IsRequired = 1, IIF(p.Lv >= 3, 3, 2), NULL) AS TINYINT)
INTO #PSk
FROM #P p JOIN #Tpl t ON t.RoleVi = p.RoleVi JOIN #TplSkill ts ON ts.TplKey = t.TplKey;

INSERT INTO dbo.JobPostingSkills (JobPostingId, SkillId, IsRequired, MinProficiencyLevel)
SELECT p.Id, s.SkillId, s.IsRequired, s.MinLevel FROM #PSk s JOIN #P p ON p.n = s.n;

-- Tag tuyển dụng của tin: theo mẫu tin (1-2 tag mỗi tin)
SELECT p.n, tt.TagId INTO #PTag FROM #P p JOIN #TplTag tt ON tt.TplKey = p.TplKey;

INSERT INTO dbo.JobPostingTags (JobPostingId, TagId)
SELECT p.Id, pt.TagId FROM #PTag pt JOIN #P p ON p.n = pt.n;

-- Kiểm duyệt tin: gửi duyệt -> admin duyệt / từ chối (tin nháp chưa gửi)
INSERT INTO dbo.JobPostingReviews (Id, JobPostingId, Decision, Reason, SubmittedAt, ReviewedByUserId, ReviewedAt)
SELECT dbo.SeedDemo_Uuid(v.SubmittedAt, CONCAT(N'review', p.n, N'.', v.Decision)), p.Id, v.Decision, v.Reason, v.SubmittedAt, v.ReviewedBy, v.ReviewedAt
FROM #P p
CROSS APPLY (
    SELECT CAST(0 AS TINYINT) AS Decision, CAST(NULL AS NVARCHAR(1000)) AS Reason, DATEADD(HOUR, 1, p.CreatedAt) AS SubmittedAt,
           CAST(NULL AS UNIQUEIDENTIFIER) AS ReviewedBy, CAST(NULL AS DATETIME2(0)) AS ReviewedAt
    WHERE p.Status <> 0
    UNION ALL
    SELECT 1, NULL, DATEADD(HOUR, 1, p.CreatedAt), IIF(p.n % 2 = 0, @Admin2, @Admin1), p.PublishedAt WHERE p.Status IN (2, 4, 5)
    UNION ALL
    SELECT 2, CASE p.n % 3 WHEN 0 THEN N'Mô tả công việc quá ngắn, chưa nêu rõ yêu cầu và quyền lợi.'
                           WHEN 1 THEN N'Tin yêu cầu giới tính ứng viên, vi phạm quy định chống phân biệt đối xử.'
                           ELSE N'Mức lương trong mô tả không khớp với khoảng lương đã nhập.' END,
           DATEADD(HOUR, 1, p.CreatedAt), @Admin1, DATEADD(DAY, 1, p.CreatedAt) WHERE p.Status = 3
) v;

/* ---------------------------------------------------------------------
   3.4 Sinh viên: 50 hồ sơ, mỗi người 1 học vấn, 1 kinh nghiệm, 1 CV, 4-7 kỹ năng
   --------------------------------------------------------------------- */

SELECT s.Ord, s.CreatedAt, s.Email, u.UserId, tk.TrackKey, tr.Label,
    pe.Family, pe.Given, FullName = CONCAT(pe.Family, N' ', pe.Middle, N' ', pe.Given),
    Gender = CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sgn', s.Ord)) < 0.05, NULL, s.Gender) AS TINYINT),
    uni.Id AS UniId, uni.NameVi AS UniName, uni.ProvinceCode AS UniProvince, mj.Id AS MajorId, mj.NameVi AS MajorName,
    ProvinceCode = IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'spv', s.Ord)) < 0.8, uni.ProvinceCode, IIF(s.Ord % 2 = 0, @HN, @HCM)),
    AllowAI = CAST(IIF(s.Ord = 1 OR dbo.SeedDemo_Rand(@Seed, CONCAT(N'sai', s.Ord)) < 0.9, 1, 0) AS BIT),
    StartYear = CAST(IIF(s.Ord = 1, 2022, 2021 + FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sy', s.Ord)) * 4)) AS SMALLINT),
    GpaScale = CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sgs', s.Ord)) < 0.8, 4, 10) AS DECIMAL(4, 2)),
    rGpa = dbo.SeedDemo_Rand(@Seed, CONCAT(N'sgp', s.Ord)),
    ProfileId = dbo.SeedDemo_Uuid(s.CreatedAt, CONCAT(N'student', s.Ord)),
    WardCode = CAST(NULL AS INT)
INTO #S
FROM #S0 s
JOIN #U u ON u.Kind = 'S' AND u.Ord = s.Ord
JOIN #Person pe ON pe.Kind = 'S' AND pe.Ord = s.Ord
CROSS APPLY (SELECT TrackKey = IIF(s.Ord = 1, 'dev',
    (SELECT TOP 1 c.TrackKey FROM #TrCum c WHERE c.CumTo > dbo.SeedDemo_Rand(@Seed, CONCAT(N'str', s.Ord)) * @TrTotal ORDER BY c.CumTo))) tk
JOIN #Tr tr ON tr.TrackKey = tk.TrackKey
CROSS APPLY (SELECT UniCode = IIF(s.Ord = 1, 'UIT', (SELECT l.Value FROM #TrList l WHERE l.TrackKey = tk.TrackKey AND l.Kind = 'UNI'
                 AND l.i = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sun', s.Ord)) * l.Cnt) AS INT))),
                    MajorCode = IIF(s.Ord = 1, '7480103', (SELECT l.Value FROM #TrList l WHERE l.TrackKey = tk.TrackKey AND l.Kind = 'MAJ'
                 AND l.i = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'smj', s.Ord)) * l.Cnt) AS INT)))) pick
JOIN dbo.Universities uni ON uni.Code = pick.UniCode
JOIN dbo.Majors mj ON mj.Code = pick.MajorCode;

UPDATE s SET WardCode = (SELECT w.Code FROM #W w WHERE w.ProvinceCode = s.ProvinceCode
                         AND w.rn = 1 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'swd', s.Ord)) * w.Cnt) AS INT))
FROM #S s;

INSERT INTO dbo.StudentProfiles (Id, UserId, FullName, FamilyName, GivenName, DateOfBirth, Gender, PhoneNumber, ProvinceCode, WardCode,
    StreetAddress, Headline, Summary, IsOpenToWork, ShowPhoneToEmployers, ShowEmailToEmployers, AllowAIProcessing, CreatedAt, UpdatedAt)
SELECT s.ProfileId, s.UserId, s.FullName, s.Family, s.Given,
    DATEADD(DAY, CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sdob', s.Ord)) * 365) AS INT), DATEFROMPARTS(s.StartYear - 18, 1, 1)),
    s.Gender, CONCAT('+8490002', RIGHT(CONCAT('0000', s.Ord), 4)), s.ProvinceCode, s.WardCode,
    CONCAT(N'Số ', 1 + s.Ord * 7 % 200, N' đường ', (SELECT st.Name FROM #Street st WHERE st.i = s.Ord % 20 + 1)),
    (SELECT l.Value FROM #TrList l WHERE l.TrackKey = s.TrackKey AND l.Kind = 'HEAD' AND l.i = 1 + s.Ord % l.Cnt),
    CONCAT(N'Sinh viên ngành ', s.MajorName, N' tại ', s.UniName, N'. Mong muốn tìm vị trí thực tập hoặc việc làm ', LOWER(s.Label),
           N' để áp dụng kiến thức và học hỏi từ môi trường chuyên nghiệp.'),
    CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sow', s.Ord)) < 0.85, 1, 0) AS BIT),
    CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'ssp', s.Ord)) < 0.4, 1, 0) AS BIT),
    CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'sse', s.Ord)) < 0.5, 1, 0) AS BIT),
    s.AllowAI, s.CreatedAt, DATEADD(DAY, 1, s.CreatedAt)
FROM #S s;

INSERT INTO dbo.StudentEducations (Id, StudentProfileId, UniversityId, MajorId, Degree, StartYear, ExpectedGraduationYear, GPA, GPAScale, CreatedAt)
SELECT dbo.SeedDemo_Uuid(s.CreatedAt, CONCAT(N'education', s.Ord)), s.ProfileId, s.UniId, s.MajorId,
    CAST(IIF(s.Ord % 10 = 7, 1, 2) AS TINYINT), s.StartYear, s.StartYear + IIF(s.Ord % 10 = 7, 3, 4),
    CAST(IIF(s.GpaScale = 4, 2.4 + s.rGpa * 1.45, 6.0 + s.rGpa * 3.0) AS DECIMAL(4, 2)), s.GpaScale, DATEADD(HOUR, 1, s.CreatedAt)
FROM #S s;

INSERT INTO dbo.StudentExperiences (Id, StudentProfileId, ExperienceType, Title, Organization, StartDate, EndDate, Description, CreatedAt)
SELECT dbo.SeedDemo_Uuid(s.CreatedAt, CONCAT(N'experience', s.Ord)), s.ProfileId, x.ExpType,
    CASE x.ExpType WHEN 3 THEN (SELECT l.Value FROM #TrList l WHERE l.TrackKey = s.TrackKey AND l.Kind = 'PROJ' AND l.i = 1 + s.Ord % l.Cnt)
                   WHEN 2 THEN CONCAT(N'Thực tập sinh ', s.Label)
                   ELSE N'Thành viên Ban truyền thông CLB sinh viên' END,
    IIF(x.ExpType = 2, (SELECT c.ShortName FROM #Co c WHERE c.Ord = s.Ord % 40 + 1), s.UniName),
    x.StartDate, IIF(x.EndDate > @Today, NULL, x.EndDate),
    CASE x.ExpType WHEN 3 THEN N'Làm việc nhóm 4 người, phụ trách phân tích yêu cầu và phát triển chức năng chính.'
                   WHEN 2 THEN N'Hỗ trợ đội ngũ chính thức, tham gia họp giao ban và báo cáo tiến độ hằng tuần.'
                   ELSE N'Tổ chức 3 sự kiện cho hơn 200 sinh viên tham gia.' END,
    DATEADD(HOUR, 2, s.CreatedAt)
FROM #S s
CROSS APPLY (SELECT r = dbo.SeedDemo_Rand(@Seed, CONCAT(N'sxt', s.Ord))) r
CROSS APPLY (SELECT ExpType = CAST(CASE WHEN r.r < 0.6 THEN 3 WHEN r.r < 0.8 THEN 2 ELSE 4 END AS TINYINT),
                    StartDate = DATEADD(MONTH, -(4 + CAST(FLOOR(r.r * 18) AS INT)), @Today)) a
CROSS APPLY (SELECT a.ExpType, a.StartDate, EndDate = DATEADD(MONTH, 3, a.StartDate)) x;

-- Kỹ năng: 4-7 kỹ năng ngẫu nhiên trong định hướng (sinh viên 1 có 7)
SELECT s.Ord AS StudentOrd, ts.SkillId, ts.Name,
    Level = CAST(2 + FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'slv', s.Ord, ts.Name)) * 4) AS TINYINT),
    rn = ROW_NUMBER() OVER (PARTITION BY s.Ord ORDER BY dbo.SeedDemo_Rand(@Seed, CONCAT(N'ssk', s.Ord, ts.Name))),
    Take = IIF(s.Ord = 1, 7, 4 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'snk', s.Ord)) * 4) AS INT))
INTO #SSk0
FROM #S s JOIN #TrSkill ts ON ts.TrackKey = s.TrackKey;
SELECT * INTO #SSk FROM #SSk0 WHERE rn <= Take;

INSERT INTO dbo.StudentSkills (StudentProfileId, SkillId, ProficiencyLevel, YearsOfExperience)
SELECT s.ProfileId, k.SkillId, k.Level, CAST(IIF(k.rn % 3 = 0, NULL, 0.5 + (k.Level - 2) * 0.5) AS DECIMAL(3, 1))
FROM #SSk k JOIN #S s ON s.Ord = k.StudentOrd;

-- CV: 1 CV mặc định mỗi sinh viên; sinh viên không cho phép AI thì bỏ qua phân tích
SELECT s.Ord AS StudentOrd, s.ProfileId,
    CreatedAt = CAST(DATEADD(HOUR, 2, s.CreatedAt) AS DATETIME2(0)),
    CVId = dbo.SeedDemo_Uuid(DATEADD(HOUR, 2, s.CreatedAt), CONCAT(N'cv', s.Ord)),
    Lang = IIF(s.Ord % 4 = 0, 'en', 'vi'),
    IsDocx = CAST(IIF(s.Ord % 7 = 0, 1, 0) AS BIT),
    ParseStatus = CAST(CASE WHEN s.AllowAI = 0 THEN 3 WHEN s.Ord = 1 THEN 1 WHEN s.Ord % 23 = 0 THEN 2 WHEN s.Ord % 19 = 0 THEN 0 ELSE 1 END AS TINYINT)
INTO #CV FROM #S s;

INSERT INTO dbo.CVs (Id, StudentProfileId, Title, LanguageCode, FileName, StoragePath, ContentType, FileSizeBytes, FileHashSha256, IsDefault,
    ParseStatus, ParsedAt, ParserModelVersion, ParsedText, CreatedAt)
SELECT c.CVId, c.ProfileId,
    CONCAT(N'CV ', s.Label, IIF(c.Lang = 'en', N' (tiếng Anh)', N' (tiếng Việt)')), c.Lang,
    CONCAT('CV_', LEFT(s.Email, CHARINDEX('@', s.Email) - 1), IIF(c.IsDocx = 1, '.docx', '.pdf')),
    CONCAT('cvs/', LOWER(CONVERT(VARCHAR(36), c.ProfileId)), '/', LOWER(CONVERT(VARCHAR(36), c.CVId)), IIF(c.IsDocx = 1, '.docx', '.pdf')),
    IIF(c.IsDocx = 1, 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', 'application/pdf'),
    80000 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'cvsz', c.StudentOrd)) * 800000) AS INT),
    LOWER(CONVERT(CHAR(64), HASHBYTES('SHA2_256', CONCAT(N'cvfile', c.CVId)), 2)),
    1, c.ParseStatus,
    IIF(c.ParseStatus IN (1, 2), DATEADD(MINUTE, 2, c.CreatedAt), NULL),
    IIF(c.ParseStatus IN (1, 2), 'cv-parser-2026.10', NULL),
    IIF(c.ParseStatus = 1, CONCAT(s.FullName, CHAR(10), N'Học vấn: ', s.MajorName, N' - ', s.UniName, CHAR(10), N'Kỹ năng: ',
        (SELECT STRING_AGG(k.Name, N', ') FROM #SSk k WHERE k.StudentOrd = s.Ord)), NULL),
    c.CreatedAt
FROM #CV c JOIN #S s ON s.Ord = c.StudentOrd;

-- Kỹ năng AI trích xuất từ CV: phần lớn kỹ năng đã khai báo
SELECT c.CVId, c.StudentOrd, k.SkillId, k.Name,
    Confidence = CAST(0.65 + dbo.SeedDemo_Rand(@Seed, CONCAT(N'cvc', c.StudentOrd, k.Name)) * 0.34 AS DECIMAL(5, 4))
INTO #CVSk
FROM #CV c JOIN #SSk k ON k.StudentOrd = c.StudentOrd
WHERE c.ParseStatus = 1 AND dbo.SeedDemo_Rand(@Seed, CONCAT(N'cvp', c.StudentOrd, k.Name)) < 0.85;

INSERT INTO dbo.CVParsedSkills (CVId, SkillId, Confidence, EvidenceText)
SELECT CVId, SkillId, Confidence, CONCAT(N'Mục "Kỹ năng": ', Name) FROM #CVSk;

-- Tag tuyển dụng của CV: theo định hướng nghề của sinh viên (1-4 tag mỗi CV)
SELECT c.StudentOrd, c.CVId, tt.TagId INTO #CVTag
FROM #CV c JOIN #S s ON s.Ord = c.StudentOrd JOIN #TrTag tt ON tt.TrackKey = s.TrackKey;

INSERT INTO dbo.CVTags (CVId, TagId) SELECT CVId, TagId FROM #CVTag;

/* ---------------------------------------------------------------------
   3.5 Ứng tuyển: 50 hồ sơ
   Sinh viên 1 nộp 4 hồ sơ; sinh viên 2-16 nộp vào công ty 1; sinh viên 17-47 mỗi người 1 hồ sơ.
   Chỉ ghép sinh viên với tin có tag trùng với CV (luật ứng tuyển theo tag).
   --------------------------------------------------------------------- */

SELECT p.n, p.Id, p.Status, p.CompanyOrd, p.PublishedAt, p.Headcount, p.TitleVi, p.ShortName, p.CreatorOrd,
       EndAt = IIF(p.Status = 2, @Now, p.ClosedAt)
INTO #PE FROM #P p WHERE p.Status IN (2, 4, 5);

SELECT k.StudentOrd, ps.n, Fit = SUM(IIF(ps.IsRequired = 1, 1.0, 0.5))
INTO #Fit FROM #SSk k JOIN #PSk ps ON ps.SkillId = k.SkillId GROUP BY k.StudentOrd, ps.n;

SELECT s.Ord AS StudentOrd, p.n, p.CompanyOrd,
    Score = ISNULL(f.Fit, 0) + 1.2 * dbo.SeedDemo_Rand(@Seed, CONCAT(N'ov', s.Ord, N'.', p.n)),
    WinStart = IIF(p.PublishedAt > DATEADD(DAY, 1, s.CreatedAt), p.PublishedAt, DATEADD(DAY, 1, s.CreatedAt)),
    WinEnd = p.EndAt
INTO #Ov
FROM #S s CROSS JOIN #PE p LEFT JOIN #Fit f ON f.StudentOrd = s.Ord AND f.n = p.n
-- Luật tag: CV phải có ít nhất một tag trùng với tin (tin không có tag thì nhận mọi CV)
WHERE NOT EXISTS (SELECT 1 FROM #PTag pt WHERE pt.n = p.n)
   OR EXISTS (SELECT 1 FROM #PTag pt JOIN #CVTag ct ON ct.TagId = pt.TagId WHERE pt.n = p.n AND ct.StudentOrd = s.Ord);
DELETE FROM #Ov WHERE DATEDIFF(MINUTE, WinStart, WinEnd) < 180;

SELECT o.StudentOrd, o.n, o.WinStart, o.WinEnd
INTO #Pick
FROM (SELECT o.*, rn = ROW_NUMBER() OVER (PARTITION BY o.StudentOrd ORDER BY o.Score DESC, o.n)
      FROM #Ov o
      WHERE o.StudentOrd = 1 OR o.StudentOrd BETWEEN 17 AND 47
         -- sinh viên 2-16 nộp vào công ty 1; ai không có tin công ty 1 trùng tag thì nộp tin khác
         OR (o.StudentOrd BETWEEN 2 AND 16 AND (o.CompanyOrd = 1
             OR NOT EXISTS (SELECT 1 FROM #Ov o2 WHERE o2.StudentOrd = o.StudentOrd AND o2.CompanyOrd = 1)))) o
WHERE o.rn <= IIF(o.StudentOrd = 1, 4, 1);

-- Đường đi trạng thái: 1 Submitted, 2 Reviewing, 3 Interviewing, 4 Offered, 5 Hired, 6 Rejected, 7 Withdrawn
SELECT v.PathId, v.Step, v.StatusId
INTO #Path
FROM (VALUES (1,1,1), (2,1,1),(2,2,2), (3,1,1),(3,2,2),(3,3,3), (4,1,1),(4,2,2),(4,3,3),(4,4,4),
             (5,1,1),(5,2,2),(5,3,3),(5,4,4),(5,5,5), (6,1,1),(6,2,6), (7,1,1),(7,2,2),(7,3,6),
             (8,1,1),(8,2,2),(8,3,3),(8,4,6), (9,1,1),(9,2,7), (10,1,1),(10,2,2),(10,3,7)) v (PathId, Step, StatusId);
SELECT PathId, Len = MAX(Step) INTO #PathLen FROM #Path GROUP BY PathId;

SELECT k.StudentOrd, k.n, k.SubmittedAt,
    -- phân bố cố định trên 50 hồ sơ: 12 Submitted, 10 Reviewing, 7 Interviewing, 4 Offered, 4 Hired, 10 Rejected, 3 Withdrawn
    BasePath = CASE WHEN k.idx <= 12 THEN 1 WHEN k.idx <= 22 THEN 2 WHEN k.idx <= 29 THEN 3 WHEN k.idx <= 33 THEN 4 WHEN k.idx <= 37 THEN 5
                    WHEN k.idx <= 40 THEN 6 WHEN k.idx <= 44 THEN 7 WHEN k.idx <= 47 THEN 8 WHEN k.idx <= 49 THEN 9 ELSE 10 END
INTO #A0
FROM (SELECT p.*,
          SubmittedAt = CAST(DATEADD(MINUTE, CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'asub', p.StudentOrd, N'.', p.n)) * (DATEDIFF(MINUTE, p.WinStart, p.WinEnd) - 60)) AS INT), p.WinStart) AS DATETIME2(0)),
          idx = ROW_NUMBER() OVER (ORDER BY dbo.SeedDemo_Rand(@Seed, CONCAT(N'aidx', p.StudentOrd, N'.', p.n)))
      FROM #Pick p) k;

-- Ràng buộc: nộp trong 2 ngày gần đây thì vẫn "Đã nộp"; tin đã đóng thì hồ sơ phải ở trạng thái kết thúc
SELECT a.StudentOrd, a.n, a.SubmittedAt,
    PathId = CASE WHEN a.SubmittedAt > DATEADD(DAY, -2, @Now) THEN 1
                  WHEN pe.Status IN (4, 5) THEN CASE a.BasePath WHEN 1 THEN 6 WHEN 2 THEN 7 WHEN 3 THEN 8 WHEN 4 THEN 5 ELSE a.BasePath END
                  ELSE a.BasePath END
INTO #A1
FROM #A0 a JOIN #PE pe ON pe.n = a.n;

-- Không tuyển quá số lượng cần tuyển của tin
UPDATE a SET PathId = 8
FROM #A1 a
JOIN (SELECT a2.StudentOrd, a2.n, rk = ROW_NUMBER() OVER (PARTITION BY a2.n ORDER BY a2.SubmittedAt) FROM #A1 a2 WHERE a2.PathId = 5) h
  ON h.StudentOrd = a.StudentOrd AND h.n = a.n
JOIN #PE pe ON pe.n = a.n
WHERE h.rk > pe.Headcount;

SELECT a.*, pl.Len, pe.Id AS PostingId, pe.TitleVi, pe.ShortName, pe.CompanyOrd, pe.Status AS PostingStatus,
    ce.UserId AS RecruiterUserId, ce.ProfileId AS RecruiterProfileId, s.UserId AS StudentUserId, s.ProfileId AS StudentProfileId,
    s.FullName AS StudentName, s.Email AS StudentEmail, ce.Email AS RecruiterEmail,
    CVId = (SELECT TOP 1 c.CVId FROM #CV c WHERE c.StudentOrd = a.StudentOrd AND c.CreatedAt <= a.SubmittedAt ORDER BY c.CreatedAt DESC),
    Gap = IIF(g.Raw > DATEDIFF(MINUTE, a.SubmittedAt, @Now) / pl.Len, DATEDIFF(MINUTE, a.SubmittedAt, @Now) / pl.Len, g.Raw),
    AppId = dbo.SeedDemo_Uuid(a.SubmittedAt, CONCAT(N'application', a.StudentOrd, N'.', a.n)),
    HasCoverLetter = CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'acl', a.StudentOrd, N'.', a.n)) < 0.8, 1, 0) AS BIT)
INTO #A
FROM #A1 a
JOIN #PathLen pl ON pl.PathId = a.PathId
JOIN #PE pe ON pe.n = a.n
JOIN #Emp ce ON ce.Ord = pe.CreatorOrd
JOIN #S s ON s.Ord = a.StudentOrd
CROSS APPLY (SELECT Raw = 1440 + CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'agap', a.StudentOrd, N'.', a.n)) * 4320) AS INT)) g;

SELECT a.AppId, ps.Step, ps.StatusId, ChangedAt = CAST(DATEADD(MINUTE, (ps.Step - 1) * a.Gap, a.SubmittedAt) AS DATETIME2(0))
INTO #H FROM #A a JOIN #Path ps ON ps.PathId = a.PathId;

INSERT INTO dbo.Applications (Id, StudentProfileId, JobPostingId, CVId, CoverLetter, CurrentStatusId, SubmittedAt, LastStatusChangedAt)
SELECT a.AppId, a.StudentProfileId, a.PostingId, a.CVId,
    IIF(a.HasCoverLetter = 1, CONCAT(N'Kính gửi Phòng Nhân sự ', a.ShortName, N',', CHAR(10), CHAR(10),
        N'Em là ', a.StudentName, N', sinh viên ngành ', s.MajorName, N' tại ', s.UniName, N'. Em rất mong được ứng tuyển vị trí ', a.TitleVi, N'. ',
        N'Em đã tìm hiểu về công ty và tin rằng kiến thức, kỹ năng của mình phù hợp với yêu cầu công việc.', CHAR(10), CHAR(10),
        N'Trân trọng,', CHAR(10), a.StudentName), NULL),
    h.StatusId, a.SubmittedAt, h.ChangedAt
FROM #A a
JOIN #S s ON s.Ord = a.StudentOrd
JOIN #H h ON h.AppId = a.AppId AND h.Step = a.Len;

INSERT INTO dbo.ApplicationStatusHistory (Id, ApplicationId, FromStatusId, ToStatusId, ChangedByUserId, ChangedAt, Note)
SELECT dbo.SeedDemo_Uuid(h.ChangedAt, CONCAT(N'history', h.AppId, N'.', h.Step)), h.AppId, prev.StatusId, h.StatusId,
    IIF(h.StatusId IN (1, 7), a.StudentUserId, a.RecruiterUserId), h.ChangedAt,
    CASE h.StatusId WHEN 3 THEN N'Mời phỏng vấn vòng 1.' WHEN 4 THEN N'Đã gửi thư mời nhận việc.' WHEN 5 THEN N'Ứng viên đã xác nhận nhận việc.'
                    WHEN 6 THEN N'Hồ sơ chưa phù hợp với yêu cầu của vị trí.' WHEN 7 THEN N'Em đã nhận được đề nghị từ công ty khác.' END
FROM #H h
JOIN #A a ON a.AppId = h.AppId
LEFT JOIN #H prev ON prev.AppId = h.AppId AND prev.Step = h.Step - 1;

/* ---------------------------------------------------------------------
   3.6 Phỏng vấn (hồ sơ đã qua vòng phỏng vấn), mỗi buổi 3 khung giờ
   --------------------------------------------------------------------- */

SELECT a.AppId, a.PathId, a.PostingId, a.RecruiterProfileId, a.RecruiterUserId, a.StudentUserId, a.StudentEmail, a.RecruiterEmail,
    a.TitleVi, a.ShortName, h3.ChangedAt AS CreatedAt,
    -- Hồ sơ đang phỏng vấn: khung giờ 09:00 (giờ VN) trong vài ngày tới; còn lại: khung giờ nằm giữa 2 lần đổi trạng thái
    Spacing = IIF(a.PathId = 3, 1440, a.Gap / 4),
    SlotBase = CAST(IIF(a.PathId = 3, DATEADD(HOUR, 2, CAST(DATEADD(DAY, 1 + CAST(FLOOR(r.r2 * 4) AS INT), @Today) AS DATETIME2(0))),
                        DATEADD(MINUTE, a.Gap / 4, h3.ChangedAt)) AS DATETIME2(0)),
    Mode = CAST(CASE WHEN r.r < 0.6 THEN 1 WHEN r.r < 0.9 THEN 2 ELSE 3 END AS TINYINT),
    Duration = CAST(IIF(r.r < 0.5, 45, 60) AS SMALLINT),
    r.r, r.r2, p.StreetAddress, pr.Name AS ProvinceName,
    InterviewId = dbo.SeedDemo_Uuid(h3.ChangedAt, CONCAT(N'interview', a.AppId))
INTO #I0
FROM #A a
JOIN #H h3 ON h3.AppId = a.AppId AND h3.StatusId = 3
JOIN #P p ON p.Id = a.PostingId
JOIN dbo.Provinces pr ON pr.Code = p.ProvinceCode
CROSS APPLY (SELECT r = dbo.SeedDemo_Rand(@Seed, CONCAT(N'ivm', a.AppId)), r2 = dbo.SeedDemo_Rand(@Seed, CONCAT(N'ivs', a.AppId))) r;

SELECT i.*,
    Status = CAST(CASE WHEN i.PathId IN (4, 5) THEN 2
                       WHEN i.PathId = 8 THEN IIF(i.r2 < 0.25, 4, 2)
                       WHEN i.r2 < 0.5 THEN 0      -- đã gửi khung giờ, chờ sinh viên chọn
                       ELSE 1 END AS TINYINT)       -- đã chốt lịch
INTO #I FROM #I0 i;

INSERT INTO dbo.Interviews (Id, ApplicationId, RoundNumber, Title, Mode, MeetingUrl, Location, DurationMinutes, Status, Outcome, Feedback,
    CreatedByEmployerProfileId, CreatedAt, UpdatedAt)
SELECT i.InterviewId, i.AppId, 1, N'Phỏng vấn vòng 1', i.Mode,
    IIF(i.Mode = 1, CONCAT('https://meet.example.com/', LEFT(REPLACE(LOWER(CONVERT(VARCHAR(36), i.InterviewId)), '-', ''), 12)), NULL),
    IIF(i.Mode = 2, CONCAT(i.StreetAddress, N', ', i.ProvinceName), NULL),
    i.Duration, i.Status,
    CAST(CASE WHEN i.Status <> 2 THEN NULL WHEN i.PathId IN (4, 5) THEN 1 WHEN i.PathId = 8 THEN 2 ELSE 3 END AS TINYINT),
    CASE WHEN i.Status = 4 THEN N'Ứng viên không tham gia buổi phỏng vấn.'
         WHEN i.Status = 2 AND i.PathId IN (4, 5) THEN N'Nền tảng tốt, trả lời mạch lạc, phù hợp với nhóm.'
         WHEN i.Status = 2 AND i.PathId = 8 THEN N'Kiến thức nền còn yếu, chưa hoàn thành bài tập trong thời gian quy định.' END,
    i.RecruiterProfileId, i.CreatedAt,
    IIF(i.Status IN (2, 4), DATEADD(MINUTE, i.Duration + 30, i.SlotBase), IIF(i.Status = 1, DATEADD(HOUR, 6, i.CreatedAt), NULL))
FROM #I i;

INSERT INTO dbo.InterviewSlots (Id, InterviewId, StartAt, EndAt, IsBooked)
SELECT dbo.SeedDemo_Uuid(i.CreatedAt, CONCAT(N'slot', i.InterviewId, N'.', x.n)), i.InterviewId,
    DATEADD(MINUTE, (x.n - 1) * i.Spacing, i.SlotBase), DATEADD(MINUTE, (x.n - 1) * i.Spacing + i.Duration, i.SlotBase),
    CAST(IIF(x.n = 1 AND i.Status IN (1, 2, 4), 1, 0) AS BIT)
FROM #I i JOIN #N x ON x.n <= 3;

UPDATE iv SET SelectedSlotId = sl.Id
FROM dbo.Interviews iv
JOIN #I i ON i.InterviewId = iv.Id
JOIN dbo.InterviewSlots sl ON sl.InterviewId = iv.Id AND sl.IsBooked = 1;

/* ---------------------------------------------------------------------
   3.7 Tin nhắn: 50 tin trong các hồ sơ đã được xem xét
   --------------------------------------------------------------------- */

SELECT TOP (50) m.*
INTO #M
FROM (
    SELECT a.AppId, a.StudentUserId, a.RecruiterUserId, j.n AS Seq,
        SentAt = CAST(DATEADD(MINUTE, j.n * (DATEDIFF(MINUTE, a.SubmittedAt, @Now) / 6), a.SubmittedAt) AS DATETIME2(0)),
        Body = CASE j.n WHEN 1 THEN N'Chào anh/chị, em muốn hỏi thời gian làm việc của vị trí này có linh hoạt không ạ?'
                        WHEN 2 THEN N'Chào em, thực tập sinh có thể làm tối thiểu 3 buổi mỗi tuần, sắp xếp theo lịch học.'
                        WHEN 3 THEN N'Dạ em cảm ơn. Em có thể gửi thêm portfolio qua tin nhắn này được không ạ?'
                        ELSE N'Được em, em đính kèm file hoặc gửi link đều được nhé.' END,
        AppRank = DENSE_RANK() OVER (ORDER BY IIF(a.StudentOrd = 1 OR a.CompanyOrd = 1, 0, 1), dbo.SeedDemo_Rand(@Seed, CONCAT(N'msg', a.AppId)))
    FROM #A a JOIN #N j ON j.n <= 4
    WHERE a.Len >= 2) m
ORDER BY m.AppRank, m.Seq;

INSERT INTO dbo.Messages (Id, ApplicationId, SenderUserId, Body, AttachmentUrl, SentAt, ReadAt)
SELECT dbo.SeedDemo_Uuid(m.SentAt, CONCAT(N'message', m.AppId, N'.', m.Seq)), m.AppId,
    IIF(m.Seq % 2 = 1, m.StudentUserId, m.RecruiterUserId), m.Body,
    IIF(m.Seq = 3 AND m.AppRank % 3 = 0, CONCAT('attachments/', LOWER(CONVERT(VARCHAR(36), m.AppId)), '/portfolio.pdf'), NULL),
    m.SentAt,
    IIF(m.Seq = 4 AND m.AppRank % 2 = 0, NULL, IIF(DATEADD(MINUTE, 45, m.SentAt) > @Now, NULL, DATEADD(MINUTE, 45, m.SentAt)))
FROM #M m;

/* ---------------------------------------------------------------------
   3.8 AI: 50 kết quả so khớp (hồ sơ đã nộp + gợi ý việc làm), 50 gợi ý cải thiện CV / thư
   --------------------------------------------------------------------- */

SELECT TOP (50) x.*
INTO #MRc
FROM (
    -- Điểm cho hồ sơ đã nộp (CV đã phân tích)
    SELECT c.CVId, c.StudentOrd, a.n, a.AppId, CAST(3 AS TINYINT) AS TriggerType,
           ComputedAt = DATEADD(MINUTE, 1, a.SubmittedAt), Priority = 0, Rnd = 0.0
    FROM #A a JOIN #CV c ON c.CVId = a.CVId WHERE c.ParseStatus = 1
    UNION ALL
    -- Gợi ý việc làm: tin đang đăng phù hợp nhất mà sinh viên chưa nộp
    SELECT c.CVId, c.StudentOrd, pe.n, NULL, CAST(IIF(pe.PublishedAt > DATEADD(MINUTE, 2, c.CreatedAt), 2, 1) AS TINYINT),
           IIF(pe.PublishedAt > c.CreatedAt, pe.PublishedAt, c.CreatedAt), IIF(c.StudentOrd = 1, 1, 2),
           -(ISNULL(f.Fit, 0) + dbo.SeedDemo_Rand(@Seed, CONCAT(N'rec', c.StudentOrd, N'.', pe.n)))
    FROM #CV c CROSS JOIN #PE pe
    LEFT JOIN #Fit f ON f.StudentOrd = c.StudentOrd AND f.n = pe.n
    WHERE c.ParseStatus = 1 AND pe.Status = 2
      AND NOT EXISTS (SELECT 1 FROM #A a WHERE a.StudentOrd = c.StudentOrd AND a.n = pe.n)
) x
ORDER BY x.Priority, x.Rnd;
UPDATE #MRc SET ComputedAt = DATEADD(MINUTE, 5, ComputedAt) WHERE AppId IS NULL;
UPDATE #MRc SET ComputedAt = @Now WHERE ComputedAt > @Now;

-- Từng kỹ năng của tin: khớp (1) / thiếu (2); trọng số 1 cho bắt buộc, 0,5 cho ưu tiên
SELECT m.CVId, m.n, ps.SkillId, ps.IsRequired, Weight = CAST(IIF(ps.IsRequired = 1, 1.0, 0.5) AS DECIMAL(5, 4)),
       Matched = CAST(IIF(cs.SkillId IS NULL, 0, 1) AS BIT)
INTO #MRSk
FROM #MRc m JOIN #PSk ps ON ps.n = m.n
LEFT JOIN #CVSk cs ON cs.CVId = m.CVId AND cs.SkillId = ps.SkillId;

SELECT m.*, p.Id AS PostingId, p.Lv,
    SkillScore = CAST(100.0 * sk.MatchedW / sk.TotalW AS DECIMAL(5, 2)),
    ExperienceScore = CAST(IIF(p.Lv >= 3, 45, 65) + dbo.SeedDemo_Rand(@Seed, CONCAT(N'mxe', m.CVId, m.n)) * 25 AS DECIMAL(5, 2)),
    EducationScore = CAST(40 + 50 * s.rGpa + dbo.SeedDemo_Rand(@Seed, CONCAT(N'mxd', m.CVId, m.n)) * 10 AS DECIMAL(5, 2)),
    sk.MatchedReq, sk.TotalReq, sk.MissingList,
    MRId = dbo.SeedDemo_Uuid(m.ComputedAt, CONCAT(N'match', m.CVId, N'.', m.n))
INTO #MR
FROM #MRc m
JOIN #P p ON p.n = m.n
JOIN #S s ON s.Ord = m.StudentOrd
CROSS APPLY (SELECT MatchedW = SUM(IIF(x.Matched = 1, x.Weight, 0)), TotalW = SUM(x.Weight),
                    MatchedReq = SUM(IIF(x.Matched = 1 AND x.IsRequired = 1, 1, 0)), TotalReq = SUM(IIF(x.IsRequired = 1, 1, 0)),
                    MissingList = STRING_AGG(IIF(x.Matched = 0 AND x.IsRequired = 1, sk2.Name, NULL), N', ')
             FROM #MRSk x JOIN dbo.Skills sk2 ON sk2.Id = x.SkillId WHERE x.CVId = m.CVId AND x.n = m.n) sk;

INSERT INTO dbo.MatchingResults (Id, CVId, JobPostingId, ApplicationId, Score, SkillScore, ExperienceScore, EducationScore, ModelVersion,
    [Trigger], Explanation, IsLatest, ComputedAt)
SELECT m.MRId, m.CVId, m.PostingId, m.AppId,
    CAST(0.6 * m.SkillScore + 0.2 * m.ExperienceScore + 0.2 * m.EducationScore AS DECIMAL(5, 2)),
    m.SkillScore, m.ExperienceScore, m.EducationScore, 'match-2026.10', m.TriggerType,
    CONCAT(N'Khớp ', m.MatchedReq, N'/', m.TotalReq, N' kỹ năng bắt buộc.',
           IIF(m.MissingList IS NULL, N' Đáp ứng đủ kỹ năng bắt buộc.', CONCAT(N' Còn thiếu: ', m.MissingList, N'.'))),
    1, m.ComputedAt
FROM #MR m;

INSERT INTO dbo.MatchingResultSkills (MatchingResultId, SkillId, MatchType, Weight)
SELECT m.MRId, x.SkillId, CAST(IIF(x.Matched = 1, 1, 2) AS TINYINT), x.Weight
FROM #MR m JOIN #MRSk x ON x.CVId = m.CVId AND x.n = m.n
UNION ALL
-- Kỹ năng "dư": có trong CV nhưng tin không yêu cầu (tối đa 2)
SELECT e.MRId, e.SkillId, 3, NULL
FROM (SELECT m.MRId, cs.SkillId, rn = ROW_NUMBER() OVER (PARTITION BY m.MRId ORDER BY cs.Confidence DESC)
      FROM #MR m JOIN #CVSk cs ON cs.CVId = m.CVId
      WHERE NOT EXISTS (SELECT 1 FROM #PSk ps WHERE ps.n = m.n AND ps.SkillId = cs.SkillId)) e
WHERE e.rn <= 2;

INSERT INTO dbo.AISuggestions (Id, StudentProfileId, CVId, JobPostingId, TargetType, InputText, SuggestionText, ModelVersion, Rating, CreatedAt)
SELECT TOP (50) dbo.SeedDemo_Uuid(x.CreatedAt, CONCAT(N'suggestion', x.K)), x.StudentProfileId, x.CVId, x.PostingId, x.TargetType, x.InputText,
    x.SuggestionText, 'assistant-2026.10', x.Rating, x.CreatedAt
FROM (
    -- Góp ý CV theo tin được gợi ý
    SELECT K = CONCAT(N'cv', m.CVId, N'.', m.n), s.ProfileId AS StudentProfileId, m.CVId, m.PostingId, CAST(1 AS TINYINT) AS TargetType,
        CAST(NULL AS NVARCHAR(MAX)) AS InputText,
        SuggestionText = CONCAT(
            N'1. Đưa các kỹ năng tin yêu cầu lên đầu CV', IIF(m.MissingList IS NULL, N'.', CONCAT(N'; CV hiện chưa nhắc tới: ', m.MissingList, N'.')), CHAR(10),
            N'2. Bổ sung số liệu cụ thể cho từng dự án (số người dùng, thời gian hoàn thành, kết quả đạt được).', CHAR(10),
            N'3. Viết lại mục tiêu nghề nghiệp, nêu rõ mong muốn ứng tuyển vị trí "', p.TitleVi, N'".'),
        Rating = CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'air', m.MRId)) < 0.6, 3 + FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'aiv', m.MRId)) * 3), NULL) AS TINYINT),
        CreatedAt = IIF(DATEADD(HOUR, 3, m.ComputedAt) > @Now, @Now, DATEADD(HOUR, 3, m.ComputedAt)),
        Priority = IIF(m.StudentOrd = 1, 0, 1), Rnd = dbo.SeedDemo_Rand(@Seed, CONCAT(N'aik', m.MRId))
    FROM #MR m JOIN #S s ON s.Ord = m.StudentOrd JOIN #P p ON p.n = m.n
    UNION ALL
    -- Góp ý thư giới thiệu trước khi nộp
    SELECT CONCAT(N'cl', a.AppId), a.StudentProfileId, NULL, a.PostingId, 2,
        ap.CoverLetter,
        CONCAT(N'1. Mở đầu bằng lý do bạn quan tâm tới ', a.ShortName, N' thay vì câu chào chung chung.', CHAR(10),
               N'2. Nêu 1-2 dự án minh chứng cho kỹ năng tin tuyển dụng yêu cầu.', CHAR(10),
               N'3. Kết thư bằng thời gian bạn có thể bắt đầu và lời đề nghị trao đổi thêm.'),
        CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'acr', a.AppId)) < 0.5, 4, NULL) AS TINYINT),
        DATEADD(MINUTE, -30, a.SubmittedAt), IIF(a.StudentOrd = 1, 0, 1), dbo.SeedDemo_Rand(@Seed, CONCAT(N'ack', a.AppId))
    FROM #A a JOIN dbo.Applications ap ON ap.Id = a.AppId
    WHERE ap.CoverLetter IS NOT NULL
) x
ORDER BY x.Priority, x.Rnd;

/* ---------------------------------------------------------------------
   3.9 Thông báo, email, đồng ý xử lý dữ liệu, nhật ký: mỗi bảng 50 dòng
   --------------------------------------------------------------------- */

-- Sự kiện gốc dùng chung cho thông báo và email
SELECT e.*
INTO #Ev
FROM (
    -- Hồ sơ đổi trạng thái -> sinh viên
    SELECT h.ChangedAt AS At, a.StudentUserId AS UserId, a.StudentEmail AS Email, 'application.status_changed' AS Type,
        N'Cập nhật hồ sơ ứng tuyển' AS Title,
        CONCAT(N'Hồ sơ ứng tuyển vị trí "', a.TitleVi, N'" tại ', a.ShortName, N' đã chuyển sang "', st.NameVi, N'".') AS Body,
        CONCAT('/Student/Applications/Details/', a.AppId) AS LinkUrl, 'Application' AS EntityType, a.AppId AS EntityId,
        'APPLICATION_STATUS_CHANGED' AS EmailTemplate, CAST(IIF(h.StatusId IN (4, 5, 6), 1, 0) AS BIT) AS SendEmail,
        IIF(a.StudentOrd = 1, 0, 1) AS Priority
    FROM #H h JOIN #A a ON a.AppId = h.AppId JOIN dbo.ApplicationStatuses st ON st.Id = h.StatusId
    WHERE h.StatusId BETWEEN 2 AND 6
    UNION ALL
    -- Hồ sơ mới -> nhà tuyển dụng
    SELECT a.SubmittedAt, a.RecruiterUserId, a.RecruiterEmail, 'application.submitted', N'Có hồ sơ ứng tuyển mới',
        CONCAT(a.StudentName, N' vừa ứng tuyển vị trí "', a.TitleVi, N'".'),
        CONCAT('/Employer/Applications/Details/', a.AppId), 'Application', a.AppId, 'APPLICATION_SUBMITTED', 0,
        IIF(a.CompanyOrd = 1, 0, 1)
    FROM #A a
    UNION ALL
    -- Mời phỏng vấn -> sinh viên
    SELECT i.CreatedAt, i.StudentUserId, i.StudentEmail, 'interview.invited', N'Lời mời phỏng vấn',
        CONCAT(i.ShortName, N' mời bạn chọn lịch phỏng vấn vị trí "', i.TitleVi, N'".'),
        CONCAT('/Student/Interviews/Details/', i.InterviewId), 'Interview', i.InterviewId, 'INTERVIEW_INVITATION', 1, 0
    FROM #I i
    UNION ALL
    -- Kết quả duyệt công ty -> chủ công ty
    SELECT v.ReviewedAt, e.UserId, CONCAT('hr@', c.Slug, '.example.com'), 'company.verification', N'Kết quả xác minh công ty',
        CONCAT(N'Công ty ', c.ShortName, CASE v.Decision WHEN 1 THEN N' đã được duyệt.' WHEN 2 THEN N' bị từ chối: ' ELSE N' bị tạm đình chỉ: ' END, ISNULL(v.Reason, N'')),
        '/Employer/Company', 'Company', c.Id, 'COMPANY_VERIFICATION_RESULT', 1, IIF(c.Ord = 1 OR v.Decision <> 1, 0, 2)
    FROM dbo.CompanyVerifications v JOIN #Co c ON c.Id = v.CompanyId JOIN #Emp e ON e.CompanyOrd = c.Ord AND e.IsOwner = 1
    WHERE v.ReviewedAt IS NOT NULL
) e
WHERE e.At <= @Now;

INSERT INTO dbo.Notifications (Id, UserId, Type, Title, Body, LinkUrl, RelatedEntityType, RelatedEntityId, ReadAt, CreatedAt)
SELECT TOP (50) dbo.SeedDemo_Uuid(e.At, CONCAT(N'notification', e.Type, e.EntityId, e.At)), e.UserId, e.Type, e.Title, e.Body, e.LinkUrl,
    e.EntityType, e.EntityId,
    IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'nr', e.Type, e.EntityId, e.At)) < 0.7 AND DATEADD(HOUR, 2, e.At) <= @Now, DATEADD(HOUR, 2, e.At), NULL),
    e.At
FROM #Ev e
ORDER BY e.Priority, e.At DESC;

INSERT INTO dbo.EmailOutbox (Id, UserId, ToEmail, Subject, BodyHtml, TemplateCode, Status, Attempts, LastError, SentAt, CreatedAt)
SELECT TOP (50) dbo.SeedDemo_Uuid(x.At, CONCAT(N'email', x.EmailTemplate, x.EntityId, x.At)), x.UserId, x.Email, x.Title,
    IIF(x.At < DATEADD(DAY, -90, @Now), NULL, CONCAT('<p>', x.Body, '</p>')),     -- nội dung email xóa sau 90 ngày
    x.EmailTemplate, x.Status, CAST(CASE x.Status WHEN 0 THEN 0 WHEN 1 THEN 1 ELSE 3 END AS TINYINT),
    IIF(x.Status = 2, N'SMTP 451: Temporary local problem, please try later', NULL),
    IIF(x.Status = 1, DATEADD(MINUTE, 1, x.At), NULL), x.At
FROM (SELECT e.*, Status = CAST(CASE WHEN e.At > DATEADD(MINUTE, -10, @Now) THEN 0
                                     WHEN dbo.SeedDemo_Rand(@Seed, CONCAT(N'es', e.EntityId, e.At)) < 0.06 THEN 2 ELSE 1 END AS TINYINT)
      FROM #Ev e WHERE e.SendEmail = 1
      UNION ALL
      SELECT u.CreatedAt, u.UserId, u.Email, 'account.confirm_email', N'Xác nhận địa chỉ email', N'Vui lòng bấm vào liên kết để xác nhận email.',
             NULL, 'User', u.UserId, 'EMAIL_CONFIRMATION', 1, 3, 1
      FROM #U u) x
ORDER BY x.Priority, x.At DESC;

-- Đồng ý cho AI xử lý CV (Nghị định 13/2023): 1 dòng mỗi sinh viên, khớp StudentProfiles.AllowAIProcessing
INSERT INTO dbo.UserConsents (Id, UserId, Purpose, PolicyVersion, IsGranted, GrantedAt, WithdrawnAt, IpAddress)
SELECT dbo.SeedDemo_Uuid(s.CreatedAt, CONCAT(N'consent', s.Ord)), s.UserId, 3, '2026.1', s.AllowAI, s.CreatedAt, NULL,
       CONCAT('203.0.113.', s.Ord)   -- dải IP dành cho tài liệu (RFC 5737)
FROM #S s;

-- Nhật ký hoạt động: 50 dòng gồm đăng nhập, đăng nhập sai, duyệt công ty / tin, đổi trạng thái hồ sơ, xem CV, xuất dữ liệu
SELECT TOP (50) x.*
INTO #Audit
FROM (
    SELECT DATEADD(MINUTE, -(60 + q.n * 1500), @Now) AS At, u.UserId, CASE u.Kind WHEN 'A' THEN 'Admin' WHEN 'E' THEN 'Employer' ELSE 'Student' END AS ActorRole,
        CAST(1 AS TINYINT) AS ActorType, CAST(2 AS TINYINT) AS Category, 'Login' AS Action, 'Users' AS EntityType, CONVERT(NVARCHAR(128), u.UserId) AS EntityId,
        CAST(NULL AS NVARCHAR(MAX)) AS OldValues, CAST(NULL AS NVARCHAR(MAX)) AS NewValues, CAST(NULL AS NVARCHAR(1000)) AS ChangedColumns,
        '/Account/Login' AS RequestPath, 'POST' AS HttpMethod, CAST(1 AS BIT) AS Success, CAST(NULL AS NVARCHAR(1000)) AS ErrorMessage,
        Grp = 1, rn = ROW_NUMBER() OVER (ORDER BY q.n)
    FROM #U u JOIN #N q ON q.n = (u.Ord - 1) * 3 + CASE u.Kind WHEN 'A' THEN 1 WHEN 'E' THEN 2 ELSE 3 END
    WHERE u.Ord <= 6 AND DATEADD(MINUTE, -(60 + q.n * 1500), @Now) > u.CreatedAt
    UNION ALL
    SELECT DATEADD(HOUR, -q.n * 9, @Now), NULL, NULL, 2, 2, 'LoginFailed', NULL, NULL, NULL,
        CONCAT(N'{"email":"st***', q.n, N'@example.com"}'), NULL, '/Account/Login', 'POST', 0, N'Sai email hoặc mật khẩu', 2, q.n
    FROM #N q WHERE q.n <= 5
    UNION ALL
    SELECT v.ReviewedAt, v.ReviewedByUserId, 'Admin', 1, 1, CASE v.Decision WHEN 1 THEN 'Approve' WHEN 2 THEN 'Reject' ELSE 'Suspend' END,
        'Companies', CONVERT(NVARCHAR(128), v.CompanyId), N'{"VerificationStatus":0}', CONCAT(N'{"VerificationStatus":', v.Decision, N'}'),
        N'VerificationStatus', '/Admin/Companies/Review', 'POST', 1, NULL, 3, ROW_NUMBER() OVER (ORDER BY v.ReviewedAt DESC)
    FROM dbo.CompanyVerifications v JOIN #Co c ON c.Id = v.CompanyId WHERE v.ReviewedAt IS NOT NULL
    UNION ALL
    SELECT r.ReviewedAt, r.ReviewedByUserId, 'Admin', 1, 1, IIF(r.Decision = 1, 'Approve', 'Reject'), 'JobPostings', CONVERT(NVARCHAR(128), r.JobPostingId),
        N'{"Status":1}', CONCAT(N'{"Status":', IIF(r.Decision = 1, 2, 3), N'}'), N'Status', '/Admin/JobPostings/Review', 'POST', 1, NULL,
        4, ROW_NUMBER() OVER (ORDER BY r.ReviewedAt DESC)
    FROM dbo.JobPostingReviews r JOIN #P p ON p.Id = r.JobPostingId WHERE r.ReviewedAt IS NOT NULL
    UNION ALL
    SELECT h.ChangedAt, a.RecruiterUserId, 'Employer', 1, 1, 'StatusChange', 'Applications', CONVERT(NVARCHAR(128), a.AppId),
        CONCAT(N'{"CurrentStatusId":', prev.StatusId, N'}'), CONCAT(N'{"CurrentStatusId":', h.StatusId, N'}'), N'CurrentStatusId,LastStatusChangedAt',
        '/Employer/Applications/UpdateStatus', 'POST', 1, NULL, 5, ROW_NUMBER() OVER (ORDER BY h.ChangedAt DESC)
    FROM #H h JOIN #A a ON a.AppId = h.AppId JOIN #H prev ON prev.AppId = h.AppId AND prev.Step = h.Step - 1
    WHERE h.StatusId NOT IN (1, 7)
    UNION ALL
    SELECT DATEADD(MINUTE, a.Gap / 2, a.SubmittedAt), a.RecruiterUserId, 'Employer', 1, 4, IIF(a.Len % 2 = 0, 'ViewCV', 'DownloadCV'), 'CVs',
        CONVERT(NVARCHAR(128), a.CVId), NULL, NULL, NULL, CONCAT('/Employer/Applications/Cv/', a.AppId), 'GET', 1, NULL,
        6, ROW_NUMBER() OVER (ORDER BY a.SubmittedAt DESC)
    FROM #A a WHERE a.Len >= 2
) x
ORDER BY x.rn, x.Grp;

INSERT INTO dbo.AuditLogs (Id, OccurredAt, UserId, ActorRole, ActorType, Category, Action, EntityType, EntityId, OldValues, NewValues,
    ChangedColumns, IpAddress, UserAgent, RequestPath, HttpMethod, CorrelationId, Success, ErrorMessage)
SELECT dbo.SeedDemo_Uuid(x.At, CONCAT(N'audit', x.Grp, N'.', x.rn)), x.At, x.UserId, x.ActorRole, x.ActorType, x.Category, x.Action,
    x.EntityType, x.EntityId, x.OldValues, x.NewValues, x.ChangedColumns,
    CONCAT('198.51.100.', x.rn + x.Grp * 20),   -- dải IP dành cho tài liệu (RFC 5737)
    IIF(x.rn % 2 = 0, N'Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0', N'Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) Safari/604.1'),
    x.RequestPath, x.HttpMethod, REPLACE(LOWER(CONVERT(VARCHAR(36), dbo.SeedDemo_Uuid(x.At, CONCAT(N'corr', x.Grp, N'.', x.rn)))), '-', ''),
    x.Success, x.ErrorMessage
FROM #Audit x;

-- Lần đăng nhập gần nhất lấy từ nhật ký
UPDATE u SET LastLoginAt = l.LastAt
FROM dbo.Users u
JOIN (SELECT UserId, LastAt = MAX(OccurredAt) FROM dbo.AuditLogs WHERE Action = 'Login' GROUP BY UserId) l ON l.UserId = u.Id;

-- Xuất danh sách ứng viên / thống kê: 50 lần (45 của nhà tuyển dụng, 5 của admin)
INSERT INTO dbo.ExportLogs (Id, UserId, CompanyId, JobPostingId, ExportType, Format, [RowCount], FilterJson, ExportedAt)
SELECT TOP (45) dbo.SeedDemo_Uuid(x.At, CONCAT(N'export', x.n, N'.', x.k)), x.UserId, x.CompanyId, x.PostingId, 1, x.Fmt, x.Cnt,
    N'{"status":"all","sort":"score"}', x.At
FROM (SELECT p.n, k.n AS k, e.UserId, c.Id AS CompanyId, p.Id AS PostingId, ac.Cnt,
             Fmt = CAST(IIF(dbo.SeedDemo_Rand(@Seed, CONCAT(N'exf', p.n, N'.', k.n)) < 0.7, 1, 2) AS TINYINT),
             At = DATEADD(MINUTE, -k.n * 1440 - CAST(FLOOR(dbo.SeedDemo_Rand(@Seed, CONCAT(N'ext', p.n, N'.', k.n)) * 600) AS INT), @Now)
      FROM #P p
      JOIN (SELECT n, Cnt = COUNT(*), FirstAt = MIN(SubmittedAt) FROM #A GROUP BY n) ac ON ac.n = p.n
      JOIN #Emp e ON e.Ord = p.CreatorOrd
      JOIN #Co c ON c.Ord = p.CompanyOrd
      JOIN #N k ON k.n <= 10
      WHERE DATEADD(DAY, -k.n, @Now) > ac.FirstAt) x
ORDER BY x.k, x.n;

INSERT INTO dbo.ExportLogs (Id, UserId, CompanyId, JobPostingId, ExportType, Format, [RowCount], FilterJson, ExportedAt)
SELECT dbo.SeedDemo_Uuid(DATEADD(DAY, -q.n * 30, @Now), CONCAT(N'export-admin', q.n)), IIF(q.n % 2 = 0, @Admin2, @Admin1), NULL, NULL, 2,
    CAST(IIF(q.n % 2 = 0, 2, 1) AS TINYINT), 12,
    CONCAT(N'{"from":"', CONVERT(CHAR(10), DATEADD(MONTH, -6, DATEADD(DAY, -q.n * 30, @Today)), 23), N'","to":"', CONVERT(CHAR(10), DATEADD(DAY, -q.n * 30, @Today), 23), N'"}'),
    DATEADD(DAY, -q.n * 30, @Now)
FROM #N q WHERE q.n <= 5;

COMMIT TRANSACTION;

-- Tổng kết số dòng
SELECT t.name AS [Table], SUM(p.rows) AS [Rows]
FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
GROUP BY t.name ORDER BY t.name;
GO

DROP FUNCTION IF EXISTS dbo.SeedDemo_Rand;
DROP FUNCTION IF EXISTS dbo.SeedDemo_Uuid;
GO

/* =====================================================================
   PHẦN 4. QUẢNG CÁO MẪU (4 quảng cáo, lấp đủ 10 vị trí)
   - Id cố định; quảng cáo đã có thì giữ nguyên, nên chạy lại không mất chỉnh sửa hay số liệu.
   - Thời gian chạy tính theo ngày chạy script: từ 3 ngày trước đến hết 6 tháng sau.
   - Ảnh nằm trong wwwroot/images/quang-cao của ứng dụng, không dùng Cloudinary.
   - Cú Đêm English và Tiếng Trung Mây Xanh là tên giả. Highlands Coffee là thương hiệu thật,
     chỉ dùng làm ví dụ trong đồ án: không phải nội dung do thương hiệu cung cấp.
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @AdToday DATE = CAST(DATEADD(HOUR, 7, SYSUTCDATETIME()) AS DATE);   -- ngày theo giờ Việt Nam
DECLARE @AdStart DATE = DATEADD(DAY, -3, @AdToday), @AdEnd DATE = DATEADD(MONTH, 6, @AdToday);
DECLARE @NewAds TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY);

BEGIN TRANSACTION;

INSERT INTO dbo.Advertisements (Id, Format, Title, SponsorName, Description, ButtonText,
    ImageUrl, WideImageUrl, SquareImageUrl, ImageAlt, TargetUrl, StartDate, EndDate, IsEnabled)
OUTPUT inserted.Id INTO @NewAds
SELECT v.Id, v.Format, v.Title, v.SponsorName, v.Description, v.ButtonText,
    v.ImageUrl, v.WideImageUrl, v.SquareImageUrl, v.ImageAlt, v.TargetUrl, @AdStart, @AdEnd, 1
FROM (VALUES
    -- Format 1: ảnh và chữ
    (CAST('0193a000-0000-7000-8000-000000000701' AS UNIQUEIDENTIFIER), CAST(1 AS TINYINT),
        N'Tiếng Anh giao tiếp cho sinh viên', N'Cú Đêm English',
        N'Lớp tối 8 người, luyện nói cả buổi với giáo viên. Học 3 buổi mỗi tuần, có lớp trực tuyến.', N'Xem lịch khai giảng',
        N'/images/quang-cao/tieng-anh.png', NULL, NULL, NULL, N'https://example.com/tieng-anh-giao-tiep'),
    (CAST('0193a000-0000-7000-8000-000000000702' AS UNIQUEIDENTIFIER), CAST(1 AS TINYINT),
        N'Tiếng Trung cho người mới bắt đầu', N'Tiếng Trung Mây Xanh',
        N'Học từ phát âm đến HSK 2 trong 4 tháng, phù hợp với lịch học ở trường.', N'Đăng ký học thử',
        N'/images/quang-cao/tieng-trung.png', NULL, NULL, NULL, N'https://example.com/tieng-trung-co-ban'),
    -- Format 2: chỉ ảnh
    (CAST('0193a000-0000-7000-8000-000000000703' AS UNIQUEIDENTIFIER), CAST(2 AS TINYINT),
        N'Luyện thi IELTS buổi tối', N'Cú Đêm English', NULL, NULL,
        NULL, N'/images/quang-cao/ielts-ngang.png', N'/images/quang-cao/ielts-vuong.png',
        N'Cú Đêm English: luyện thi IELTS, lớp buổi tối, học thử buổi đầu miễn phí', N'https://example.com/luyen-thi-ielts'),
    (CAST('0193a000-0000-7000-8000-000000000704' AS UNIQUEIDENTIFIER), CAST(2 AS TINYINT),
        N'Hẹn học nhóm ở Highlands', N'Highlands Coffee', NULL, NULL,
        NULL, N'/images/quang-cao/highlands-ngang.png', N'/images/quang-cao/highlands-vuong.png',
        N'Highlands Coffee: hẹn học nhóm ở Highlands, cà phê, trà và bánh', N'https://www.highlandscoffee.com.vn/')
) AS v (Id, Format, Title, SponsorName, Description, ButtonText, ImageUrl, WideImageUrl, SquareImageUrl, ImageAlt, TargetUrl)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Advertisements a WHERE a.Id = v.Id);

-- Vị trí: 1-3 Trang chủ, 4-6 Danh sách việc làm, 7-9 Chi tiết việc làm, 10 Trang thông tin.
-- Vị trí 1 và 4 là dải mỏng, chỉ nhận dạng ảnh và chữ.
INSERT INTO dbo.AdvertisementPlacements (AdvertisementId, SlotCode)
SELECT n.Id, p.SlotCode
FROM (VALUES
    ('0193a000-0000-7000-8000-000000000701', 2), ('0193a000-0000-7000-8000-000000000701', 4), ('0193a000-0000-7000-8000-000000000701', 8),
    ('0193a000-0000-7000-8000-000000000702', 1), ('0193a000-0000-7000-8000-000000000702', 5), ('0193a000-0000-7000-8000-000000000702', 7),
    ('0193a000-0000-7000-8000-000000000703', 3), ('0193a000-0000-7000-8000-000000000703', 9),
    ('0193a000-0000-7000-8000-000000000704', 3), ('0193a000-0000-7000-8000-000000000704', 6), ('0193a000-0000-7000-8000-000000000704', 10)
) AS p (AdvertisementId, SlotCode)
JOIN @NewAds n ON n.Id = p.AdvertisementId;

COMMIT TRANSACTION;

DECLARE @AdCount INT = (SELECT COUNT(*) FROM @NewAds);
PRINT CONCAT(N'Quảng cáo mẫu: thêm ', @AdCount, N' quảng cáo.');
GO

PRINT N'SeedData.sql: hoàn tất.';
GO
