using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Pad.Core;
using Pad.Web.Components.Pages;

namespace Pad.Tests;

public class PadPageTests : BunitContext
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds(1);
    private readonly FakePadStore _store = new();
    private readonly FakePadChanges _changes = new();
    private readonly FakeTimeProvider _time = new();
    private readonly PadOptions _options = new() { MaxBytes = 10 };

    public PadPageTests()
    {
        Services.AddSingleton<IPadStore>(_store);
        Services.AddSingleton<IPadChanges>(_changes);
        Services.AddSingleton<TimeProvider>(_time);
        Services.AddSingleton(Options.Create(_options));
        Services.AddSingleton<SaveRateLimiter>();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private IRenderedComponent<PadPage> Open(string address) =>
        Render<PadPage>(p => p.Add(x => x.Address, address));

    private static string TextOf(IRenderedComponent<PadPage> page) =>
        page.Find("textarea").GetAttribute("value") ?? page.Find("textarea").TextContent;

    private static string Status(IRenderedComponent<PadPage> page) => page.Find("[role=status]").TextContent;

    [Fact]
    public void Shows_the_saved_text()
    {
        _store.Pads["shopping"] = "milk";

        var page = Open("shopping");

        Assert.Equal("milk", TextOf(page));
    }

    [Fact]
    public void Has_no_save_button_because_typing_saves()
    {
        var page = Open("shopping");

        Assert.Empty(page.FindAll("button"));
    }

    [Fact]
    public void Typing_saves_one_second_after_the_last_keystroke()
    {
        var page = Open("shopping");

        page.Find("textarea").Input("eggs");
        Assert.False(_store.Pads.ContainsKey("shopping"));
        Assert.Contains("Saving", Status(page));

        _time.Advance(SaveDelay);

        page.WaitForAssertion(() => Assert.Equal("eggs", _store.Pads["shopping"]));
        page.WaitForAssertion(() => Assert.Contains("Saved", Status(page)));
    }

    [Fact]
    public void Each_keystroke_restarts_the_wait()
    {
        var page = Open("shopping");

        page.Find("textarea").Input("e");
        _time.Advance(TimeSpan.FromMilliseconds(600));
        page.Find("textarea").Input("eggs");
        _time.Advance(TimeSpan.FromMilliseconds(600));
        Assert.False(_store.Pads.ContainsKey("shopping"));

        _time.Advance(TimeSpan.FromMilliseconds(400));

        page.WaitForAssertion(() => Assert.Equal("eggs", _store.Pads["shopping"]));
    }

    [Fact]
    public void Clearing_the_text_deletes_the_pad()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");

        page.Find("textarea").Input("");
        _time.Advance(SaveDelay);

        page.WaitForAssertion(() => Assert.False(_store.Pads.ContainsKey("shopping")));
    }

    [Fact]
    public void Text_over_the_size_limit_is_not_saved_and_says_why()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");

        page.Find("textarea").Input("12345678901"); // 11 bytes, limit is 10
        _time.Advance(SaveDelay * 2);

        Assert.Equal("milk", _store.Pads["shopping"]);
        Assert.Contains("too long", page.Find(".validation-message").TextContent);
    }

    [Fact]
    public void The_limit_counts_bytes_not_characters()
    {
        var page = Open("shopping");

        page.Find("textarea").Input("ééééée"); // 6 characters, 12 UTF-8 bytes
        _time.Advance(SaveDelay * 2);

        Assert.False(_store.Pads.ContainsKey("shopping"));
    }

    [Fact]
    public async Task A_save_from_another_device_shows_up()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");

        _store.Pads["shopping"] = "milk\neggs";
        await _changes.Raise("shopping");

        page.WaitForAssertion(() => Assert.Equal("milk\neggs", TextOf(page)));
    }

    [Fact]
    public async Task A_save_from_another_device_does_not_overwrite_unsaved_typing()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");
        page.Find("textarea").Input("bread");

        _store.Pads["shopping"] = "phone";
        await _changes.Raise("shopping");

        Assert.Equal("bread", TextOf(page));
        _time.Advance(SaveDelay);
        page.WaitForAssertion(() => Assert.Equal("bread", _store.Pads["shopping"])); // last write wins
    }

    [Fact]
    public async Task Closing_the_page_saves_pending_typing_and_stops_listening()
    {
        var page = Open("shopping");
        page.Find("textarea").Input("eggs");
        Assert.Equal(1, _changes.Count("shopping"));

        await DisposeComponentsAsync();

        Assert.Equal("eggs", _store.Pads["shopping"]);
        Assert.Equal(0, _changes.Count("shopping"));
    }

    [Fact]
    public void Too_many_saves_wait_and_retry_instead_of_failing()
    {
        _options.SavesPerMinute = 1;
        var page = Open("shopping");
        page.Find("textarea").Input("one");
        _time.Advance(SaveDelay);
        page.WaitForAssertion(() => Assert.Equal("one", _store.Pads["shopping"]));

        page.Find("textarea").Input("two");
        _time.Advance(SaveDelay);

        page.WaitForAssertion(() => Assert.Contains("Too many saves", Status(page)));
        Assert.Equal("one", _store.Pads["shopping"]);

        _time.Advance(TimeSpan.FromMinutes(1));
        page.WaitForAssertion(() => Assert.Equal("two", _store.Pads["shopping"]));
    }

    [Fact]
    public void Opening_a_pad_is_not_remembered_by_default()
    {
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));

        Open("shopping");

        Assert.Empty(_store.Opened);
    }

    [Fact]
    public void Loading_a_pad_page_is_remembered_when_the_recent_list_is_on()
    {
        // Every real page load or link click is an HTTP request that prerenders the page first.
        _options.RecentPads = 10;
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));

        Open("shopping");

        Assert.Equal(["shopping"], _store.Opened);
    }

    [Fact]
    public void The_live_page_does_not_count_again_including_a_resumed_or_reconnected_one()
    {
        // The live connection starts after the prerendered response, and starts again when Blazor resumes a
        // paused circuit (e.g. a phone tab coming back hours later). Neither is the user opening the pad.
        _options.RecentPads = 10;

        Open("shopping");

        Assert.Empty(_store.Opened);
    }
}
