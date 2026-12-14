using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pad.Tests;

/// <summary>The app in memory, as Kubernetes and the browser would reach it, on its own test database.</summary>
public class PadFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public PostgresDatabase Database { get; } = new();

    public ValueTask InitializeAsync() => Database.InitializeAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Pad", Database.ConnectionString);

    /// <summary>Sends requests as Cloudflare Access would, with a valid token for <paramref name="email"/>.</summary>
    public HttpClient CreateSignedInClient(string email = "owner@example.com")
    {
        var client = CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", TestTokens.Create(email));
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
