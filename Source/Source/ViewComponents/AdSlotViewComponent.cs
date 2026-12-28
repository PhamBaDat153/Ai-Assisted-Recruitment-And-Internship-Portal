using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.ViewComponents;

/// <summary>
/// Một vị trí quảng cáo trên trang công khai: @await Component.InvokeAsync("AdSlot", new { code = 1 }).
/// Không có quảng cáo thì không in gì ra. cssClass là lớp bọc ngoài để canh lề theo từng trang.
/// </summary>
public sealed class AdSlotViewComponent(IAdvertisementService advertisements, ILogger<AdSlotViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(byte code, string? cssClass = null)
    {
        AdPosition position = AdPositions.Find(code) ?? throw new ArgumentOutOfRangeException(nameof(code));
        try
        {
            IReadOnlyList<Advertisement> ads = await advertisements.GetForSlotAsync(code);
            return ads.Count == 0 ? Content(string.Empty) : View(new AdSlotViewModel(position, ads, cssClass));
        }
        catch (Exception ex)
        {
            // Quảng cáo là phần phụ: lỗi ở đây (ví dụ CSDL chưa có bảng quảng cáo) không được làm hỏng cả trang.
            logger.LogError(ex, "Không tải được quảng cáo cho vị trí {SlotCode}", code);
            return Content(string.Empty);
        }
    }
}
