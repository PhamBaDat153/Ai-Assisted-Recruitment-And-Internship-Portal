using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Services;

public sealed class AdminReferenceService(
    AppDbContext db,
    IIndustryService industries,
    IUniversityService universities,
    IMajorService majors,
    ISkillService skills,
    IRecruitmentTagService tags)
{
    // Tìm trong một danh mục theo từ khóa, trạng thái dùng, trạng thái duyệt (chỉ kỹ năng); mỗi trang 30 dòng.
    public Task<PagedResult<AdminReferenceRow>> SearchAsync(
        ReferenceCatalog catalog, string? keyword, bool? active, bool? approved, int page)
    {
        IQueryable<AdminReferenceRow> rows = Query(catalog);
        if (keyword is not null)
            rows = rows.Where(row => row.Name.Contains(keyword) || row.Code!.Contains(keyword) ||
                row.EnglishName!.Contains(keyword) || row.Note!.Contains(keyword));
        if (active.HasValue) rows = rows.Where(row => row.IsActive == active);
        if (approved.HasValue && catalog.Key == "skills")
            rows = rows.Where(row => row.IsApproved == approved);

        return PagedResult<AdminReferenceRow>.LoadAsync(
            rows.OrderBy(row => row.SortOrder).ThenBy(row => row.Name).ThenBy(row => row.Code).ThenBy(row => row.Id), page, 30);
    }

    // Lấy một mục theo Id trong danh mục đã chọn.
    public Task<AdminReferenceRow?> FindAsync(ReferenceCatalog catalog, Guid id) =>
        Query(catalog).FirstOrDefaultAsync(row => row.Id == id);

    // Chuẩn bị form sửa; chỉ danh mục trường đại học cần thêm danh sách tỉnh.
    public async Task<AdminReferenceEditViewModel> CreateFormAsync(ReferenceCatalog catalog, Guid? id, AdminReferenceInput input)
    {
        List<Province> provinces = catalog.Key == "universities"
            ? await db.Provinces.AsNoTracking()
                .Where(item => item.IsActive || item.Code == input.ProvinceCode)
                .OrderBy(item => item.Name).ToListAsync()
            : [];
        return new(catalog, id, input, provinces);
    }

    // Lưu một mục. Cách chạy: kiểm tra tên, tên tiếng Anh, mã theo giới hạn của danh mục
    // -> giao cho service của đúng danh mục thêm mới hoặc cập nhật.
    public async Task SaveAsync(ReferenceCatalog catalog, Guid? id, AdminReferenceInput input)
    {
        string name = input.Name?.Trim() ?? "";
        string? english = TextHelper.TrimOrNull(input.EnglishName);
        string? code = TextHelper.TrimOrNull(input.Code);
        if (name.Length == 0 || name.Length > catalog.NameLimit)
            throw new ArgumentException($"Tên phải có từ 1 đến {catalog.NameLimit} ký tự.");
        if (catalog.Key != "skills" && ((catalog.EnglishRequired && english is null) || english?.Length > catalog.NameLimit))
            throw new ArgumentException($"Kiểm tra tên tiếng Anh, tối đa {catalog.NameLimit} ký tự.");
        if (!id.HasValue && catalog.CodeLimit > 0 &&
            ((catalog.CodeRequired && code is null) || code?.Length > catalog.CodeLimit ||
             code?.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-' or '.')) == true))
            throw new ArgumentException($"Kiểm tra mã, tối đa {catalog.CodeLimit} ký tự và dùng chữ không dấu, chữ số, dấu gạch hoặc dấu chấm.");

        switch (catalog.Key)
        {
            case "industries":
                if (id.HasValue) await industries.UpdateAsync(id.Value, name, english!);
                else await industries.CreateAsync(code!, name, english!);
                break;
            case "universities":
                if (input.ProvinceCode.HasValue && !await db.Provinces.AnyAsync(item => item.Code == input.ProvinceCode))
                    throw new ArgumentException("Tỉnh hoặc thành phố đã chọn không hợp lệ.");
                if (id.HasValue) await universities.UpdateAsync(id.Value, name, english, input.ProvinceCode);
                else await universities.CreateAsync(code!, name, english, input.ProvinceCode);
                break;
            case "majors":
                if (id.HasValue) await majors.UpdateAsync(id.Value, name, english);
                else await majors.CreateAsync(code, name, english);
                break;
            case "skills":
                await skills.SaveForAdminAsync(id, name, input.SkillCategory);
                break;
            case "tags":
                if (input.SortOrder < 0) throw new ArgumentException("Thứ tự hiển thị phải từ 0 trở lên.");
                await tags.SaveForAdminAsync(id, code, name, english!, input.SortOrder);
                break;
            default:
                throw new ArgumentException("Danh mục này chỉ dùng để tra cứu.");
        }
    }

    // Bật / tắt một mục bằng service của đúng danh mục.
    public Task SetActiveAsync(ReferenceCatalog catalog, Guid id, bool isActive) => catalog.Key switch
    {
        "industries" => industries.SetActiveAsync(id, isActive),
        "universities" => universities.SetActiveAsync(id, isActive),
        "majors" => majors.SetActiveAsync(id, isActive),
        "skills" => skills.SetActiveAsync(id, isActive),
        "tags" => tags.SetActiveAsync(id, isActive),
        _ => throw new ArgumentException("Danh mục này chỉ dùng để tra cứu.")
    };

    // Duyệt kỹ năng; kỹ năng đã ngừng dùng phải kích hoạt lại trước.
    public async Task ApproveSkillAsync(Guid id)
    {
        Skill skill = await skills.GetByIdAsync(id) ?? throw new KeyNotFoundException("Không tìm thấy kỹ năng.");
        if (!skill.IsActive) throw new InvalidOperationException("Hãy kích hoạt kỹ năng trước khi duyệt.");
        await skills.ApproveAsync(id);
    }

    // Đưa bảy bảng danh mục về cùng một dạng dòng để dùng chung màn hình tìm kiếm. Chưa chạy SQL, nơi gọi lọc tiếp.
    private IQueryable<AdminReferenceRow> Query(ReferenceCatalog catalog) => catalog.Key switch
    {
        "industries" => db.Industries.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = item.Id, Code = item.Code, Name = item.NameVi, EnglishName = item.NameEn, IsActive = item.IsActive,
            Note = null, SortOrder = 0
        }),
        "universities" => db.Universities.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = item.Id, Code = item.Code, Name = item.NameVi, EnglishName = item.NameEn, IsActive = item.IsActive,
            ProvinceCode = item.ProvinceCode, Note = item.ProvinceCodeNavigation == null ? null : item.ProvinceCodeNavigation.Name,
            SortOrder = 0
        }),
        "majors" => db.Majors.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = item.Id, Code = item.Code, Name = item.NameVi, EnglishName = item.NameEn, IsActive = item.IsActive,
            Note = null, SortOrder = 0
        }),
        "skills" => db.Skills.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = item.Id, Code = null, Name = item.Name, EnglishName = null, IsActive = item.IsActive,
            IsApproved = item.IsApproved, SkillCategory = item.Category, Note = null, SortOrder = 0
        }),
        "tags" => db.RecruitmentTags.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = item.Id, Code = item.Code, Name = item.NameVi, EnglishName = item.NameEn, IsActive = item.IsActive,
            Note = null, SortOrder = item.SortOrder
        }),
        "provinces" => db.Provinces.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = null, Code = item.Code.ToString(), Name = item.Name, EnglishName = null, Note = item.DivisionType, IsActive = item.IsActive,
            SortOrder = 0
        }),
        "wards" => db.Wards.AsNoTracking().Select(item => new AdminReferenceRow
        {
            Id = null, Code = item.Code.ToString(), Name = item.Name, EnglishName = null, Note = item.ProvinceCodeNavigation.Name,
            IsActive = item.IsActive, SortOrder = 0
        }),
        _ => throw new ArgumentException("Không tìm thấy danh mục.")
    };
}
