using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Pad.Tests;

/// <summary>
/// The private instance: Cloudflare Access sits in front of the whole hostname, and the app also
/// checks the Access token on every request, so a mistake in the tunnel or Access config exposes nothing.
/// </summary>
public class PrivateModeTests(PrivatePadFactory factory) : IClassFixture<PrivatePadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<HttpResponseMessage> Get(string path, string? token)
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null) request.Headers.Add("Cf-Access-Jwt-Assertion", token);
        return await client.SendAsync(request, Ct);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/shopping")]
    [InlineData("/_blazor/initializers")]
    public async Task Every_page_needs_an_Access_token(string path)
    {
        var response = await Get(path, token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_Blazor_connection_needs_an_Access_token_too()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsync("/_blazor/negotiate?negotiateVersion=1", null, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<string, string> BadTokens => new()
    {
        { "garbage", "not-a-jwt" },
        { "signed by another key", TestTokens.Create("owner@example.com", key: TestTokens.OtherKey) },
        { "other Access app (audience)", TestTokens.Create("owner@example.com", audience: "another-app") },
        { "other Cloudflare team (issuer)", TestTokens.Create("owner@example.com", issuer: "https://evil.cloudflareaccess.com") },
        { "expired", TestTokens.Create("owner@example.com", expires: DateTime.UtcNow.AddMinutes(-10)) },
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task An_invalid_Access_token_is_401(string why, string token)
    {
        var response = await Get("/shopping", token);

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{why}: got {(int)response.StatusCode}");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/shopping")]
    public async Task A_valid_Access_token_opens_the_pages(string path)
    {
        var response = await factory.CreateSignedInClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/healthz")]
    [InlineData("/readyz")]
    public async Task Kubernetes_probes_need_no_token(string path)
    {
        var response = await Get(path, token: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public class ModeStartupTests
{
    [Fact]
    public void Private_mode_refuses_to_start_without_Cloudflare_Access_settings()
    {
        // Without a team domain and audience the app could not check tokens: fail at
        // startup instead of serving private pads to anyone.
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Pad", "Host=unused")
            .UseSetting("Pad:Mode", "Private"));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        var validation = Assert.IsType<OptionsValidationException>(error.GetBaseException(), exactMatch: false);
        Assert.Contains("TeamDomain", validation.Message);
        Assert.Contains("Audience", validation.Message);
    }

    [Fact]
    public void Public_mode_needs_no_Cloudflare_Access_settings()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Pad", "Host=unused"));

        factory.CreateClient();
    }
}
