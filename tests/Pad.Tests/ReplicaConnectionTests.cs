namespace Pad.Tests;

/// <summary>
/// Behind Cloudflare Tunnel, requests from one browser reach the replicas at random. Blazor's default start
/// (POST /_blazor/negotiate, then a WebSocket with the connection id it returned) needs both requests on the
/// same pod, so with two replicas about half the page loads failed. The page must skip negotiation and open
/// one WebSocket: whichever replica takes it serves the whole circuit.
/// </summary>
public class ReplicaConnectionTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/")]
    [InlineData("/shopping")]
    public async Task The_page_connects_with_a_single_websocket_and_no_negotiate_request(string path)
    {
        var html = await factory.CreateClient().GetStringAsync(path, Ct);

        Assert.Matches("<script src=\"[^\"]*blazor\\.web[^\"]*\\.js\" autostart=\"false\"></script>", html);
        Assert.Contains("Blazor.start(", html);
        Assert.Contains("skipNegotiation: true", html);
        Assert.Contains("transport: 1", html); // HttpTransportType.WebSockets: no long-polling fallback
    }
}
