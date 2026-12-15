using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Pad.Core;

namespace Pad.Tests;

/// <summary>The private instance's setting: list the ten most recently opened pads.</summary>
public class RecentPadsFactory : PadFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Pad:RecentPads", "10");
    }
}

public class RecentPadsHomeTests(RecentPadsFactory factory) : IClassFixture<RecentPadsFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task OpenAndWrite(string name, string text)
    {
        var store = factory.Services.GetRequiredService<IPadStore>();
        Assert.True(PadName.TryParse(name, out var padName));
        await store.MarkOpenedAsync(padName!, Ct);
        await store.SaveAsync(padName!, text, Ct);
    }

    [Fact]
    public async Task Home_lists_recently_opened_pads_with_a_link_first_line_and_time()
    {
        await OpenAndWrite("recipes/bread", "500 g flour\n350 g water");

        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        // Design C "shell history": numbered rows of time and /name; the first line is the hover title.
        Assert.Contains("aria-label=\"Recently opened\"", html);
        Assert.Contains("$ history", System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", "")));
        Assert.Matches("<a href=\"recipes/bread\" title=\"500 g flour\">", html);
        Assert.Contains(">/recipes/bread<", html);
        Assert.DoesNotContain("350 g water", html);
        Assert.Contains("just now", html);
    }
}

public class RecentPadsOffTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Home_has_no_recent_list_by_default_even_when_pads_were_opened()
    {
        var store = factory.Services.GetRequiredService<IPadStore>();
        Assert.True(PadName.TryParse("shopping", out var name));
        await store.MarkOpenedAsync(name!, Ct);
        await store.SaveAsync(name!, "milk", Ct);

        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.DoesNotContain("Recently opened", html);
        Assert.DoesNotContain("milk", html);
    }
}
