using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.AppLogic.Tests;

public sealed class NextcloudShareLinkTests
{
    [Theory]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789", "https://cloud.example.org/", "AbCdEf123456789", "")]
    [InlineData("https://cloud.example.org/index.php/s/AbCdEf123456789", "https://cloud.example.org/", "AbCdEf123456789", "")]
    [InlineData("https://example.org/nextcloud/s/AbCdEf123456789", "https://example.org/nextcloud/", "AbCdEf123456789", "")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=%2FAtemschutz", "https://cloud.example.org/", "AbCdEf123456789", "Atemschutz")]
    [InlineData("https://cloud.example.org:8443/s/AbCdEf123456789", "https://cloud.example.org:8443/", "AbCdEf123456789", "")]
    [InlineData("HTTPS://cloud.example.org/s/AbCdEf123456789", "https://cloud.example.org/", "AbCdEf123456789", "")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=%252e%252e", "https://cloud.example.org/", "AbCdEf123456789", "%2e%2e")]
    [InlineData("  https://cloud.example.org/s/AbCdEf123456789/  ", "https://cloud.example.org/", "AbCdEf123456789", "")]
    public void Accepts_public_share_links(string text, string expectedBase, string token, string root)
    {
        ArgumentNullException.ThrowIfNull(text);
        Assert.True(NextcloudShareLink.TryParse(text, out var link));
        Assert.Equal(expectedBase, link.Base.AbsoluteUri);
        Assert.Equal(token, link.Token);
        Assert.Equal(root, link.RootPath);
        Assert.Equal(text.Trim(), link.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("http://cloud.example.org/s/AbCdEf123456789")]
    [InlineData("https://cloud.example.org/f/12345")]
    [InlineData("https://cloud.example.org/s/abc")]
    [InlineData("https://cloud.example.org/s/AbC-dEf/../x")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789/../x")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=/../etc")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=%2Fa%5Cb")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=%00a")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=%2e%2e")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=/a//b")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=/./a")]
    [InlineData("https://u:p@cloud.example.org/s/AbCdEf123456789")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789/x")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789AbCdEf123456789AbCdEf123456789AbCdEf123456789abcde")]
    [InlineData("intent://cloud.example.org/s/AbCdEf123456789")]
    public void Rejects_anything_else(string? text)
    {
        Assert.False(NextcloudShareLink.TryParse(text, out var link));
        Assert.Null(link);
    }

    [Fact]
    public void Dav_roots_point_at_the_root_folder()
    {
        Assert.True(NextcloudShareLink.TryParse("https://cloud.example.org/s/AbCdEf123456789?path=/Atemschutz", out var link));
        Assert.Equal("https://cloud.example.org/public.php/dav/files/AbCdEf123456789/Atemschutz/", link.DavRoot.AbsoluteUri);
        Assert.Equal("https://cloud.example.org/public.php/webdav/Atemschutz/", link.LegacyDavRoot.AbsoluteUri);
    }

    [Fact]
    public void Dav_roots_escape_each_root_segment()
    {
        Assert.True(NextcloudShareLink.TryParse("https://cloud.example.org/s/AbCdEf123456789?path=/Alarm%20Pl%C3%A4ne/2026", out var link));
        Assert.Equal("Alarm Pläne/2026", link.RootPath);
        Assert.Equal("https://cloud.example.org/public.php/dav/files/AbCdEf123456789/Alarm%20Pl%C3%A4ne/2026/", link.DavRoot.AbsoluteUri);
    }

    [Fact]
    public void Dav_roots_of_a_share_root_end_at_the_token()
    {
        Assert.True(NextcloudShareLink.TryParse("https://example.org/nextcloud/s/AbCdEf123456789", out var link));
        Assert.Equal("https://example.org/nextcloud/public.php/dav/files/AbCdEf123456789/", link.DavRoot.AbsoluteUri);
        Assert.Equal("https://example.org/nextcloud/public.php/webdav/", link.LegacyDavRoot.AbsoluteUri);
    }

    [Fact]
    public void Host_is_shown_without_the_token()
    {
        Assert.True(NextcloudShareLink.TryParse("https://cloud.example.org/s/AbCdEf123456789", out var link));
        Assert.Equal("cloud.example.org", link.Host);
    }

