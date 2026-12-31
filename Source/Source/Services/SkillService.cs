using Source.Models.Entities;
using Source.Constants;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ISkillService.
    /// </summary>
    public class SkillService : ISkillService
    {
        private const int SearchLimit = 20;

        private readonly ISkillRepository _skillRepository;

        public SkillService(ISkillRepository skillRepository)
        {
            _skillRepository = skillRepository;
        }

        // Tìm kỹ năng theo từ khóa.
        public async Task<List<Skill>> SearchAsync(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return new List<Skill>();
            }

            // So sánh trên tên đã chuẩn hóa nên phải chuẩn hóa cả từ khóa.
            string normalizedKeyword = NormalizeName(keyword);
            List<Skill> skills = await _skillRepository.SearchAsync(normalizedKeyword, SearchLimit);
            return skills;
        }

        // Lấy kỹ năng theo Id.
        public async Task<Skill?> GetByIdAsync(Guid id)
        {
            Skill? skill = await _skillRepository.GetByIdAsync(id);
            return skill;
        }

        // Lấy hoặc tạo kỹ năng.
        public async Task<Skill> GetOrCreateAsync(string name, byte category)
        {
            // Bước 1: kiểm tra dữ liệu đầu vào.
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Tên kỹ năng không được để trống.");
            }
            if (category < 1 || category > 4)
            {
                throw new ArgumentException("Nhóm kỹ năng không hợp lệ.");
            }

            // Bước 2: tìm theo tên chuẩn hóa ("  react " và "React" được coi là cùng một kỹ năng).
            string normalizedName = NormalizeName(name);
            Skill? existingSkill = await _skillRepository.GetByNormalizedNameAsync(normalizedName);
            if (existingSkill != null)
            {
                return existingSkill;
            }

            // Bước 3: chưa có thì tạo mới. IsApproved mặc định là false (DB DEFAULT 0) -> chờ duyệt.
            Skill newSkill = new Skill();
            newSkill.Name = name.Trim();
            newSkill.NormalizedName = normalizedName;
            newSkill.Category = category;

            await _skillRepository.AddAsync(newSkill);
            await _skillRepository.SaveChangesAsync();
            return newSkill;
        }

        // Lấy các kỹ năng chờ duyệt.
        public async Task<List<Skill>> GetPendingApprovalAsync()
        {
            List<Skill> skills = await _skillRepository.GetPendingApprovalAsync();
            return skills;
        }

        // Duyệt kỹ năng.
        public async Task ApproveAsync(Guid id)
        {
            Skill? skill = await _skillRepository.GetByIdAsync(id);
            if (skill == null)
            {
                throw new KeyNotFoundException("Không tìm thấy kỹ năng.");
            }

            skill.IsApproved = true;
            await _skillRepository.SaveChangesAsync();
        }

        // Admin thêm hoặc sửa kỹ năng: kiểm tra tên, nhóm và trùng tên. Kỹ năng Admin tạo được duyệt sẵn.
        public async Task SaveForAdminAsync(Guid? id, string name, byte category)
        {
            string normalizedName = NormalizeName(name);
            if (normalizedName.Length is < 1 or > 100 || category is < SkillCategories.Technical or > SkillCategories.Tool)
                throw new ArgumentException("Tên hoặc nhóm kỹ năng không hợp lệ.");

            Skill? duplicate = await _skillRepository.GetByNormalizedNameAsync(normalizedName);
            if (duplicate is not null && duplicate.Id != id)
                throw new InvalidOperationException("Tên kỹ năng đã tồn tại.");

            Skill skill = id.HasValue
                ? await _skillRepository.GetByIdAsync(id.Value) ?? throw new KeyNotFoundException("Không tìm thấy kỹ năng.")
                : new Skill { IsActive = true, IsApproved = true };
            skill.Name = name.Trim();
            skill.NormalizedName = normalizedName;
            skill.Category = category;

            if (!id.HasValue) await _skillRepository.AddAsync(skill);
            await _skillRepository.SaveChangesAsync();
        }

        // Bật / tắt trạng thái hoạt động.
        public async Task SetActiveAsync(Guid id, bool isActive)
        {
            Skill? skill = await _skillRepository.GetByIdAsync(id);
            if (skill == null)
            {
                throw new KeyNotFoundException("Không tìm thấy kỹ năng.");
            }

            skill.IsActive = isActive;
            await _skillRepository.SaveChangesAsync();
        }

        // Hàm phụ: chuẩn hóa tên kỹ năng (bỏ khoảng trắng thừa, viết hoa), khớp với dữ liệu mẫu trong DB.
        private static string NormalizeName(string name)
        {
            return name.Trim().ToUpperInvariant();
        }
    }
}
