using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Pad.Core;
using Pad.Web.Components.Pages;

namespace Pad.Tests;

/// <summary>Design B "Terminal": dark, monospace, a bar with the pad name and a footer with status and size.</summary>
public class PadDesignTests : BunitContext
{
    private readonly FakePadStore _store = new();
    private readonly PadOptions _options = new() { MaxBytes = 64 * 1024 };

    public PadDesignTests()
    {
        Services.AddSingleton<IPadStore>(_store);
        Services.AddSingleton<IPadChanges>(new FakePadChanges());
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        Services.AddSingleton(Options.Create(_options));
        Services.AddSingleton<SaveRateLimiter>();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private IRenderedComponent<PadPage> Open(string address) =>
        Render<PadPage>(p => p.Add(x => x.Address, address));

    [Fact]
    public void The_bar_links_home_and_shows_the_pad_name()
    {
        var page = Open("work/notes");

        var brand = page.Find("header.bar a.brand");
        Assert.Equal("/", brand.GetAttribute("href"));
        Assert.Equal("n20 pad", brand.TextContent.Trim());
        Assert.Equal("work/notes", page.Find("header.bar h1").TextContent);
    }

    [Theory]
    [InlineData(PadMode.Public, "Public", "badge")]
    [InlineData(PadMode.Private, "Private", "badge private")]
    public void The_bar_shows_which_instance_this_is(PadMode mode, string text, string cssClass)
    {
        _options.Mode = mode;

        var badge = Open("shopping").Find("header.bar .badge");

        Assert.Equal(text, badge.TextContent);
        Assert.Equal(cssClass, badge.GetAttribute("class"));
    }

    [Fact]
    public void The_footer_shows_the_size_against_the_limit_and_updates_while_typing()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");
        Assert.Equal("4 B of 64 KB", page.Find("footer.foot .size").TextContent);

        page.Find("textarea").Input(new string('x', 2048));

        Assert.Equal("2 KB of 64 KB", page.Find("footer.foot .size").TextContent);
        Assert.NotNull(page.Find("footer.foot [role=status]"));
    }

    [Fact]
    public void The_text_area_does_not_autocorrect_or_spellcheck()
    {
        // Pads hold commands, codes and links: phones must not "fix" them.
        var textarea = Open("shopping").Find("textarea");

        Assert.Equal("false", textarea.GetAttribute("spellcheck"));
        Assert.Equal("off", textarea.GetAttribute("autocorrect"));
        Assert.Equal("off", textarea.GetAttribute("autocapitalize"));
    }
}

public class ByteSizeTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(231, "231 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(65536, "64 KB")]
    [InlineData(1048576, "1 MB")]
    public void Sizes_read_like_people_say_them(long bytes, string expected)
    {
        Assert.Equal(expected, ByteSize.Format(bytes));
    }
}
