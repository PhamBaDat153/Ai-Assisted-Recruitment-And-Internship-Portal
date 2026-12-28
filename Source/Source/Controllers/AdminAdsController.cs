using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Controllers;

/// <summary>
/// Trang quản trị: quảng cáo trên các trang công khai. Nghiệp vụ nằm trong IAdvertisementService.
/// </summary>
[Authorize(Policy = "AdminOnly")]
public sealed class AdminAdsController(
    IAdvertisementService advertisements,
    ILogger<AdminAdsController> logger) : Controller
{
    // GET: /AdminAds?status=Running&q=...&area=home
    [HttpGet]
    public async Task<IActionResult> Index(AdminAdFilters filters)
    {
        if (!ModelState.IsValid || filters.Q?.Length > 100) return BadRequest();
        return View(await advertisements.SearchAsync(filters));
    }

    // GET: /AdminAds/Edit hoặc /AdminAds/Edit/{id}
    [HttpGet]
    public async Task<IActionResult> Edit(Guid? id)
    {
        AdminAdEditViewModel? form = await advertisements.CreateFormAsync(id);
        return form == null ? NotFound() : View(form);
    }

    // POST: /AdminAds/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid? id, [Bind(Prefix = "Input")] AdvertisementInput input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await advertisements.SaveAsync(id, input);
                TempData["SuccessMessage"] = id.HasValue ? "Đã lưu quảng cáo." : "Đã thêm quảng cáo.";
                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (ArgumentException ex)
            {
                // Thiếu ảnh, ảnh sai định dạng hoặc quá dung lượng
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi lưu quảng cáo {AdvertisementId}", id);
                ModelState.AddModelError(string.Empty, "Không lưu được quảng cáo lúc này. Vui lòng thử lại.");
            }
        }

        AdminAdEditViewModel? form = await advertisements.CreateFormAsync(id, input);
        return form == null ? NotFound() : View(form);
    }

    // POST: /AdminAds/SetSlotLimits - số quảng cáo hiện cùng lúc ở từng vị trí
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSlotLimits(Dictionary<byte, byte> limits)
    {
        if (!ModelState.IsValid) return BadRequest();
        try
        {
            await advertisements.SetSlotLimitsAsync(limits);
            TempData["SuccessMessage"] = "Đã lưu số lượng ở các vị trí.";
        }
        catch (ArgumentException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /AdminAds/SetEnabled - tạm dừng hoặc chạy tiếp
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEnabled(Guid id, bool isEnabled, AdminAdFilters filters)
    {
        try
        {
            await advertisements.SetEnabledAsync(id, isEnabled);
            TempData["SuccessMessage"] = isEnabled ? "Quảng cáo đã được chạy tiếp." : "Đã tạm dừng quảng cáo.";
        }
        catch (KeyNotFoundException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { status = filters.Status, q = filters.Q, area = filters.Area, page = filters.Page });
    }

    // POST: /AdminAds/Delete - xóa hẳn quảng cáo, ảnh và số liệu
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await advertisements.DeleteAsync(id);
            TempData["SuccessMessage"] = "Đã xóa quảng cáo.";
        }
        catch (KeyNotFoundException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
