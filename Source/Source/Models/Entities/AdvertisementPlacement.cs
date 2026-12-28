using System;

namespace Source.Models.Entities;

/// <summary>Quảng cáo được chọn cho một vị trí.</summary>
public partial class AdvertisementPlacement
{
    public Guid AdvertisementId { get; set; }

    public byte SlotCode { get; set; }

    public virtual Advertisement Advertisement { get; set; } = null!;

    public virtual AdSlot Slot { get; set; } = null!;
}
