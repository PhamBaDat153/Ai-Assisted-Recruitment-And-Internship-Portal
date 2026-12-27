using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Models.ViewModels;

public sealed record ReferenceCatalog(string Key, string Label, int CodeLimit, int NameLimit, bool CodeRequired = false, bool EnglishRequired = false)
{
    public static IReadOnlyList<ReferenceCatalog> All { get; } =
    [
        new("industries", "Lĩnh vực", 30, 150, true, true),
        new("universities", "Trường đại học", 20, 255, true),
        new("majors", "Ngành học", 20, 200),
        new("skills", "Kỹ năng", 0, 100),
        new("tags", "Tag tuyển dụng", 30, 100, true, true),
        new("provinces", "Tỉnh / thành phố", 0, 0),
        new("wards", "Phường / xã", 0, 0)
    ];

    public bool IsEditable => NameLimit > 0;
}

public sealed class AdminReferenceRow
{
    public Guid? Id { get; init; }
    public string? Code { get; init; }
    public string Name { get; init; } = "";
    public string? EnglishName { get; init; }
    public string? Note { get; init; }
    public bool IsActive { get; init; }
    public bool? IsApproved { get; init; }
    public byte? SkillCategory { get; init; }
    public int? ProvinceCode { get; init; }
    public short SortOrder { get; init; }

    public static string SkillCategoryLabel(byte category) => category switch
    {
        SkillCategories.Technical => "Kỹ thuật",
        SkillCategories.Soft => "Kỹ năng mềm",
        SkillCategories.Language => "Ngoại ngữ",
        SkillCategories.Tool => "Công cụ",
        _ => "Chưa xác định"
    };
}

public sealed record AdminReferenceListViewModel(
    ReferenceCatalog Catalog, PagedResult<AdminReferenceRow> Results, string? Keyword, bool? Active, bool? Approved);

public sealed class AdminReferenceInput
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? EnglishName { get; set; }
    public int? ProvinceCode { get; set; }
    public byte SkillCategory { get; set; } = SkillCategories.Technical;
    public short SortOrder { get; set; }
}

public sealed record AdminReferenceEditViewModel(
    ReferenceCatalog Catalog, Guid? Id, AdminReferenceInput Input, IReadOnlyList<Province> Provinces);
