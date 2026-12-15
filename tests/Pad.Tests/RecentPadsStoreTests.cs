using Microsoft.Extensions.Time.Testing;
using Pad.Core;
using Pad.Web.Data;

namespace Pad.Tests;

/// <summary>Own database per test, so the list holds only what the test opened.</summary>
public sealed class RecentPadsStoreTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly PostgresDatabase _database = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero));

    public ValueTask InitializeAsync() => _database.InitializeAsync();
    public ValueTask DisposeAsync() => _database.DisposeAsync();

    // A new store per call, like requests landing on different replicas.
    private EfPadStore Store() => new(_database.Contexts, _time);

    private static PadName Name(string value)
    {
        Assert.True(PadName.TryParse(value, out var name));
        return name!;
    }

    private async Task OpenAndWrite(string name, string text)
    {
        await Store().MarkOpenedAsync(Name(name), Ct);
        await Store().SaveAsync(Name(name), text, Ct);
        _time.Advance(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Lists_opened_pads_newest_first_with_when_they_were_opened()
    {
        await OpenAndWrite("shopping", "milk");
        await OpenAndWrite("work/standup", "review PR");

        var recent = await Store().RecentlyOpenedAsync(10, Ct);

        Assert.Equal(["work/standup", "shopping"], recent.Select(r => r.Name));
        Assert.Equal(_time.GetUtcNow().AddMinutes(-2), recent[1].OpenedAt);
    }

    [Fact]
    public async Task Opening_again_moves_the_pad_to_the_top()
    {
        await OpenAndWrite("shopping", "milk");
        await OpenAndWrite("wifi", "guest");

        await Store().MarkOpenedAsync(Name("shopping"), Ct);
        var recent = await Store().RecentlyOpenedAsync(10, Ct);

        Assert.Equal(["shopping", "wifi"], recent.Select(r => r.Name));
        Assert.Equal(_time.GetUtcNow(), recent[0].OpenedAt);
    }

    [Fact]
    public async Task Saving_does_not_count_as_opening()
    {
        await OpenAndWrite("shopping", "milk");
        await OpenAndWrite("wifi", "guest");

        await Store().SaveAsync(Name("shopping"), "milk, eggs", Ct); // e.g. from a tab left open
        var recent = await Store().RecentlyOpenedAsync(10, Ct);

        Assert.Equal(["wifi", "shopping"], recent.Select(r => r.Name));
    }

    [Fact]
    public async Task Shows_only_the_first_line_of_the_text_trimmed_and_cut_to_80_characters()
    {
        await OpenAndWrite("bread", "\n  500 g flour  \nwater");
        await OpenAndWrite("long", new string('x', 500));

        var recent = (await Store().RecentlyOpenedAsync(10, Ct)).ToDictionary(r => r.Name, r => r.FirstLine);

        Assert.Equal("500 g flour", recent["bread"]);
        Assert.Equal(new string('x', 79) + "…", recent["long"]);
    }

    [Fact]
    public async Task Pads_without_text_are_not_listed()
    {
        await Store().MarkOpenedAsync(Name("never-written"), Ct);
        await OpenAndWrite("emptied", "gone soon");
        await Store().SaveAsync(Name("emptied"), "", Ct);

        Assert.Empty(await Store().RecentlyOpenedAsync(10, Ct));
    }

    [Fact]
    public async Task A_pad_opened_before_it_had_text_is_listed_once_written()
    {
        await Store().MarkOpenedAsync(Name("brave-otter"), Ct);
        _time.Advance(TimeSpan.FromMinutes(1));

        await Store().SaveAsync(Name("brave-otter"), "ssh wk1", Ct);

        Assert.Equal(["brave-otter"], (await Store().RecentlyOpenedAsync(10, Ct)).Select(r => r.Name));
    }

    [Fact]
    public async Task Returns_at_most_the_count_asked_for()
    {
        for (var i = 0; i < 5; i++) await OpenAndWrite($"pad-{i}", "text");

        var recent = await Store().RecentlyOpenedAsync(3, Ct);

        Assert.Equal(["pad-4", "pad-3", "pad-2"], recent.Select(r => r.Name));
    }

    [Fact]
    public async Task Expired_pads_leave_the_list()
    {
        await OpenAndWrite("old", "text");
        _time.Advance(TimeSpan.FromDays(10));
        await OpenAndWrite("new", "text");

        await Store().DeleteNotSavedSinceAsync(_time.GetUtcNow().AddDays(-5), Ct);
        await Store().SaveAsync(Name("old"), "written again later", Ct); // not opened since it expired

        Assert.Equal(["new"], (await Store().RecentlyOpenedAsync(10, Ct)).Select(r => r.Name));
    }
}
