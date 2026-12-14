using Pad.Web;

namespace Pad.Tests;

/// <summary>
/// Every page shows which release is running. CI builds a tag vX.Y.Z with -p:Version=X.Y.Z, which becomes the
/// assembly's informational version; the SDK appends "+commit" to it, which the page leaves out.
/// </summary>
public class AppVersionTests(PadFactory factory) : IClassFixture<PadFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("0.1.1", "v0.1.1")]
    [InlineData("0.1.1+7aaee77a2f4c9a4b4cb834aa5b972f5d617df829", "v0.1.1")]
    [InlineData("0.0.0-dev+abc", "v0.0.0-dev")]
    public void The_version_shows_the_release_without_build_metadata(string informational, string shown)
    {
        Assert.Equal(shown, AppVersion.Format(informational));
    }

    [Fact]
    public void A_build_without_a_release_version_says_it_is_a_dev_build()
    {
        Assert.Equal("v0.0.0-dev", AppVersion.Current);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/shopping")]
    public async Task Every_page_shows_the_running_version_in_the_bar(string path)
    {
        var html = await factory.CreateClient().GetStringAsync(path, Ct);

        Assert.Contains($"<span class=\"version\" title=\"Running version\">{AppVersion.Current}</span>", html);
    }
}
