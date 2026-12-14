using System.Net;

namespace Pad.Tests;

public class HomePageTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Home_page_is_titled_n20_pad_and_has_no_template_content()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/", Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<title>n20 pad</title>", html);
        Assert.Contains("<h1>n20 pad</h1>", html);
        Assert.DoesNotContain("Hello, world!", html);
    }

    [Fact]
    public async Task Pages_load_no_javascript_except_the_Blazor_framework()
    {
        // Design rule: no JavaScript of our own. The only scripts allowed are
        // blazor.web.js and the template's reconnect dialog module.
        var client = factory.CreateClient();

        var html = await client.GetStringAsync("/", Ct);

        var scripts = System.Text.RegularExpressions.Regex
            .Matches(html, "<script[^>]*src=\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value)
            .ToList();
        Assert.Contains(scripts, src => src.Contains("_framework/blazor.web"));
        Assert.All(scripts, src => Assert.True(
            src.Contains("_framework/blazor.web") || src.StartsWith("Components/Layout/ReconnectModal."),
            $"Unexpected script: {src}"));
    }
}
