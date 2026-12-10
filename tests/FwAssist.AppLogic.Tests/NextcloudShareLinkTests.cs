using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.AppLogic.Tests;

public sealed class NextcloudShareLinkTests
{
    [Theory]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789", "https://cloud.example.org/", "AbCdEf123456789", "")]
    [InlineData("https://cloud.example.org/index.php/s/AbCdEf123456789", "https://cloud.example.org/", "AbCdEf123456789", "")]
    [InlineData("https://example.org/nextcloud/s/AbCdEf123456789", "https://example.org/nextcloud/", "AbCdEf123456789", "")]
    [InlineData("https://cloud.example.org/s/AbCdEf123456789?path=%2FAtemschutz", "https://cloud.example.org/", "AbCdEf123456789", "Atemschutz")]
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
}