    [Fact]
    public void Links_longer_than_the_cap_are_rejected()
    {
        var text = "https://cloud.example.org/s/AbCdEf123456789?path=/" + new string('a', NextcloudShareLink.MaxLinkLength);
        Assert.False(NextcloudShareLink.TryParse(text, out _));
    }

    [Fact]
    public void Link_exactly_at_the_cap_is_accepted()
    {
        const string Start = "https://cloud.example.org/s/AbCdEf123456789?path=/";
        var text = Start + new string('a', NextcloudShareLink.MaxLinkLength - Start.Length);

        Assert.Equal(NextcloudShareLink.MaxLinkLength, text.Length);
        Assert.True(NextcloudShareLink.TryParse(text, out _));
    }

    [Fact]
    public void To_string_does_not_contain_the_token()
    {
        Assert.True(NextcloudShareLink.TryParse("https://cloud.example.org/s/AbCdEf123456789", out var link));
        var text = link.ToString();
        Assert.DoesNotContain("AbCdEf123456789", text, StringComparison.Ordinal);
        Assert.Contains("cloud.example.org", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://cloud.example.org/index.php/s/AbCdEf123456789")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789/")]
    [InlineData("https://CLOUD.example.org/s/AbCdEf123456789")]
    public void Different_text_for_one_share_is_the_same_share(string other)
    {
        Assert.True(NextcloudShareLink.TryParse("https://cloud.example.org/s/AbCdEf123456789", out var link));
        Assert.True(NextcloudShareLink.TryParse(other, out var same));

        Assert.True(link.IsSameShare(same));
    }

    [Theory]
    [InlineData("https://cloud.example.org/s/ZzZzZz987654321")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=/Atemschutz")]
    [InlineData("https://other.example.org/s/AbCdEf123456789")]
    [InlineData("https://cloud.example.org/nextcloud/s/AbCdEf123456789")]
    [InlineData("https://cloud.example.org:8443/s/AbCdEf123456789")]
    public void Another_token_folder_or_server_is_another_share(string other)
    {
        Assert.True(NextcloudShareLink.TryParse("https://cloud.example.org/s/AbCdEf123456789", out var link));
        Assert.True(NextcloudShareLink.TryParse(other, out var different));

        Assert.False(link.IsSameShare(different));
    }

    [Fact]
    public void Link_is_found_inside_surrounding_text()
    {
        Assert.True(NextcloudShareLink.TryFind("Unterlagen der Wehr:\nhttps://cloud.example.org/s/AbCdEf123456789 Danke", out var link));

        Assert.Equal("https://cloud.example.org/s/AbCdEf123456789", link.Text);
    }

    [Fact]
    public void First_acceptable_link_wins()
    {
        Assert.True(NextcloudShareLink.TryFind(
            "http://nope.example/s/AbCdEf123456789 https://a.example/s/AAAAAAAAAAAA https://b.example/s/BBBBBBBBBBBB", out var link));

        Assert.Equal("a.example", link.Host);
    }

    [Theory]
    [InlineData("<https://cloud.example.org/s/AbCdEf123456789>")]
    [InlineData("(https://cloud.example.org/s/AbCdEf123456789).")]
    [InlineData("\"https://cloud.example.org/s/AbCdEf123456789\",")]
    [InlineData("„https://cloud.example.org/s/AbCdEf123456789“;")]
    [InlineData("['https://cloud.example.org/s/AbCdEf123456789']")]
    public void Quotes_and_brackets_around_a_link_are_stripped(string text)
    {
        Assert.True(NextcloudShareLink.TryFind(text, out var link));

        Assert.Equal("https://cloud.example.org/s/AbCdEf123456789", link.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Treffpunkt 19 Uhr, https://example.org/f/12345")]
    public void Text_without_a_share_link_finds_nothing(string? text)
    {
        Assert.False(NextcloudShareLink.TryFind(text, out var link));
        Assert.Null(link);
    }

    [Fact]
    public void Overlong_text_is_not_scanned()
    {
        var link = "https://cloud.example.org/s/AbCdEf123456789";
        var padding = new string(' ', (NextcloudShareLink.MaxLinkLength * 4) - link.Length + 1);

        Assert.False(NextcloudShareLink.TryFind(link + padding, out _));
        Assert.True(NextcloudShareLink.TryFind(link + padding[1..], out _));
    }
}
