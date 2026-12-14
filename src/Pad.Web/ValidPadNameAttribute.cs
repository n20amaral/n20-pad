using System.ComponentModel.DataAnnotations;
using Pad.Core;

namespace Pad.Web;

/// <summary>Form validation for <see cref="PadName"/>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ValidPadNameAttribute() : ValidationAttribute(
    "Use letters, digits, '-', '_' and '/', up to 100 characters.")
{
    public override bool IsValid(object? value) =>
        value is null || PadName.TryParse(value as string, out _);
}
