using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.Tests;

// The dialer gets a tel: URI built from a fixed number. Anything that could make the dialer do
// more than show a number, a USSD code above all, never becomes one (#199).
public class TelUriTests
{
    [Theory]
    [InlineData("0800 190 9999", "tel:08001909999")]
    [InlineData("02203 908 6666", "tel:022039086666")]
    [InlineData("+49 800 190 9999", "tel:+498001909999")]
    [InlineData("112", "tel:112")]
    public void A_phone_number_becomes_its_tel_uri_without_spaces(string number, string expected)
    {
        Assert.True(TelUri.TryCreate(number, out var uri));
        Assert.Equal("tel", uri.Scheme);
        Assert.Equal(expected, uri.OriginalString);
    }

    [Theory]
    [InlineData("*#06#")]
    [InlineData("*100#")]
    [InlineData("0800 190 9999#")]
    [InlineData("0800;ext=1")]
    [InlineData("0800,1")]
    [InlineData("0800 190 999a")]
    [InlineData("tel:112")]
    [InlineData("++49 800")]
    [InlineData("49+800")]
    [InlineData("+")]
    [InlineData("   ")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("123456789012345678901")]
    public void Anything_but_digits_spaces_and_a_leading_plus_is_refused(string? number) =>
        Assert.False(TelUri.TryCreate(number, out _));

    [Fact]
    public void Twenty_digits_are_still_a_number() =>
        Assert.True(TelUri.TryCreate("12345678901234567890", out _));
}
