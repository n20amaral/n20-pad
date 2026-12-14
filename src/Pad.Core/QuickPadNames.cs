namespace Pad.Core;

/// <summary>Names for "quick pad": two random words that no pad uses yet.</summary>
public sealed class QuickPadNames(IPadStore store, Func<int, int>? next = null)
{
    public static IReadOnlyList<string> Adjectives { get; } = [];
    public static IReadOnlyList<string> Nouns { get; } = [];

    public const int Tries = 10;

    private readonly Func<int, int> _next = next ?? Random.Shared.Next;

    public Task<PadName> NewAsync(CancellationToken ct = default)
    {
        _ = store; _ = _next;
        throw new NotImplementedException();
    }
}
