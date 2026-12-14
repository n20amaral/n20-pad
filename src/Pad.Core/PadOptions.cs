namespace Pad.Core;

/// <summary>Settings under "Pad".</summary>
public sealed class PadOptions
{
    public const string Section = "Pad";

    /// <summary>Largest pad, in UTF-8 bytes. Public default 64 KB; the private instance sets more.</summary>
    public int MaxBytes { get; set; } = 64 * 1024;
}
