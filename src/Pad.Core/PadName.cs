using System.Text.RegularExpressions;

namespace Pad.Core;

/// <summary>The name of a pad, taken from its address (for example "work/notes").</summary>
public sealed partial record PadName
{
    public const int MaxLength = 100;

    private PadName(string value) => Value = value;

    public string Value { get; }

    public override string ToString() => Value;

    /// <summary>
    /// Lower-cases and trims surrounding slashes. Allowed: segments of a-z, 0-9, '-' and '_',
    /// separated by single slashes, at most <see cref="MaxLength"/> characters in total.
    /// </summary>
    public static bool TryParse(string? input, out PadName? name)
    {
        name = null;
        var value = input?.Trim('/').ToLowerInvariant();
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength || !Allowed().IsMatch(value))
        {
            return false;
        }

        name = new PadName(value);
        return true;
    }

    [GeneratedRegex("^[a-z0-9_-]+(/[a-z0-9_-]+)*$")]
    private static partial Regex Allowed();
}
