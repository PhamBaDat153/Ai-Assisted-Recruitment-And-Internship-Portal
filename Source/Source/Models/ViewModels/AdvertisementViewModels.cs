using System.ComponentModel.DataAnnotations;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Models.ViewModels
{
    // Trạng thái tính từ ngày chạy và công tắc tạm dừng, không lưu trong CSDL.
    public enum AdStatus { Running, Upcoming, Paused, Ended }

    // ===== Trang công khai =====

    public sealed record AdSlotViewModel(AdPosition Position, IReadOnlyList<Advertisement> Ads, string? CssClass);

    // IsPreview: xem trước trong form quản trị, liên kết không hoạt động và không đếm lượt xem.
    public sealed record AdItemViewModel(Advertisement Ad, bool IsPreview = false);

    // ===== Trang quản trị =====

    public sealed class AdminAdFilters
    {
        public AdStatus? Status { get; set; }
        public string? Q { get; set; }
        // Khóa trang trong AdPages; trống = tất cả vị trí.
        public string? Area { get; set; }
        public int Page { get; set; } = 1;

        public Dictionary<string, string> ToRouteValues() => new()
        {
            ["status"] = Status?.ToString() ?? "",
            ["q"] = Q ?? "",
            ["area"] = Area ?? ""
        };
    }

    // Một vị trí và các quảng cáo đang chạy ở đó (đã bỏ quảng cáo không hợp dạng của vị trí).
    public sealed record AdSlotOverview(byte Code, int MaxVisible, IReadOnlyList<Advertisement> RunningAds);

    public sealed record AdminAdRow(Advertisement Ad, AdStatus Status);

    public sealed record AdminAdListViewModel(
        AdminAdFilters Filters,
        PagedResult<Advertisement> Results,
        IReadOnlyList<AdminAdRow> Rows,
        IReadOnlyDictionary<AdStatus, int> Counts,
        IReadOnlyDictionary<byte, AdSlotOverview> Slots,
        DateOnly Today);

    public sealed class AdminAdEditViewModel
    {
        public Guid? Id { get; init; }
        public required AdvertisementInput Input { get; init; }

        // Ảnh đang lưu (null khi thêm mới).
        public string? ImageUrl { get; init; }
        public string? WideImageUrl { get; init; }
        public string? SquareImageUrl { get; init; }

        // Ghi chú cho từng vị trí: đang tắt, hoặc đã đủ quảng cáo nên sẽ thay phiên.
        public required IReadOnlyDictionary<byte, string> SlotNotes { get; init; }
    }

    public sealed class AdvertisementInput : IValidatableObject
    {
        public byte Format { get; set; } = AdFormats.Mixed;

        [Display(Name = "Tiêu đề")]
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề hoặc tên quảng cáo.")]
        [StringLength(60, ErrorMessage = "Tiêu đề tối đa {1} ký tự.")]
        public string? Title { get; set; }

        [Display(Name = "Đơn vị quảng cáo")]
        [Required(ErrorMessage = "Vui lòng nhập đơn vị quảng cáo.")]
        [StringLength(80, ErrorMessage = "Đơn vị quảng cáo tối đa {1} ký tự.")]
        public string? SponsorName { get; set; }

        [Display(Name = "Mô tả ngắn")]
        [StringLength(120, ErrorMessage = "Mô tả ngắn tối đa {1} ký tự.")]
        public string? Description { get; set; }

        [Display(Name = "Chữ trên nút")]
        [StringLength(24, ErrorMessage = "Chữ trên nút tối đa {1} ký tự.")]
        public string? ButtonText { get; set; }

        [Display(Name = "Mô tả ảnh")]
        [StringLength(120, ErrorMessage = "Mô tả ảnh tối đa {1} ký tự.")]
        public string? ImageAlt { get; set; }

        [Display(Name = "Liên kết khi bấm")]
        [Required(ErrorMessage = "Vui lòng nhập liên kết khi bấm.")]
        [StringLength(500, ErrorMessage = "Liên kết tối đa {1} ký tự.")]
        public string? TargetUrl { get; set; }

        [Display(Name = "Từ ngày")]
        [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
        public DateOnly? StartDate { get; set; }

        [Display(Name = "Đến hết ngày")]
        [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
        public DateOnly? EndDate { get; set; }

        public bool IsEnabled { get; set; } = true;

        // Mã các vị trí được chọn (1-10).
        public List<byte> SlotCodes { get; set; } = new();

        public IFormFile? ImageFile { get; set; }
        public IFormFile? WideImageFile { get; set; }
        public IFormFile? SquareImageFile { get; set; }

        // Vị trí thật sự dùng được: đúng mã, và dải mỏng không nhận dạng chỉ ảnh.
        public List<byte> UsableSlotCodes() => SlotCodes.Distinct()
            .Where(code => AdPositions.Find(code) is { } position && (Format == AdFormats.Mixed || !position.IsStrip))
            .Order().ToList();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Format is not (AdFormats.Mixed or AdFormats.Image))
            {
                yield return new ValidationResult("Vui lòng chọn dạng quảng cáo.", new[] { nameof(Format) });
            }
            if (Format == AdFormats.Mixed)
            {
                if (string.IsNullOrWhiteSpace(Description))
                {
                    yield return new ValidationResult("Vui lòng nhập mô tả ngắn.", new[] { nameof(Description) });
                }
                if (string.IsNullOrWhiteSpace(ButtonText))
                {
                    yield return new ValidationResult("Vui lòng nhập chữ trên nút.", new[] { nameof(ButtonText) });
                }
            }
            else if (string.IsNullOrWhiteSpace(ImageAlt))
            {
                yield return new ValidationResult("Vui lòng nhập mô tả ảnh.", new[] { nameof(ImageAlt) });
            }

            if (!string.IsNullOrWhiteSpace(TargetUrl)
                && (!Uri.TryCreate(TargetUrl.Trim(), UriKind.Absolute, out Uri? uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
            {
                yield return new ValidationResult("Liên kết phải bắt đầu bằng https:// hoặc http://.", new[] { nameof(TargetUrl) });
            }
            if (StartDate > EndDate)
            {
                yield return new ValidationResult("Ngày kết thúc phải từ ngày bắt đầu trở đi.", new[] { nameof(EndDate) });
            }
            if (UsableSlotCodes().Count == 0)
            {
                yield return new ValidationResult(
                    SlotCodes.Count > 0 ? "Dạng Chỉ ảnh không hiện được ở dải mỏng. Vui lòng chọn thêm vị trí khác." : "Vui lòng chọn ít nhất một vị trí.",
                    new[] { nameof(SlotCodes) });
            }
        }
    }
}
