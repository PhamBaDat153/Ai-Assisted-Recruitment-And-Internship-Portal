using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Source.Utilities;

namespace Source.Models.Validation;

[AttributeUsage(AttributeTargets.Property)]
public sealed class NotFutureDateAttribute : ValidationAttribute, IClientModelValidator
{
    public NotFutureDateAttribute()
        : base("Ngày không được ở tương lai.")
    {
    }

    public override bool IsValid(object? value)
    {
        DateOnly todayInVietnam = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));
        return value is not DateOnly date || date <= todayInVietnam;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-notfuturedate"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
    }
}
