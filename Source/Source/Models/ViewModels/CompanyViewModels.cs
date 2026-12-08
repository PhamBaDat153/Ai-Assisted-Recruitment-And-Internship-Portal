using Microsoft.AspNetCore.Http;
using Source.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace Source.Models.ViewModels
{
    public class CompanyManageViewModel
    {
        public EmployerProfile EmployerProfile { get; set; } = null!;

        /// <summary>
        /// Tư cách thành viên hiện tại của NTD (JoinStatus = 0 Chờ duyệt hoặc 1 Đang hoạt động).
        /// Null nếu NTD chưa liên kết với công ty nào.
        /// </summary>
        public CompanyRecruiter? CurrentMembership { get; set; }

        public Company? Company { get; set; }

        // Danh mục phục vụ dropdown
        public List<Industry> Industries { get; set; } = new();
        public List<Province> Provinces { get; set; } = new();
        public List<Ward> Wards { get; set; } = new();

        // Tìm kiếm công ty có sẵn theo Mã số thuế (khi chưa có công ty)
        public string? SearchTaxId { get; set; }
        public Company? FoundCompany { get; set; }
        public bool HasSearchedTaxId { get; set; }

        // Form tạo công ty mới hoặc cập nhật thông tin công ty
        public CompanyFormInputModel CompanyForm { get; set; } = new();

        // Dành cho công ty đã tồn tại: lịch sử xác minh & quản lý nhân sự tuyển dụng
        public List<CompanyVerification> VerificationHistory { get; set; } = new();
        public List<CompanyRecruiter> ActiveMembers { get; set; } = new();
        public List<CompanyRecruiter> PendingRequests { get; set; } = new();
    }

    public class CompanyFormInputModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên tiếng Việt của công ty.")]
        [StringLength(255)]
        public string NameVi { get; set; } = string.Empty;

        [StringLength(255)]
        public string? NameEn { get; set; }

        [StringLength(100)]
        public string? ShortName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã số thuế.")]
        [StringLength(20)]
        public string TaxIdentificationNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngành nghề.")]
        public Guid IndustryId { get; set; }

        [Range(1, 6, ErrorMessage = "Vui lòng chọn quy mô nhân sự.")]
        public byte CompanySize { get; set; } = 2;

        [Required(ErrorMessage = "Vui lòng nhập email liên hệ của công ty.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại công ty.")]
        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Website { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Tỉnh/Thành phố.")]
        public int ProvinceCode { get; set; }

        public int? WardCode { get; set; }

        [StringLength(255)]
        public string? StreetAddress { get; set; }

        public string? CurrentLogoUrl { get; set; }

        public IFormFile? LogoFile { get; set; }
    }
}