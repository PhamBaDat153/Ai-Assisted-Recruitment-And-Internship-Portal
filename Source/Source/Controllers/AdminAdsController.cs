using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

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
    // Cách chạy: bộ lọc sai thì trả 400; đúng thì lấy danh sách quảng cáo theo trạng thái, từ khóa, khu vực và phân trang.
    [HttpGet]
    public async Task<IActionResult> Index(AdminAdFilters filters)
    {
        try
        {
            if (!ModelState.IsValid || filters.Q?.Length > 100) return BadRequest();
            return View(await advertisements.SearchAsync(filters));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // GET: /AdminAds/Edit hoặc /AdminAds/Edit/{id}
    // Cách chạy: có id thì nạp quảng cáo để sửa, không có id thì mở form trống; id không tồn tại trả 404.
    [HttpGet]
    public async Task<IActionResult> Edit(Guid? id)
    {
        try
        {
            AdminAdEditViewModel? form = await advertisements.CreateFormAsync(id);
            return form == null ? NotFound() : View(form);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // POST: /AdminAds/Edit
    // Cách chạy: dữ liệu hợp lệ thì lưu (kèm tải ảnh lên Cloudinary) rồi về danh sách.
    // Có lỗi thì hiện lại form, giữ nguyên nội dung đã nhập.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid? id, [Bind(Prefix = "Input")] AdvertisementInput input)
    {
        try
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
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // POST: /AdminAds/SetSlotLimits - số quảng cáo hiện cùng lúc ở từng vị trí
    // Cách chạy: nhận cặp (mã vị trí, số lượng) -> service kiểm tra không vượt sức chứa rồi lưu -> về danh sách.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSlotLimits(Dictionary<byte, byte> limits)
    {
        try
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
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // POST: /AdminAds/SetEnabled - tạm dừng hoặc chạy tiếp
    // Cách chạy: đổi cờ IsEnabled rồi quay lại đúng danh sách đang lọc.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEnabled(Guid id, bool isEnabled, AdminAdFilters filters)
    {
        try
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
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // POST: /AdminAds/Delete - xóa hẳn quảng cáo, ảnh và số liệu
    // Cách chạy: xóa bản ghi trong DB và ảnh trên Cloudinary rồi về danh sách.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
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
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
