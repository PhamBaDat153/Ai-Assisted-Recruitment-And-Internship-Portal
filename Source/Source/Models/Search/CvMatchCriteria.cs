namespace Source.Models.Search
{
    /// <summary>
    /// Điều kiện lọc việc làm "phù hợp với CV". Mỗi điều kiện null / rỗng nghĩa là không lọc theo điều kiện đó.
    /// </summary>
    public class CvMatchCriteria
    {
        // Tin phải trùng ít nhất 1 kỹ năng HOẶC 1 tag (luôn áp dụng).
        public IReadOnlyCollection<Guid> SkillIds { get; init; } = Array.Empty<Guid>();
        public IReadOnlyCollection<Guid> TagIds { get; init; } = Array.Empty<Guid>();

        // Khu vực: tin ở tỉnh này, hoặc tin làm từ xa. null = không lọc.
        public int? ProvinceCode { get; init; }

        // Cấp kinh nghiệm cao nhất tin được yêu cầu (JobPostings.ExperienceLevel). null = không lọc.
        public byte? MaxExperienceLevel { get; init; }
    }

    /// <summary>
    /// Hồ sơ dùng để lọc theo CV mặc định: dữ liệu suy ra từ CV / hồ sơ kèm lời giải thích để hiển thị.
    /// </summary>
    public class CvMatchProfile
    {
        public Guid CvId { get; init; }
        public string CvTitle { get; init; } = string.Empty;

        // Kỹ năng dò / AI trích từ CV mặc định + kỹ năng đã xác nhận trong hồ sơ.
        public HashSet<Guid> SkillIds { get; init; } = new();
        public HashSet<Guid> TagIds { get; init; } = new();

        // CV đọc được chữ nhưng chưa phân tích kỹ năng.
        public bool NeedsAnalysis { get; init; }

        // Tỉnh trong hồ sơ sinh viên (null nếu chưa khai báo).
        public int? ProvinceCode { get; init; }
        public string? ProvinceName { get; init; }

        // Cấp kinh nghiệm 1-4 (JobPostingOptionCodes.Exp*), số tháng kinh nghiệm và nguồn suy ra.
        public byte ExperienceLevel { get; init; }
        public int ExperienceMonths { get; init; }
        public bool ExperienceFromAi { get; init; }

        // Cấp kinh nghiệm cao nhất của tin mà sinh viên nên ứng tuyển.
        public byte MaxExperienceLevel { get; init; }

        public bool HasMatchingData => SkillIds.Count > 0 || TagIds.Count > 0;

        // Tạo điều kiện lọc theo các tiêu chí sinh viên đang bật.
        public CvMatchCriteria ToCriteria(bool useRegion, bool useExperience) => new()
        {
            SkillIds = SkillIds,
            TagIds = TagIds,
            ProvinceCode = useRegion ? ProvinceCode : null,
            MaxExperienceLevel = useExperience ? MaxExperienceLevel : null
        };
    }
}
