using System.ComponentModel.DataAnnotations;

namespace Cervantes.Data.Support.Validation;

/// <summary>
/// The value must be one of the codes listed in the static <c>All</c> field of the given constants class.
/// Same list the database CHECK constraint is built from, so C# validation and the constraint agree.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ValidCodeAttribute(Type constantsType) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var all = (IReadOnlyList<string>)constantsType.GetField("All")!.GetValue(null)!;

        if (value is string text && all.Contains(text, StringComparer.Ordinal))
            return ValidationResult.Success;

        return new ValidationResult(
            $"{validationContext.DisplayName} must be one of: {string.Join(", ", all)}.",
            [validationContext.MemberName!]);
    }
}
