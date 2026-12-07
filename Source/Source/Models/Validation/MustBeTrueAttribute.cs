using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Source.Models.Validation
{
    /// <summary>
    /// Bắt buộc một ô checkbox (bool) phải được tick, ví dụ "Tôi đồng ý điều khoản".
    ///
    /// Không dùng [Range(typeof(bool), "true", "true")]: phía server thì đúng, nhưng phía trình duyệt
    /// jQuery Validate so sánh "true" như một con số (NaN) nên LUÔN báo lỗi dù đã tick.
    /// Attribute này kiểm tra ở cả hai phía:
    ///  - Server: IsValid bên dưới.
    ///  - Trình duyệt: sinh thuộc tính data-val-mustbetrue trên thẻ input; luật "mustbetrue" tương ứng
    ///    được đăng ký trong Views/Shared/_ValidationScriptsPartial.cshtml.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class MustBeTrueAttribute : ValidationAttribute, IClientModelValidator
    {
        public MustBeTrueAttribute() : base("Vui lòng tick vào ô này.") { }

        // Kiểm tra phía server: chỉ hợp lệ khi giá trị đúng là true.
        public override bool IsValid(object? value)
        {
            return value is bool isChecked && isChecked;
        }

        // Thêm thuộc tính data-val-* lên thẻ <input> để jquery.validate.unobtrusive kiểm tra phía trình duyệt.
        public void AddValidation(ClientModelValidationContext context)
        {
            MergeAttribute(context.Attributes, "data-val", "true");
            MergeAttribute(context.Attributes, "data-val-mustbetrue", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
        }

        // Không ghi đè thuộc tính đã có (ví dụ do attribute khác thêm vào trước).
        private static void MergeAttribute(IDictionary<string, string> attributes, string key, string value)
        {
            if (!attributes.ContainsKey(key))
            {
                attributes.Add(key, value);
            }
        }
    }
}
