namespace Source.Constants
{
    // Đường dẫn các trang thông tin công khai. Dùng chung cho route, sơ đồ trang (sitemap) và thẻ canonical.
    public static class InfoPages
    {
        public const string About = "/ve-chung-toi";
        public const string Employers = "/nha-tuyen-dung";
        public const string Faq = "/cau-hoi-thuong-gap";
        public const string Contact = "/lien-he";
        public const string Terms = "/dieu-khoan-su-dung";
        public const string Privacy = "/chinh-sach-bao-mat";

        public static readonly string[] All = { About, Employers, Faq, Contact, Terms, Privacy };

        // Ngày cập nhật ghi trên trang Điều khoản và Chính sách bảo mật.
        // Đổi nội dung hai trang này thì đổi cả ngày ở đây và AccountService.TermsVersion.
        public static readonly DateOnly LegalUpdatedOn = new(2026, 12, 28);
    }
}
