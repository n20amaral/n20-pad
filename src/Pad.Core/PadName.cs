namespace Pad.Core;

/// <summary>The name of a pad, taken from its address (for example "work/notes").</summary>
public sealed record PadName
{
    private PadName(string value) => Value = value;

    public string Value { get; }

    public override string ToString() => Value;

    public static bool TryParse(string? input, out PadName? name) => throw new NotImplementedException();
}
