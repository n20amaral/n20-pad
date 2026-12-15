namespace Pad.Core;

/// <summary>Settings under "Pad".</summary>
public sealed class PadOptions
{
    public const string Section = "Pad";

    /// <summary>Largest pad, in UTF-8 bytes. Public default 64 KB; the private instance sets more.</summary>
    public int MaxBytes { get; set; } = 64 * 1024;

    /// <summary>Public: anyone with the pad name. Private: only people Cloudflare Access lets in.</summary>
    public PadMode Mode { get; set; } = PadMode.Public;

    /// <summary>Deletes pads not saved for this many days. 0 keeps pads forever (the private instance).</summary>
    public int ExpireAfterDays { get; set; }

    /// <summary>Saves allowed per client IP per minute on this replica. 0 = no limit (the private instance).</summary>
    public int SavesPerMinute { get; set; }

    /// <summary>
    /// How many recently opened pads the home page lists. 0 (the default) turns the list off and records
    /// nothing; only the private instance sets it, since on the public one it would show everyone's pads.
    /// </summary>
    public int RecentPads { get; set; }
}

public enum PadMode
{
    Public,
    Private,
}
