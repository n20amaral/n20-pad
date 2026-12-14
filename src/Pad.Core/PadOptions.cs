namespace Pad.Core;

/// <summary>Settings under "Pad".</summary>
public sealed class PadOptions
{
    public const string Section = "Pad";

    /// <summary>Largest pad, in UTF-8 bytes. Public default 64 KB; the private instance sets more.</summary>
    public int MaxBytes { get; set; } = 64 * 1024;

    /// <summary>Public: anyone with the pad name. Private: only people Cloudflare Access lets in.</summary>
    public PadMode Mode { get; set; } = PadMode.Public;
}

public enum PadMode
{
    Public,
    Private,
}
