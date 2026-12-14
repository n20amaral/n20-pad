using System.Net;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pad.Core;
using Pad.Web.Data;

namespace Pad.Tests;

public class PadAddressTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task Seed(string name, string text)
    {
        Assert.True(PadName.TryParse(name, out var padName));
        await using var db = factory.Database.CreateContext();
        await new EfPadStore(db, TimeProvider.System).SaveAsync(padName!, text, Ct);
    }

    [Theory]
    [InlineData("/shopping", "shopping")]
    [InlineData("/Work/Notes", "work/notes")]
    public async Task Opening_an_address_shows_that_pad_with_its_saved_text(string path, string name)
    {
        await Seed(name, $"text of {name}");

        var response = await factory.CreateClient().GetAsync(path, Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"<h1>{name}</h1>", html);
        Assert.Contains($"text of {name}</textarea>", html);
    }

    [Fact]
    public async Task A_new_pad_opens_empty()
    {
        var html = await factory.CreateClient().GetStringAsync("/never-written-" + Guid.NewGuid().ToString("N"), Ct);

        Assert.Contains("></textarea>", html);
    }

    [Theory]
    [InlineData("/has%20space")]
    [InlineData("/a/~b")]
    public async Task An_invalid_address_is_404(string path)
    {
        var response = await factory.CreateClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Search_engines_are_asked_not_to_index_pads()
    {
        var html = await factory.CreateClient().GetStringAsync("/shopping", Ct);

        Assert.Contains("<meta name=\"robots\" content=\"noindex\"", html);
    }

    [Fact]
    public void Blazor_accepts_messages_big_enough_for_the_largest_pad()
    {
        // A textarea change travels in one SignalR message; the default 32 KB cap would
        // break pads near the limit. Worst case each character is JSON-escaped to 6 bytes.
        var max = factory.Services.GetRequiredService<IOptions<PadOptions>>().Value.MaxBytes;
        var hub = factory.Services.GetRequiredService<IOptions<HubOptions>>().Value;

        Assert.True(hub.MaximumReceiveMessageSize >= max * 6L,
            $"MaximumReceiveMessageSize {hub.MaximumReceiveMessageSize} < {max * 6L}");
    }
}
