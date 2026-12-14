using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Pad.Tests;

/// <summary>
/// Replicas share ASP.NET Data Protection keys through Postgres, so a form rendered by one
/// replica can be posted to another (antiforgery tokens and cookies are protected by those keys).
/// </summary>
public class SharedKeysTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_form_from_one_replica_is_accepted_by_another()
    {
        var replicaA = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        // A second host with its own services (and, without shared keys, its own key ring).
        await using var otherReplica = factory.WithWebHostBuilder(_ => { });
        var replicaB = otherReplica.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false,
            AllowAutoRedirect = false,
        });

        var home = await replicaA.GetAsync("/", Ct);
        var html = await home.Content.ReadAsStringAsync(Ct);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        var cookies = string.Join("; ", home.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));

        var post = new HttpRequestMessage(HttpMethod.Post, "/")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["_handler"] = "open",
                ["__RequestVerificationToken"] = token,
                ["Open.Name"] = "shopping",
            }),
        };
        post.Headers.Add("Cookie", cookies);
        var response = await replicaB.SendAsync(post, Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task The_keys_live_in_Postgres_not_on_the_pod()
    {
        // On a developer machine both hosts above could also share ~/.aspnet/DataProtection-Keys;
        // in the cluster the root filesystem is read-only and every pod is separate.
        await factory.CreateClient().GetAsync("/", Ct); // creates a key on first use

        await using var connection = new NpgsqlConnection(factory.Database.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var count = new NpgsqlCommand("SELECT count(*) FROM data_protection_keys", connection);

        Assert.True((long)(await count.ExecuteScalarAsync(Ct))! > 0);
    }
}
