using System.ComponentModel.DataAnnotations;

namespace STOLON
{
    public enum BoardLocationType
    {
        Coordinates, // a1, a2, b4
        Column,      // a, b
        Row,         // 1, 2, 3
    }

    public sealed class BoardLocationAttribute : ValidationAttribute
    {
        private readonly BoardLocationType _locationType;

        public BoardLocationAttribute(BoardLocationType locationType)
        {
            _locationType = locationType;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            string input = value.ToString()!;

            bool isValid = _locationType switch
            {
                BoardLocationType.Coordinates => IsValidCoordinates(input),
                BoardLocationType.Column => IsValidColumn(input),
                BoardLocationType.Row => IsValidRow(input),
                _ => false,
            };

            if (isValid)
                return ValidationResult.Success;

            string defaultMessage = _locationType switch
            {
                BoardLocationType.Coordinates => "must be a valid board coordinate.",
                BoardLocationType.Column => "must be a valid board column.",
                BoardLocationType.Row => "must be a valid board row.",
                _ => "is not a valid board location.",
            };

            return new ValidationResult(ErrorMessage ?? $"The field {validationContext.DisplayName} {defaultMessage}", validationContext.MemberName is not null ? [validationContext.MemberName] : null);
        }

        private static bool IsValidCoordinates(string s)
        {
            if (s.Length != 2)
                return false;

            char file = char.ToLowerInvariant(s[0]);
            char rank = s[1];

            return file >= 'a' && file <= 'z' && rank >= '1' && rank <= '9';
        }

        private static bool IsValidColumn(string s)
        {
            if (s.Length != 1)
                return false;

            char c = char.ToLowerInvariant(s[0]);
            return c >= 'a' && c <= 'z';
        }

        private static bool IsValidRow(string s)
        {
            if (s.Length != 1)
                return false;

            char c = s[0];
            return c >= '1' && c <= '9';
        }
    }
}