using System.ComponentModel.DataAnnotations;

namespace STOLON
{
    public sealed class AddressIdAttribute : ValidationAttribute
    {
        private static readonly Address[]? s_addresses;

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (s_addresses is null) return ValidationResult.Success;

            string input = value.ToString()!;
            bool exists = s_addresses.Any(e => e.Id == input);
            return exists ? ValidationResult.Success : new ValidationResult($"Address '{input}' does not exist.");
        }

        static AddressIdAttribute()
        {
            if (STOLON.IsInitiated)
            {
                s_addresses = STOLON.Services.Resolve<Address[]>();
            }
        }
    }
}
