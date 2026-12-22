using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.Tests;

// Ported with PhoneNumber from Lagebuch (lagebuch #700): a written number becomes an RFC 3966
// global number, or nothing.
public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("0171 2345678", "+491712345678")]
    [InlineData("01 71 / 1 23 45 67", "+491711234567")]
    [InlineData("(0171) 2345678", "+491712345678")]
    [InlineData("089 1234567-12", "+4989123456712")]
    [InlineData("0891234567", "+49891234567")]
    [InlineData("08141 / 123-456", "+498141123456")]
    [InlineData("030.23125.000", "+493023125000")]
    [InlineData("030 23125 000", "+493023125000")]
    [InlineData("+49 171 2345678", "+491712345678")]
    [InlineData("+49 (0)171 2345678", "+491712345678")]
    [InlineData("+49 (0) 8141 123456", "+498141123456")]
    [InlineData("0049 171 2345678", "+491712345678")]
    [InlineData("+43 1 234567", "+431234567")]
    [InlineData("0043 1 234567", "+431234567")]
    [InlineData(" 0171 2345678 ", "+491712345678")]
    public void The_dialable_form_is_an_RFC_3966_global_number(string typed, string expected)
    {
        Assert.True(PhoneNumber.TryGetGlobalNumber(typed, out var global));
        Assert.Equal(expected, global);
    }

    [Theory]

    // No Vorwahl and no country code: there is no way to make it global.
    // libphonenumber alone would read "6535823" as 06535 823, a number nobody typed.
    [InlineData("112")]
    [InlineData("1234-56")]
    [InlineData("6535823")]
    [InlineData("891234567")]

    // A country code without its + or 00 is no country code.
    [InlineData("49 89 1234567")]
    [InlineData("491712345678")]

    // An international prefix with no country code behind it.
    [InlineData("+0171 2345678")]
    [InlineData("000171 2345678")]

    // Not a number: letters, a USSD/MMI code, a DTMF pause, a URI parameter, another scheme.
    [InlineData("Zentrale 089 1234567")]
    [InlineData("*#06#")]
    [InlineData("0171#123")]
    [InlineData("0171,123")]
    [InlineData("0171;phone-context=+49")]
    [InlineData("0171 2345678;ext=12")]
    [InlineData("tel:0171 2345678")]
    [InlineData("javascript:alert(1)")]
    [InlineData("0171 2345678\r\nhttp://example.org")]
    [InlineData("+49+171")]
    [InlineData("0171\u00002345678")]
    [InlineData("030 23125–000")]

    // Too short to be a number, or implausibly long.
    [InlineData("0171")]
    [InlineData("0891")]
    [InlineData("01234567890123456789012")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_number_that_cannot_be_dialled_globally_has_no_dialable_form(string? typed)
    {
        Assert.False(PhoneNumber.TryGetGlobalNumber(typed, out var global));
        Assert.Null(global);
    }

    // The input cap is 64 characters: a longer value is not a number.
    [Theory]
    [InlineData(54, true)]
    [InlineData(55, false)]
    public void A_number_longer_than_the_cap_has_no_dialable_form(int spaces, bool dialable)
    {
        var typed = "089" + new string(' ', spaces) + "1234567";

        Assert.Equal(dialable, PhoneNumber.TryGetGlobalNumber(typed, out _));
    }
}
