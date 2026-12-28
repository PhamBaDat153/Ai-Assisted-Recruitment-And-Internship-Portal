using System.Collections.Generic;

namespace Source.Models.Entities;

/// <summary>Vị trí quảng cáo (mã 1-10, xem Constants/AdPositions.cs).</summary>
public partial class AdSlot
{
    public byte Code { get; set; }

    /// <summary>Số quảng cáo hiện cùng lúc; 0 = tắt vị trí.</summary>
    public byte MaxVisible { get; set; }

    public virtual ICollection<AdvertisementPlacement> Placements { get; set; } = new List<AdvertisementPlacement>();
}
