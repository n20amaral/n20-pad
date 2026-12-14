using Pad.Core;

namespace Pad.Tests;

public class PadNameTests
{
    [Theory]
    [InlineData("shopping", "shopping")]
    [InlineData("Shopping", "shopping")]            // case-insensitive: one pad per name
    [InlineData("work/notes", "work/notes")]        // nested names are allowed
    [InlineData("/work/notes/", "work/notes")]      // surrounding slashes are ignored
    [InlineData("a-b_c/123", "a-b_c/123")]
    public void Valid_names_are_normalised(string input, string expected)
    {
        Assert.True(PadName.TryParse(input, out var name));
        Assert.Equal(expected, name!.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("has space")]
    [InlineData("dots.not.allowed")]
    [InlineData("work//notes")]                     // empty segment
    [InlineData("çedilha")]                         // only a-z, 0-9, '-', '_' and '/'
    [InlineData("..")]
    public void Invalid_names_are_rejected(string? input)
    {
        Assert.False(PadName.TryParse(input, out var name));
        Assert.Null(name);
    }

    [Fact]
    public void Names_are_limited_to_100_characters()
    {
        Assert.True(PadName.TryParse(new string('a', 100), out _));
        Assert.False(PadName.TryParse(new string('a', 101), out _));
    }
}
