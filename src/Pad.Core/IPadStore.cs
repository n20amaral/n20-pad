namespace Pad.Core;

/// <summary>Where pads live. Every app replica must see the same data through it.</summary>
public interface IPadStore
{
    /// <summary>The pad's text, or null if nobody has written to it.</summary>
    Task<PadContent?> GetAsync(PadName name, CancellationToken ct = default);

    /// <summary>Creates or replaces the pad. Empty text deletes it: empty pads are never stored.</summary>
    Task SaveAsync(PadName name, string text, CancellationToken ct = default);

    /// <summary>Deletes pads last saved before <paramref name="cutoff"/>; returns how many.</summary>
    Task<int> DeleteNotSavedSinceAsync(DateTimeOffset cutoff, CancellationToken ct = default);
}

public sealed record PadContent(string Text, DateTimeOffset UpdatedAt);
