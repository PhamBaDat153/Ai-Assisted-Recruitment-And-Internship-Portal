using System;
using System.Collections.Generic;

namespace Source.Models.Entities;

/// <summary>Quảng cáo trên các trang công khai, do quản trị viên tạo.</summary>
public partial class Advertisement
{
    public Guid Id { get; set; }

    /// <summary>1 Ảnh và chữ, 2 Chỉ ảnh (AdFormats).</summary>
    public byte Format { get; set; }

    public string Title { get; set; } = null!;

    public string SponsorName { get; set; } = null!;

    public string? Description { get; set; }

    public string? ButtonText { get; set; }

    public string? ImageUrl { get; set; }

    public string? WideImageUrl { get; set; }

    public string? SquareImageUrl { get; set; }

    public string? ImageAlt { get; set; }

    public string TargetUrl { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public bool IsEnabled { get; set; }

    public int ViewCount { get; set; }

    public int ClickCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<AdvertisementPlacement> Placements { get; set; } = new List<AdvertisementPlacement>();
}
