using Microsoft.Extensions.Time.Testing;
using Pad.Core;
using Pad.Web.Data;

namespace Pad.Tests;

public class PadStoreTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));

    // Each store is separate, like two app replicas on different nodes.
    private EfPadStore NewStore() => new(database.Contexts, _time);

    private static PadName Name(string value)
    {
        Assert.True(PadName.TryParse(value, out var name));
        return name!;
    }

    private static PadName UniqueName() => Name("test/" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task A_pad_nobody_wrote_to_does_not_exist()
    {
        Assert.Null(await NewStore().GetAsync(UniqueName(), Ct));
    }

    [Fact]
    public async Task Saved_text_is_read_back_with_the_time_it_was_saved()
    {
        var name = UniqueName();

        await NewStore().SaveAsync(name, "milk\neggs", Ct);
        var pad = await NewStore().GetAsync(name, Ct);

        Assert.NotNull(pad);
        Assert.Equal("milk\neggs", pad.Text);
        Assert.Equal(_time.GetUtcNow(), pad.UpdatedAt);
    }

    [Fact]
    public async Task Saving_again_replaces_the_text_and_time()
    {
        var name = UniqueName();
        await NewStore().SaveAsync(name, "first", Ct);
        _time.Advance(TimeSpan.FromMinutes(5));

        await NewStore().SaveAsync(name, "second", Ct);
        var pad = await NewStore().GetAsync(name, Ct);

        Assert.Equal("second", pad!.Text);
        Assert.Equal(_time.GetUtcNow(), pad.UpdatedAt);
    }

    [Fact]
    public async Task Saving_empty_text_deletes_the_pad()
    {
        var name = UniqueName();
        await NewStore().SaveAsync(name, "something", Ct);

        await NewStore().SaveAsync(name, "", Ct);

        Assert.Null(await NewStore().GetAsync(name, Ct));
    }

    [Fact]
    public async Task Text_is_stored_exactly_including_unicode_and_whitespace()
    {
        var name = UniqueName();
        const string text = "  olá 👋\r\n\ttabs and trailing spaces  ";

        await NewStore().SaveAsync(name, text, Ct);

        Assert.Equal(text, (await NewStore().GetAsync(name, Ct))!.Text);
    }

    [Fact]
    public async Task Concurrent_first_saves_from_many_replicas_do_not_fail()
    {
        // Two devices typing into a brand-new pad at the same moment must not hit
        // a duplicate-key error; the last write wins.
        var name = UniqueName();
        var texts = Enumerable.Range(0, 10).Select(i => $"text {i}").ToArray();

        await Task.WhenAll(texts.Select(t => NewStore().SaveAsync(name, t, Ct)));

        Assert.Contains((await NewStore().GetAsync(name, Ct))!.Text, texts);
    }

    [Fact]
    public async Task Pads_not_saved_since_the_cutoff_are_deleted_and_newer_ones_kept()
    {
        var old = UniqueName();
        var recent = UniqueName();
        await NewStore().SaveAsync(old, "old", Ct);
        _time.Advance(TimeSpan.FromDays(10));
        await NewStore().SaveAsync(recent, "recent", Ct);

        var deleted = await NewStore().DeleteNotSavedSinceAsync(_time.GetUtcNow().AddDays(-5), Ct);

        Assert.True(deleted >= 1);
        Assert.Null(await NewStore().GetAsync(old, Ct));
        Assert.NotNull(await NewStore().GetAsync(recent, Ct));
    }
}
