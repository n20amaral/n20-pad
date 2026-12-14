using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pad.Core;
using Pad.Web.Components.Pages;

namespace Pad.Tests;

public class PadPageTests : BunitContext
{
    private readonly FakePadStore _store = new();

    public PadPageTests()
    {
        Services.AddSingleton<IPadStore>(_store);
        Services.AddSingleton(Options.Create(new PadOptions { MaxBytes = 10 }));
    }

    private IRenderedComponent<PadPage> Open(string address) =>
        Render<PadPage>(p => p.Add(x => x.Address, address));

    [Fact]
    public void Shows_the_saved_text()
    {
        _store.Pads["shopping"] = "milk";

        var page = Open("shopping");

        Assert.Equal("milk", page.Find("textarea").GetAttribute("value") ?? page.Find("textarea").TextContent);
    }

    [Fact]
    public void Save_stores_the_text_and_says_so()
    {
        var page = Open("shopping");

        page.Find("textarea").Change("eggs");
        page.Find("form").Submit();

        Assert.Equal("eggs", _store.Pads["shopping"]);
        Assert.Contains("Saved", page.Find("[role=status]").TextContent);
    }

    [Fact]
    public void Clearing_the_text_and_saving_deletes_the_pad()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");

        page.Find("textarea").Change("");
        page.Find("form").Submit();

        Assert.False(_store.Pads.ContainsKey("shopping"));
    }

    [Fact]
    public void Text_over_the_size_limit_is_refused_with_a_message()
    {
        _store.Pads["shopping"] = "milk";
        var page = Open("shopping");

        page.Find("textarea").Change("12345678901"); // 11 bytes, limit is 10
        page.Find("form").Submit();

        Assert.Equal("milk", _store.Pads["shopping"]);
        Assert.Contains("too long", page.Find(".validation-message").TextContent);
    }

    [Fact]
    public void The_limit_counts_bytes_not_characters()
    {
        var page = Open("shopping");

        page.Find("textarea").Change("ééééée"); // 6 characters, 12 UTF-8 bytes
        page.Find("form").Submit();

        Assert.False(_store.Pads.ContainsKey("shopping"));
    }
}
