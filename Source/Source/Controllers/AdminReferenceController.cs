using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Source.Models.ViewModels;
using Source.Services;

namespace Source.Controllers;

[Authorize(Policy = "AdminOnly")]
public sealed class AdminReferenceController(AdminReferenceService reference) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? catalog, string? q, bool? active, bool? approved, int page = 1)
    {
        ReferenceCatalog? selection = FindCatalog(catalog ?? "industries");
        if (selection is null) return NotFound();
        string? keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (!ModelState.IsValid || keyword?.Length > 100) return BadRequest();

        var result = await reference.SearchAsync(selection, keyword, active, approved, page);
        return View(new AdminReferenceListViewModel(selection, result, keyword, active, approved));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string catalog, Guid? id)
    {
        ReferenceCatalog? selection = FindCatalog(catalog);
        if (selection?.IsEditable != true) return NotFound();

        var input = new AdminReferenceInput();
        if (id.HasValue)
        {
            AdminReferenceRow? row = await reference.FindAsync(selection, id.Value);
            if (row is null) return NotFound();
            input = new()
            {
                Code = row.Code,
                Name = row.Name,
                EnglishName = row.EnglishName,
                ProvinceCode = row.ProvinceCode,
                SkillCategory = row.SkillCategory ?? input.SkillCategory,
                SortOrder = row.SortOrder
            };
        }

        return View(await reference.CreateFormAsync(selection, id, input));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string catalog, Guid? id, [Bind(Prefix = "Input")] AdminReferenceInput input)
    {
        ReferenceCatalog? selection = FindCatalog(catalog);
        if (selection?.IsEditable != true) return NotFound();
        if (id.HasValue)
        {
            AdminReferenceRow? row = await reference.FindAsync(selection, id.Value);
            if (row is null) return NotFound();
            input.Code = row.Code;
            ModelState.Remove("Input.Code");
        }

        if (ModelState.IsValid)
        {
            try
            {
                await reference.SaveAsync(selection, id, input);
                TempData["SuccessMessage"] = "Đã lưu dữ liệu tham chiếu.";
                return RedirectToAction(nameof(Index), new { catalog });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Mã hoặc tên đã được sử dụng.");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        return View(await reference.CreateFormAsync(selection, id, input));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(string catalog, Guid id, bool? active, string? q, bool? filterActive, bool? approved, int page = 1)
    {
        ReferenceCatalog? selection = FindCatalog(catalog);
        if (selection?.IsEditable != true) return NotFound();
        if (!ModelState.IsValid || active is null || id == Guid.Empty) return BadRequest();

        try
        {
            await reference.SetActiveAsync(selection, id, active.Value);
            TempData["SuccessMessage"] = active.Value ? "Đã kích hoạt mục này." : "Đã ngừng sử dụng mục này.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index), new { catalog, q, active = filterActive, approved, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveSkill(Guid id, string? q, bool? active, bool? approved, int page = 1)
    {
        if (!ModelState.IsValid || id == Guid.Empty) return BadRequest();

        try
        {
            await reference.ApproveSkillAsync(id);
            TempData["SuccessMessage"] = "Đã duyệt kỹ năng.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { catalog = "skills", q, active, approved, page });
    }

    private static ReferenceCatalog? FindCatalog(string? key) => ReferenceCatalog.All.FirstOrDefault(item => item.Key == key);
}
