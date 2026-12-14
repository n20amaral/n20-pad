namespace Pad.Core;

/// <summary>
/// Names for "quick pad": an adjective and a noun, like amber-otter, that no pad uses yet. Empty pads aren't
/// stored, so two people pressing Quick pad at the same moment could in theory get the same name; with 10,000+
/// pairs that is very unlikely, and the pad is only "taken" once someone types in it.
/// </summary>
public sealed class QuickPadNames(IPadStore store, Func<int, int>? next = null)
{
    /// <summary>Word pairs tried before adding a number to the name.</summary>
    public const int Tries = 10;

    public static IReadOnlyList<string> Adjectives { get; } =
    [
        "amber", "ancient", "autumn", "bold", "brave", "breezy", "bright", "brisk", "calm", "careful",
        "cheery", "clever", "cosmic", "cozy", "crimson", "crisp", "curious", "dapper", "dawn", "deep",
        "dusty", "eager", "early", "easy", "electric", "fancy", "fast", "fierce", "fluffy", "foggy",
        "frosty", "gentle", "giant", "glad", "golden", "grand", "green", "happy", "hazy", "hidden",
        "honest", "humble", "icy", "jolly", "keen", "kind", "lazy", "little", "lively", "lucky",
        "lunar", "magic", "mellow", "merry", "mighty", "misty", "modest", "noble", "olive", "orange",
        "patient", "plain", "polite", "proud", "purple", "quick", "quiet", "rapid", "rare", "rosy",
        "rustic", "salty", "sandy", "shiny", "silent", "silver", "simple", "sleepy", "smooth", "snowy",
        "solar", "sour", "spicy", "steady", "stormy", "sunny", "sweet", "swift", "tidy", "tiny",
        "velvet", "vivid", "warm", "wild", "windy", "wise", "witty", "woolly", "young", "zesty",
    ];

    public static IReadOnlyList<string> Nouns { get; } =
    [
        "acorn", "anchor", "apple", "badger", "banjo", "beacon", "beetle", "berry", "bison", "breeze",
        "brook", "button", "cactus", "canyon", "castle", "cedar", "cello", "comet", "coral", "cricket",
        "crow", "dolphin", "dragon", "falcon", "fern", "fig", "finch", "fjord", "forest", "fox",
        "garden", "gecko", "glacier", "harbor", "hazel", "heron", "hill", "island", "jackal", "jasmine",
        "kettle", "kite", "koala", "lagoon", "lantern", "lemon", "lily", "lizard", "llama", "lotus",
        "maple", "meadow", "meteor", "mango", "marble", "moose", "moth", "nebula", "nutmeg", "oak",
        "ocean", "olive", "orchid", "otter", "owl", "panda", "parrot", "pebble", "pepper", "pine",
        "planet", "plum", "pond", "puffin", "quill", "rabbit", "radish", "raven", "reef", "river",
        "robin", "rocket", "saddle", "salmon", "spruce", "squid", "summit", "thistle", "tiger", "tulip",
        "turtle", "valley", "violin", "walnut", "whale", "willow", "wombat", "yak", "zebra", "zephyr",
    ];

    private readonly Func<int, int> _next = next ?? Random.Shared.Next;

    public async Task<PadName> NewAsync(CancellationToken ct = default)
    {
        for (var i = 0; i < Tries; i++)
        {
            var name = Pair();
            if (await IsFreeAsync(name, ct)) return name;
        }

        while (true)
        {
            var name = Parse($"{Pair().Value}-{_next(10_000)}");
            if (await IsFreeAsync(name, ct)) return name;
        }
    }

    private PadName Pair() => Parse($"{Adjectives[_next(Adjectives.Count)]}-{Nouns[_next(Nouns.Count)]}");

    private static PadName Parse(string value) =>
        PadName.TryParse(value, out var name) ? name! : throw new InvalidOperationException($"Bad quick pad name {value}");

    private async Task<bool> IsFreeAsync(PadName name, CancellationToken ct) =>
        await store.GetAsync(name, ct) is null;
}
