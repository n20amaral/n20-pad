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

    /// <summary>Remembers that the pad was opened now, even if it has no text yet.</summary>
    Task MarkOpenedAsync(PadName name, CancellationToken ct = default);

    /// <summary>Pads with text, most recently opened first.</summary>
    Task<IReadOnlyList<RecentPad>> RecentlyOpenedAsync(int count, CancellationToken ct = default);
}

public sealed record PadContent(string Text, DateTimeOffset UpdatedAt);

/// <summary>A pad in the recently opened list: its name, the first line of its text, and when it was opened.</summary>
public sealed record RecentPad(string Name, string FirstLine, DateTimeOffset OpenedAt);
