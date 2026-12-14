using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pad.Tests;

public class HealthEndpointTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/healthz")]
    [InlineData("/readyz")]
    public async Task Health_endpoint_returns_200_with_Healthy(string path)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Failing_readiness_check_makes_readyz_503_but_leaves_healthz_200()
    {
        // When the database is unreachable (milestone 2) the pod must leave the Service,
        // but Kubernetes must not restart it.
        var client = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
            services.AddHealthChecks().AddCheck(
                "not-ready",
                () => HealthCheckResult.Unhealthy(),
                tags: ["ready"])))
            .CreateClient();

        var readyz = await client.GetAsync("/readyz", Ct);
        var healthz = await client.GetAsync("/healthz", Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, readyz.StatusCode);
        Assert.Equal(HttpStatusCode.OK, healthz.StatusCode);
    }
}
