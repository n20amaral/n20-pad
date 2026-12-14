using Pad.Core;

namespace Pad.Tests;

/// <summary>
/// "Quick pad" names a new pad with two random words, like amber-otter, that nobody has written to yet.
/// Two words give 10,000+ names, so a free one is found on the first try almost always.
/// </summary>
public class QuickPadNamesTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly FakePadStore _store = new();

    /// <summary>Picks the given indexes in order, so tests know which words come out.</summary>
    private static Func<int, int> Picks(params int[] indexes)
    {
        var i = 0;
        return max => indexes[i++ % indexes.Length] % max;
    }

    [Fact]
    public void The_word_lists_are_big_lowercase_and_have_no_duplicates()
    {
        foreach (var words in new[] { QuickPadNames.Adjectives, QuickPadNames.Nouns })
        {
            Assert.True(words.Count >= 100, $"only {words.Count} words");
            Assert.All(words, w => Assert.Matches("^[a-z]{3,8}$", w));
            Assert.Equal(words.Count, words.Distinct().Count());
        }
    }

    [Fact]
    public async Task A_new_name_is_an_adjective_and_a_noun()
    {
        var name = await new QuickPadNames(_store, Picks(0, 0)).NewAsync(Ct);

        Assert.Equal($"{QuickPadNames.Adjectives[0]}-{QuickPadNames.Nouns[0]}", name.Value);
        Assert.True(PadName.TryParse(name.Value, out _));
    }

    [Fact]
    public async Task A_name_someone_already_wrote_to_is_skipped()
    {
        _store.Pads[$"{QuickPadNames.Adjectives[0]}-{QuickPadNames.Nouns[0]}"] = "taken";

        var name = await new QuickPadNames(_store, Picks(0, 0, 1, 2)).NewAsync(Ct);

        Assert.Equal($"{QuickPadNames.Adjectives[1]}-{QuickPadNames.Nouns[2]}", name.Value);
    }

    [Fact]
    public async Task When_word_pairs_keep_colliding_a_number_is_added()
    {
        _store.Pads[$"{QuickPadNames.Adjectives[0]}-{QuickPadNames.Nouns[0]}"] = "taken";

        var name = await new QuickPadNames(_store, Picks([.. Enumerable.Repeat(0, 2 * QuickPadNames.Tries + 2), 42]))
            .NewAsync(Ct);

        Assert.Equal($"{QuickPadNames.Adjectives[0]}-{QuickPadNames.Nouns[0]}-42", name.Value);
        Assert.False(_store.Pads.ContainsKey(name.Value));
    }
}
