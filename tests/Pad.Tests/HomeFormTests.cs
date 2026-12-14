using System.Net;
using System.Text.RegularExpressions;

namespace Pad.Tests;

public class HomeFormTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<HttpResponseMessage> SubmitName(string name)
    {
        // A plain HTML form post (static rendering): works before Blazor's connection is up.
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var home = await client.GetStringAsync("/", Ct);
        var token = Regex.Match(home, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

        return await client.PostAsync("/", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "open",
            ["__RequestVerificationToken"] = token,
            ["Open.Name"] = name,
        }), Ct);
    }

    [Fact]
    public async Task Home_page_has_a_form_to_open_a_pad_by_name()
    {
        var html = await factory.CreateClient().GetStringAsync("/", Ct);

        Assert.Contains("name=\"Open.Name\"", html);
    }

    [Fact]
    public async Task Submitting_a_name_goes_to_that_pad()
    {
        var response = await SubmitName("Work/Notes");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/work/notes", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task An_invalid_name_stays_on_the_home_page_with_a_message()
    {
        var response = await SubmitName("not valid!");
        var html = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("validation-message", html);
    }

    [Fact]
    public async Task Quick_pad_goes_to_a_new_pad_with_a_random_unused_name()
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var home = await client.GetStringAsync("/", Ct);
        Assert.Contains("<button type=\"submit\" class=\"quick\">Quick pad</button>", home);
        var token = Regex.Match(home, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

        var response = await client.PostAsync("/", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = "quick",
            ["__RequestVerificationToken"] = token,
        }), Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Matches("^/[a-z]+-[a-z]+$", response.Headers.Location?.AbsolutePath);
    }
}
