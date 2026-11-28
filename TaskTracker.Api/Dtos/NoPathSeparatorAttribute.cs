using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos;

/// <summary>
/// A group or milestone name can't contain "/": an import names groups by path ("coding/TaskTracker") and milestones
/// by Group/name, so a name that held one could never be told apart from a path. Reported as a 400 on the property.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NoPathSeparatorAttribute(string what) : ValidationAttribute
{
    /// <summary>The character that separates the parts of a group path in an import.</summary>
    public const char Separator = '/';

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is string name && name.Contains(Separator)
            ? new ValidationResult(
                $"A {what} name can't contain '{Separator}', because an import reads it as the separator in a group path (coding/TaskTracker) or in Group/name for a milestone.",
                validationContext.MemberName is { } member ? new[] { member } : null)
            : ValidationResult.Success;
}
