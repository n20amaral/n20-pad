using System.Net;

namespace Pad.Tests;

public class StyleTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_stylesheet_is_the_dark_terminal_design_with_a_self_hosted_monospace_font()
    {
        var client = factory.CreateClient();
        var html = await client.GetStringAsync("/", Ct);
        var css = await client.GetStringAsync("/app.css", Ct);

        Assert.Contains("<meta name=\"color-scheme\" content=\"dark\"", html);
        Assert.Contains("background: #12110f", css);
        Assert.Contains("font-family: \"IBM Plex Mono\"", css);
        Assert.Contains("url(\"fonts/ibm-plex-mono-500.woff2\")", css);
        Assert.Contains("100dvh", css); // phone browsers: the text area fits the visible screen
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/fonts/ibm-plex-mono-500.woff2", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/fonts/OFL.txt", Ct)).StatusCode);
    }

    [Fact]
    public async Task The_home_page_uses_the_same_bar()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("<header class=\"bar\">", html);
        Assert.Contains("class=\"brand\"", html);
    }
}
