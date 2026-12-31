using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

// Đếm lượt xem và lượt bấm quảng cáo. Chỉ cộng vào tổng số, không lưu ai đã xem hay bấm.
// Quản trị viên xem trang công khai để kiểm tra thì không tính.
[AllowAnonymous]
public class AdsController(IAdvertisementService advertisements) : Controller
{
    private const int MaxAdsPerPage = 9;

    // GET: /quang-cao/{id} - cộng một lượt bấm rồi chuyển tới trang của đơn vị quảng cáo.
    // Cách chạy: tìm quảng cáo đang chạy -> cộng lượt bấm (trừ Admin) -> chuyển hướng; quảng cáo đã dừng thì về trang chủ.
    [HttpGet("/quang-cao/{id:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Open(Guid id)
    {
        try
        {
            string? targetUrl = await advertisements.OpenAsync(id, countClick: !User.IsInRole(AppRoles.Admin));
            // Địa chỉ do quản trị viên nhập, đã kiểm tra là http / https khi lưu
            return targetUrl == null ? RedirectToAction("Index", "LandingPage") : Redirect(targetUrl);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // POST: /quang-cao/luot-xem - wwwroot/js/promotions.js gọi khi quảng cáo đã hiện trên màn hình.
    // Gửi bằng sendBeacon nên không kèm được token; thao tác chỉ cộng số đếm nên bỏ qua kiểm tra này.
    // Cách chạy: nhận danh sách Id quảng cáo vừa hiện -> bỏ Id trùng -> cộng lượt xem -> trả 204 (không có nội dung).
    [HttpPost("/quang-cao/luot-xem")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Viewed([FromForm] List<Guid> id)
    {
        try
        {
            if (id.Count is 0 or > MaxAdsPerPage) return BadRequest();
            if (!User.IsInRole(AppRoles.Admin))
            {
                await advertisements.CountViewsAsync(id.Distinct().ToList());
            }
            return NoContent();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
