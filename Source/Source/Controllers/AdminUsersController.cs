using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.ViewModels;
using Source.Services;

namespace Source.Controllers;

[Authorize(Policy = "AdminOnly")]
public sealed class AdminUsersController(AdminUserService users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? role, byte? status, int page = 1)
    {
        string? keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (keyword?.Length > 100 || !ModelState.IsValid ||
            role is not (null or "" or AppRoles.Student or AppRoles.Employer or AppRoles.Admin) ||
            status is > AccountStatuses.Deactivated)
            return BadRequest();

        role = string.IsNullOrEmpty(role) ? null : role;
        var result = await users.SearchAsync(keyword, role, status, page);
        return View(new AdminUserListViewModel(result, keyword, role, status));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSuspended(Guid id, bool? suspend, string? q, string? role, byte? status, int page = 1)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid adminId)) return Forbid();
        if (!ModelState.IsValid || suspend is null || id == Guid.Empty) return BadRequest();

        try
        {
            bool changed = await users.SetSuspendedAsync(id, adminId, suspend.Value);
            TempData["SuccessMessage"] = !changed ? "Tài khoản đã ở trạng thái này." :
                suspend.Value ? "Đã đình chỉ tài khoản." : "Đã khôi phục tài khoản.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { q, role, status, page });
    }
}
