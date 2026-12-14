using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AddisEats.Api.Validation;

public class EthiopianMobileAttribute : ValidationAttribute
{
    private static readonly Regex PhonePattern = new Regex(@"^(?:(?:\+251)|0)(?:9|7)\d{8}$");

    public EthiopianMobileAttribute()
    {
        ErrorMessage = "Enter a valid Ethiopian mobile number starting with 09, 07, or +251.";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null)
        {
            return ValidationResult.Success;
        }

        if (value is string phone && PhonePattern.IsMatch(phone))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(ErrorMessage);
    }
}
