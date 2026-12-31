using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ICvSkillExtractor bằng so khớp từ điển.
    ///
    /// Cách làm: với mỗi kỹ năng đang hoạt động, sinh ra các "cụm từ dò" (tên chính, tên gọi khác,
    /// biến thể không dấu...) rồi tìm trong văn bản CV với ranh giới từ, để "Java" không khớp nhầm
    /// "JavaScript" và "C" không khớp nhầm "C#". Mỗi kỹ năng chỉ lấy cụm từ cho độ tin cậy cao nhất.
    /// </summary>
    public class CvSkillExtractor(ISkillRepository skillRepository) : ICvSkillExtractor
    {
        public string ModelVersion => "keyword-dict-v1";

        // Số ký tự lấy hai bên chỗ khớp để làm đoạn trích dẫn (cột EvidenceText tối đa 500 ký tự).
        private const int EvidenceRadius = 60;
        private const int EvidenceMaxLength = 500;

        // Tên gọi khác của kỹ năng, khóa là Skills.NormalizedName (viết hoa).
        private static readonly Dictionary<string, string[]> Aliases = new(StringComparer.Ordinal)
        {
            ["C#"] = ["CSharp", "C Sharp"],
            ["ASP.NET CORE"] = ["ASP.NET", ".NET Core", "ASP NET Core"],
            ["SQL SERVER"] = ["MSSQL", "MS SQL", "Microsoft SQL Server"],
            ["JAVASCRIPT"] = ["JS", "ES6"],
            ["REACT"] = ["ReactJS", "React.js"],
            ["GO"] = ["Golang", "Go lang"],
            ["POSTGRESQL"] = ["Postgres"],
            ["MONGODB"] = ["Mongo"],
            ["ENTITY FRAMEWORK CORE"] = ["EF Core", "Entity Framework"],
            ["REST API"] = ["RESTful", "RESTful API"],
            ["CI/CD"] = ["CICD", "CI CD"],
            ["LẬP TRÌNH HƯỚNG ĐỐI TƯỢNG"] = ["OOP", "Object-Oriented Programming", "Object Oriented Programming"],
            ["CẤU TRÚC DỮ LIỆU VÀ GIẢI THUẬT"] = ["Data Structures and Algorithms", "Cấu trúc dữ liệu & giải thuật", "DSA"],
            ["KIỂM THỬ PHẦN MỀM"] = ["Software Testing", "Manual Testing", "Tester"],
            ["KIỂM THỬ TỰ ĐỘNG"] = ["Automation Testing", "Automation Test", "Test tự động"],
            ["AN NINH MẠNG"] = ["Cyber Security", "Cybersecurity", "Bảo mật mạng"],
            ["PHÂN TÍCH DỮ LIỆU"] = ["Data Analysis", "Data Analytics", "Data Analyst"],
            ["XỬ LÝ NGÔN NGỮ TỰ NHIÊN"] = ["NLP", "Natural Language Processing"],
            ["THỊ GIÁC MÁY TÍNH"] = ["Computer Vision"],
            ["THỐNG KÊ"] = ["Statistics"],
            ["THIẾT KẾ UI/UX"] = ["UI/UX", "UX/UI", "UI UX", "UX Design", "UI Design"],
            ["THIẾT KẾ ĐỒ HỌA"] = ["Graphic Design", "Thiết kế đồ hoạ"],
            ["DỰNG VIDEO"] = ["Video Editing", "Edit video"],
            ["VIẾT NỘI DUNG"] = ["Copywriting", "Content Writing"],
            ["QUẢN LÝ MẠNG XÃ HỘI"] = ["Social Media Management", "Social Media"],
            ["NGHIÊN CỨU THỊ TRƯỜNG"] = ["Market Research"],
            ["QUAN HỆ CÔNG CHÚNG"] = ["Public Relations"],
            ["TỔ CHỨC SỰ KIỆN"] = ["Event Management", "Event Planning"],
            ["BÁN HÀNG"] = ["Sales"],
            ["PHÂN TÍCH NGHIỆP VỤ"] = ["Business Analysis", "Business Analyst"],
            ["QUẢN LÝ DỰ ÁN"] = ["Project Management"],
            ["TUYỂN DỤNG"] = ["Recruitment"],
            ["QUẢN TRỊ NHÂN SỰ"] = ["Human Resource Management", "HR Management"],
            ["THƯƠNG MẠI ĐIỆN TỬ"] = ["E-commerce", "Ecommerce"],
            ["QUẢN LÝ CHUỖI CUNG ỨNG"] = ["Supply Chain Management", "Supply Chain"],
            ["QUẢN LÝ CHẤT LƯỢNG QA/QC"] = ["QA/QC", "Quality Control", "Quality Assurance"],
            ["VISUAL STUDIO CODE"] = ["VS Code", "VSCode"],
            ["MICROSOFT AZURE"] = ["Azure"],
            ["ADOBE PHOTOSHOP"] = ["Photoshop"],
            ["ADOBE ILLUSTRATOR"] = ["Illustrator"],
            ["ADOBE PREMIERE PRO"] = ["Premiere Pro", "Premiere"],
            ["MICROSOFT EXCEL"] = ["Excel", "MS Excel"],
            ["MICROSOFT WORD"] = ["MS Word"],
            ["MICROSOFT POWERPOINT"] = ["PowerPoint", "MS PowerPoint"],
            ["GIẢI QUYẾT VẤN ĐỀ"] = ["Problem Solving", "Problem-solving"],
            ["TƯ DUY PHẢN BIỆN"] = ["Critical Thinking"],
            ["QUẢN LÝ THỜI GIAN"] = ["Time Management"],
            ["THUYẾT TRÌNH"] = ["Presentation skills", "Presentation"],
            ["LÃNH ĐẠO"] = ["Leadership"],
            ["TỰ HỌC"] = ["Self-learning", "Self learning", "Self-study"],
            ["CHỊU ĐƯỢC ÁP LỰC"] = ["Chịu áp lực", "Work under pressure", "Working under pressure"],
            ["SÁNG TẠO"] = ["Creativity", "Creative"],
            ["ĐÀM PHÁN"] = ["Negotiation"],
            ["CHĂM SÓC KHÁCH HÀNG"] = ["Customer Service", "Customer Care"],
            ["CẨN THẬN, TỈ MỈ"] = ["Cẩn thận", "Tỉ mỉ", "Attention to detail"],
            ["GIAO TIẾP"] = ["Communication skills", "Communication"],
            ["LÀM VIỆC NHÓM"] = ["Teamwork", "Team work", "Làm việc theo nhóm"],
            ["TIẾNG ANH"] = ["English", "IELTS", "TOEIC", "TOEFL"],
            ["TIẾNG NHẬT"] = ["Japanese", "JLPT"],
            ["TIẾNG HÀN"] = ["Korean", "TOPIK"],
            ["TIẾNG TRUNG"] = ["Chinese", "HSK"],
            ["TIẾNG PHÁP"] = ["French", "DELF"],
            ["TIẾNG ĐỨC"] = ["German"],
        };

        // Tên chính quá dễ nhầm với từ thường (ví dụ "Go" trong "Go Vap"): chỉ dò bằng tên gọi khác.
        private static readonly HashSet<string> AliasOnlyNames = new(StringComparer.Ordinal) { "GO" };

        // Cụm từ ngắn viết hoa dễ trùng từ thường khi bỏ qua hoa/thường: bắt buộc khớp đúng chữ hoa.
        private static readonly HashSet<string> CaseSensitiveTerms = new(StringComparer.Ordinal) { "SAP", "DSA", "HSK", "DELF" };

        // Dò từng kỹ năng trong danh mục xem có xuất hiện trong CV không, kết quả chắc chắn hơn xếp trước.
        public async Task<List<CVParsedSkill>> ExtractAsync(string? cvText)
        {
            if (string.IsNullOrWhiteSpace(cvText))
            {
                return new List<CVParsedSkill>();
            }

            // PDF đôi khi trả chữ tiếng Việt ở dạng tổ hợp (NFD); chuẩn về NFC để so với tên kỹ năng.
            string text = cvText.Normalize(NormalizationForm.FormC);
            List<Skill> skills = await skillRepository.GetActiveAsync();

            List<CVParsedSkill> results = new List<CVParsedSkill>();
            foreach (Skill skill in skills)
            {
                SkillMatch? match = FindBestMatch(text, skill);
                if (match == null)
                {
                    continue;
                }

                CVParsedSkill parsed = new CVParsedSkill();
                parsed.SkillId = skill.Id;
                parsed.Confidence = match.Confidence;
                parsed.EvidenceText = match.Evidence;
                results.Add(parsed);
            }

            return results.OrderByDescending(item => item.Confidence).ToList();
        }

        // ===== Hàm phụ =====

        private sealed record SkillMatch(decimal Confidence, string Evidence);

        // Một cụm từ dò kèm độ tin cậy gốc (tên chính cao hơn tên gọi khác / biến thể).
        private sealed record SearchTerm(string Text, decimal BaseConfidence);

        // Tìm cụm từ khớp tốt nhất của một kỹ năng trong văn bản.
        private static SkillMatch? FindBestMatch(string text, Skill skill)
        {
            SkillMatch? best = null;
            foreach (SearchTerm term in BuildTerms(skill))
            {
                MatchCollection matches = BuildPattern(term.Text).Matches(text);
                if (matches.Count == 0)
                {
                    continue;
                }

                // Xuất hiện nhiều lần thì chắc chắn hơn: +0,05 mỗi lần lặp, tối đa +0,10.
                decimal confidence = Math.Min(0.95m, term.BaseConfidence + 0.05m * Math.Min(matches.Count - 1, 2));
                if (best == null || confidence > best.Confidence)
                {
                    best = new SkillMatch(confidence, BuildEvidence(text, matches[0]));
                }
            }
            return best;
        }

        // Sinh danh sách cụm từ dò cho một kỹ năng.
        private static List<SearchTerm> BuildTerms(Skill skill)
        {
            const decimal primary = 0.80m;
            const decimal variant = 0.70m;

            List<SearchTerm> terms = new List<SearchTerm>();
            string name = skill.Name.Trim();
            string key = skill.NormalizedName;

            if (!AliasOnlyNames.Contains(key))
            {
                terms.Add(new SearchTerm(name, primary));
            }

            // "Vue.js" -> "VueJS", "Vue js"
            if (name.EndsWith(".js", StringComparison.OrdinalIgnoreCase) && name.Length > 3)
            {
                string baseName = name[..^3];
                terms.Add(new SearchTerm(baseName + "js", variant));
                terms.Add(new SearchTerm(baseName + " js", variant));
            }

            // "HTML/CSS" -> "HTML", "CSS" (chỉ tách khi không có khoảng trắng và mỗi phần đủ dài, tránh "CI/CD").
            if (name.Contains('/') && !name.Contains(' '))
            {
                string[] parts = name.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length > 1 && parts.All(part => part.Length >= 3))
                {
                    terms.AddRange(parts.Select(part => new SearchTerm(part, variant)));
                }
            }

            if (Aliases.TryGetValue(key, out string[]? aliases))
            {
                terms.AddRange(aliases.Select(alias => new SearchTerm(alias, variant)));
            }

            // CV gõ tiếng Việt không dấu: "Lam viec nhom". Chỉ áp dụng cho tên từ 2 từ trở lên để tránh trùng từ khác.
            foreach (SearchTerm term in terms.ToList())
            {
                string plain = RemoveDiacritics(term.Text);
                if (plain != term.Text && term.Text.Contains(' '))
                {
                    terms.Add(new SearchTerm(plain, variant - 0.10m));
                }
            }

            return terms;
        }

        // Tạo regex tìm cụm từ với ranh giới từ.
        // - Trước cụm từ không được là chữ/số/#/+/. (".NET" không khớp trong "ASP.NET", "C" không khớp "C#").
        // - Sau cụm từ không được là chữ/số/#/+ ("Java" không khớp "JavaScript").
        // - Khoảng trắng / gạch nối giữa các từ được coi như nhau ("Spring-Boot", "Spring  Boot").
        private static Regex BuildPattern(string term)
        {
            string escaped = Regex.Escape(term.Trim()).Replace("\\ ", "[\\s\\-_]+");
            string pattern = @"(?<![\p{L}\p{N}#+.])" + escaped + @"(?![\p{L}\p{N}#+])";

            int letterCount = term.Count(char.IsLetter);
            bool caseSensitive = letterCount <= 2 || CaseSensitiveTerms.Contains(term);
            RegexOptions options = RegexOptions.CultureInvariant;
            if (!caseSensitive)
            {
                options |= RegexOptions.IgnoreCase;
            }

            return new Regex(pattern, options, TimeSpan.FromMilliseconds(250));
        }

        // Lấy đoạn văn bản quanh chỗ khớp, gộp khoảng trắng, tối đa 500 ký tự.
        private static string BuildEvidence(string text, Match match)
        {
            int start = Math.Max(0, match.Index - EvidenceRadius);
            int end = Math.Min(text.Length, match.Index + match.Length + EvidenceRadius);
            string snippet = Regex.Replace(text[start..end], @"\s+", " ").Trim();

            if (start > 0)
            {
                snippet = "…" + snippet;
            }
            if (end < text.Length)
            {
                snippet += "…";
            }
            return snippet.Length > EvidenceMaxLength ? snippet[..EvidenceMaxLength] : snippet;
        }

        // Bỏ dấu tiếng Việt: "Làm việc nhóm" -> "Lam viec nhom".
        private static string RemoveDiacritics(string value)
        {
            string decomposed = value.Normalize(NormalizationForm.FormD);
            StringBuilder builder = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(c);
                }
            }
            return builder.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
        }
    }
}
