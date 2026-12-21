using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.Tests;

public sealed class MailUriTests
{
    [Theory]
    [InlineData("leitstelle@musterkreis.example", "mailto:leitstelle@musterkreis.example")]
    [InlineData("  max.mustermann+ff@ff-musterstadt.example  ", "mailto:max.mustermann+ff@ff-musterstadt.example")]
    [InlineData("o'brien_1@a.b.example", "mailto:o'brien_1@a.b.example")]
    public void A_plain_address_becomes_a_mailto_uri(string address, string expected)
    {
        Assert.True(MailUri.TryCreate(address, out var uri));
        Assert.Equal(expected, uri.OriginalString);
    }

    // Each of these could set a subject, a body or another recipient in the mail app, or is no address.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a@b.example?subject=x")]
    [InlineData("a@b.example?body=x")]
    [InlineData("a@b.example&cc=c@d.example")]
    [InlineData("a%40b@c.example")]
    [InlineData("a#b@c.example")]
    [InlineData("a@b.example\r\nbcc:c@d.example")]
    [InlineData("a b@c.example")]
    [InlineData("a@b@c.example")]
    [InlineData("@b.example")]
    [InlineData("a@")]
    [InlineData("a@localhost")]
    [InlineData("a@-b.example")]
    [InlineData("a@b-.example")]
    [InlineData("a@b..example")]
    [InlineData(".a@b.example")]
    [InlineData("a.@b.example")]
    [InlineData("a..b@c.example")]
    [InlineData("mailto:a@b.example")]
    [InlineData("jürgen@b.example")]
    [InlineData("a@münchen.example")]
    public void Anything_else_is_refused(string? address)
    {
        Assert.False(MailUri.TryCreate(address, out var uri));
        Assert.Null(uri);
    }

    [Fact]
    public void The_address_holds_its_length_caps()
    {
        var local64 = new string('a', 64);
        Assert.True(MailUri.TryCreate(local64 + "@b.example", out _));
        Assert.False(MailUri.TryCreate(local64 + "a@b.example", out _));

        var label63 = new string('b', 63);
        Assert.True(MailUri.TryCreate("a@" + label63 + ".example", out _));
        Assert.False(MailUri.TryCreate("a@" + label63 + "b.example", out _));

        // 254 in all: "a@" and labels of 63 joined by dots, ending in ".de".
        var domain = string.Join('.', Enumerable.Repeat(label63, 3)) + "." + new string('c', 254 - 2 - (3 * 64) - 3) + ".de";
        Assert.Equal(MailUri.MaxLength, ("a@" + domain).Length);
        Assert.True(MailUri.TryCreate("a@" + domain, out _));
        Assert.False(MailUri.TryCreate("aa@" + domain, out _));
    }
}
