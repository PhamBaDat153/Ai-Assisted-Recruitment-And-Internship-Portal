using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Source.Models.Validation;

[AttributeUsage(AttributeTargets.Property)]
public sealed class VietnamPhoneNumberAttribute : ValidationAttribute, IClientModelValidator
{
    private static readonly Regex AllowedCharacters = new(@"^[0-9+ .-]+$", RegexOptions.Compiled);
    private static readonly Regex NormalizedPhone = new(@"^\+84[0-9]{9,10}$", RegexOptions.Compiled);

    public VietnamPhoneNumberAttribute()
        : base("Số điện thoại Việt Nam không hợp lệ.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return true;
        }

        string input = value.ToString()!.Trim();
        if (!AllowedCharacters.IsMatch(input))
        {
            return false;
        }

        string digits = input.Replace(" ", "").Replace(".", "").Replace("-", "");
        if (digits.StartsWith('0'))
        {
            digits = "+84" + digits[1..];
        }
        else if (digits.StartsWith("84", StringComparison.Ordinal))
        {
            digits = "+" + digits;
        }

        return NormalizedPhone.IsMatch(digits);
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-vietnamphone"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
    }
}
