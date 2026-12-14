using System.Text;
using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.AppLogic.Tests;

public sealed class DavMultistatusTests
{
    private static readonly Uri Root = new("https://cloud.example.org/public.php/dav/files/TOKEN/");

    private static MemoryStream Xml(string text) => new(Encoding.UTF8.GetBytes(text));

    private static string Wrap(string responses) =>
        $"""
        <?xml version="1.0"?>
        <d:multistatus xmlns:d="DAV:" xmlns:oc="http://owncloud.org/ns">{responses}</d:multistatus>
        """;

    private static string FileResponse(string href) =>
        $"""
        <d:response><d:href>{href}</d:href><d:propstat><d:prop>
        <d:getcontentlength>5</d:getcontentlength><d:resourcetype/>
        </d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
        """;

    [Fact]
    public void Lists_files_and_folders_below_the_root()
    {
        using var xml = Xml(Wrap("""
            <d:response><d:href>/public.php/dav/files/TOKEN/</d:href><d:propstat><d:prop>
            <d:resourcetype><d:collection/></d:resourcetype></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            <d:response><d:href>/public.php/dav/files/TOKEN/Atemschutz/</d:href><d:propstat><d:prop>
            <d:resourcetype><d:collection/></d:resourcetype></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            <d:response><d:href>/public.php/dav/files/TOKEN/Atemschutz/Plan.pdf</d:href><d:propstat><d:prop>
            <d:getcontentlength>1234</d:getcontentlength><d:getetag>"abc"</d:getetag>
            <d:getlastmodified>Tue, 01 Dec 2026 10:00:00 GMT</d:getlastmodified>
            <d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Equal(0, rejected);
        Assert.Equal(3, entries.Count);
        Assert.Equal((string.Empty, string.Empty, true), (entries[0].Path, entries[0].Name, entries[0].IsFolder));
        Assert.Equal(("Atemschutz", "Atemschutz", true), (entries[1].Path, entries[1].Name, entries[1].IsFolder));
        var file = entries[2];
        Assert.Equal("Atemschutz/Plan.pdf", file.Path);
        Assert.Equal("Plan.pdf", file.Name);
        Assert.False(file.IsFolder);
        Assert.Equal(1234, file.Size);
        Assert.Equal("abc", file.ETag);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero), file.Modified);
    }

    [Fact]
    public void Root_display_name_is_read_for_the_listed_folder()
    {
        using var xml = Xml(Wrap("""
            <d:response><d:href>/public.php/dav/files/TOKEN/</d:href><d:propstat><d:prop>
            <d:displayname>FF Musterstadt</d:displayname>
            <d:resourcetype><d:collection/></d:resourcetype></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        var root = Assert.Single(DavMultistatus.Parse(xml, Root, out _));

        Assert.Equal("FF Musterstadt", root.Name);
    }

    [Fact]
    public void Display_name_of_a_child_does_not_rename_it()
    {
        using var xml = Xml(Wrap("""
            <d:response><d:href>/public.php/dav/files/TOKEN/Plan.pdf</d:href><d:propstat><d:prop>
            <d:displayname>Etwas anderes</d:displayname><d:getcontentlength>5</d:getcontentlength><d:resourcetype/>
            </d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        var child = Assert.Single(DavMultistatus.Parse(xml, Root, out _));

        Assert.Equal("Plan.pdf", child.Name);
    }

    [Fact]
    public void Href_is_percent_decoded_into_the_display_name()
    {
        using var xml = Xml(Wrap(FileResponse("/public.php/dav/files/TOKEN/Einsatzplan%20%C3%96lspur%2050%25.pdf")));

        var entries = DavMultistatus.Parse(xml, Root, out _);

        Assert.Equal("Einsatzplan Ölspur 50%.pdf", Assert.Single(entries).Name);
    }

    [Fact]
    public void Absolute_href_on_the_same_host_is_accepted()
    {
        using var xml = Xml(Wrap(FileResponse("https://cloud.example.org/public.php/dav/files/TOKEN/a.pdf")));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Equal(0, rejected);
        Assert.Equal("a.pdf", Assert.Single(entries).Path);
    }

    [Fact]
    public void Href_outside_the_root_is_dropped()
    {
        using var xml = Xml(Wrap(
            FileResponse("/public.php/dav/files/OTHER/x.pdf")
            + FileResponse("/public.php/dav/files/TOKEN/../x.pdf")
            + FileResponse("/public.php/dav/files/TOKEN/%2E%2E/x.pdf")
            + FileResponse("https://evil.example/public.php/dav/files/TOKEN/x.pdf")));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Empty(entries);
        Assert.Equal(4, rejected);
    }

    [Theory]
    [InlineData("/public.php/dav/files/TOKEN/a%5Cb.pdf")]
    [InlineData("/public.php/dav/files/TOKEN/a%2Fb.pdf")]
    [InlineData("/public.php/dav/files/TOKEN/a%00b.pdf")]
    [InlineData("/public.php/dav/files/TOKEN/a//b.pdf")]
    [InlineData("/public.php/dav/files/TOKEN/./b.pdf")]
    [InlineData("http://cloud.example.org/public.php/dav/files/TOKEN/b.pdf")]
    [InlineData("https://cloud.example.org:8443/public.php/dav/files/TOKEN/b.pdf")]
    [InlineData("/")]
    [InlineData("https://cloud.example.org")]
    [InlineData("/public.php/dav/files/token/b.pdf")]
    public void Hostile_hrefs_are_dropped(string href)
    {
        using var xml = Xml(Wrap(FileResponse(href)));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Empty(entries);
        Assert.Equal(1, rejected);
    }

    [Fact]
    public void Negative_size_drops_the_entry_and_missing_size_is_zero()
    {
        using var xml = Xml(Wrap(
            """
            <d:response><d:href>/public.php/dav/files/TOKEN/neg.pdf</d:href><d:propstat><d:prop>
            <d:getcontentlength>-1</d:getcontentlength><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            <d:response><d:href>/public.php/dav/files/TOKEN/none.pdf</d:href><d:propstat><d:prop>
            <d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Equal(1, rejected);
        var entry = Assert.Single(entries);
        Assert.Equal(0, entry.Size);
    }

    [Fact]
    public void Document_type_definition_is_refused()
    {
        using var xml = Xml("""
            <?xml version="1.0"?>
            <!DOCTYPE d:multistatus [<!ENTITY x "y">]>
            <d:multistatus xmlns:d="DAV:">&x;</d:multistatus>
            """);

        Assert.Throws<ShareException>(() => DavMultistatus.Parse(xml, Root, out _));
    }

    [Fact]
    public void Malformed_xml_is_a_share_exception()
    {
        using var xml = Xml("<d:multistatus xmlns:d=\"DAV:\"><d:response>");

        Assert.Throws<ShareException>(() => DavMultistatus.Parse(xml, Root, out _));
    }

    [Fact]
    public void Root_without_trailing_slash_is_refused()
    {
        using var xml = Xml(Wrap(string.Empty));

        Assert.Throws<ArgumentException>(() => DavMultistatus.Parse(xml, new Uri("https://cloud.example.org/dav/files/TOKEN"), out _));
    }

    [Fact]
    public void Duplicate_href_keeps_the_first_entry_and_counts_the_rest()
    {
        using var xml = Xml(Wrap(
            FileResponse("/public.php/dav/files/TOKEN/a.pdf")
            + FileResponse("/public.php/dav/files/TOKEN/a%2Epdf")));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Single(entries);
        Assert.Equal(1, rejected);
    }

    [Theory]
    [InlineData("/public.php/dav/files/TOKEN/plan%E2%80%AEfdp.exe")]
    [InlineData("/public.php/dav/files/TOKEN/a%E2%80%8Bb.pdf")]
    [InlineData("/public.php/dav/files/TOKEN/a%F3%A0%80%81b.pdf")]
    public void Format_characters_in_a_name_are_refused(string href)
    {
        using var xml = Xml(Wrap(FileResponse(href)));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Empty(entries);
        Assert.Equal(1, rejected);
    }

    [Theory]
    [InlineData("/public.php/dav/files/TOKEN/a.pdf?x=1")]
    [InlineData("/public.php/dav/files/TOKEN/a.pdf#frag")]
    public void Query_and_fragment_are_cut_from_the_href(string href)
    {
        using var xml = Xml(Wrap(FileResponse(href)));

        var entries = DavMultistatus.Parse(xml, Root, out var rejected);

        Assert.Equal(0, rejected);
        Assert.Equal("a.pdf", Assert.Single(entries).Path);
    }

    [Theory]
    [InlineData("""<html xmlns="http://www.w3.org/1999/xhtml"><body>Wartung</body></html>""")]
    [InlineData("""<d:error xmlns:d="DAV:"><d:response><d:href>/public.php/dav/files/TOKEN/a.pdf</d:href></d:response></d:error>""")]
    public void Xml_that_is_not_a_multistatus_is_a_share_exception(string text)
    {
        using var xml = Xml(text);

        var e = Assert.Throws<ShareException>(() => DavMultistatus.Parse(xml, Root, out _));

        Assert.Equal("Die Antwort des Servers ist unlesbar.", e.Message);
    }

    [Fact]
    public void Response_nested_below_another_element_is_not_read()
    {
        using var xml = Xml(Wrap($"<d:prop>{FileResponse("/public.php/dav/files/TOKEN/a.pdf")}</d:prop>{FileResponse("/public.php/dav/files/TOKEN/b.pdf")}"));

        var entry = Assert.Single(DavMultistatus.Parse(xml, Root, out var rejected));

        Assert.Equal("b.pdf", entry.Path);
        Assert.Equal(0, rejected);
    }

    [Theory]
    [InlineData("HTTP/1.1 403 Forbidden")]
    [InlineData("HTTP/1.1 404 Not Found")]
    [InlineData("HTTP/1.1 199 Odd")]
    [InlineData("HTTP/1.1 300 Multiple Choices")]
    [InlineData("garbage")]
    public void Response_with_a_failed_status_of_its_own_is_rejected(string status)
    {
        using var xml = Xml(Wrap($"""
            <d:response><d:href>/public.php/dav/files/TOKEN/</d:href><d:status>{status}</d:status></d:response>
            {FileResponse("/public.php/dav/files/TOKEN/a.pdf")}
            """));

        var entry = Assert.Single(DavMultistatus.Parse(xml, Root, out var rejected));

        Assert.Equal("a.pdf", entry.Path);
        Assert.Equal(1, rejected);
    }

    [Theory]
    [InlineData("HTTP/1.1 200 OK")]
    [InlineData("HTTP/1.1 299 Fine")]
    public void Response_with_a_successful_status_of_its_own_is_read(string status)
    {
        using var xml = Xml(Wrap($"""
            <d:response><d:href>/public.php/dav/files/TOKEN/a.pdf</d:href><d:status>{status}</d:status>
            <d:propstat><d:prop><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        var entry = Assert.Single(DavMultistatus.Parse(xml, Root, out var rejected));

        Assert.Equal("a.pdf", entry.Path);
        Assert.Equal(0, rejected);
    }

    // Without a known type a folder would read as a file, and the documents in it would be lost.
    [Theory]
    [InlineData("<d:propstat><d:prop><d:getcontentlength>5</d:getcontentlength></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat>")]
    [InlineData("<d:propstat><d:prop><d:getcontentlength>5</d:getcontentlength></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat><d:propstat><d:prop><d:resourcetype/></d:prop><d:status>HTTP/1.1 404 Not Found</d:status></d:propstat>")]
    [InlineData("<d:propstat><d:prop><d:resourcetype><d:collection/></d:resourcetype></d:prop></d:propstat>")]
    public void Entry_without_a_successful_resourcetype_is_rejected(string propstats)
    {
        using var xml = Xml(Wrap($"""
            <d:response><d:href>/public.php/dav/files/TOKEN/Atemschutz</d:href>{propstats}</d:response>
            {FileResponse("/public.php/dav/files/TOKEN/a.pdf")}
            """));

        var entry = Assert.Single(DavMultistatus.Parse(xml, Root, out var rejected));

        Assert.Equal("a.pdf", entry.Path);
        Assert.Equal(1, rejected);
    }

    [Fact]
    public void Properties_of_a_failed_propstat_are_ignored()
    {
        using var xml = Xml(Wrap("""
            <d:response><d:href>/public.php/dav/files/TOKEN/a.pdf</d:href>
            <d:propstat><d:prop><d:getcontentlength>999</d:getcontentlength><d:getetag>"bad"</d:getetag></d:prop>
            <d:status>HTTP/1.1 404 Not Found</d:status></d:propstat>
            <d:propstat><d:prop><d:getcontentlength>7</d:getcontentlength><d:getetag>"ok"</d:getetag><d:resourcetype/></d:prop>
            <d:status>HTTP/1.1 200 OK</d:status></d:propstat>
            </d:response>
            """));

        var entry = Assert.Single(DavMultistatus.Parse(xml, Root, out _));

        Assert.Equal(7, entry.Size);
        Assert.Equal("ok", entry.ETag);
    }

    // The same rule as for a GET's ETag header, so the two can be compared.
    [Theory]
    [InlineData("\"abc\"")]
    [InlineData("W/\"abc\"")]
    [InlineData(" abc ")]
    public void Etag_is_read_without_its_weak_mark_and_quotes(string etag)
    {
        using var xml = Xml(Wrap($"""
            <d:response><d:href>/public.php/dav/files/TOKEN/a.pdf</d:href><d:propstat><d:prop>
            <d:getetag>{etag}</d:getetag><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        Assert.Equal("abc", Assert.Single(DavMultistatus.Parse(xml, Root, out _)).ETag);
    }

    [Theory]
    [InlineData("<d:getlastmodified>yesterday-ish</d:getlastmodified>")]
    [InlineData("")]
    public void Unusable_modified_time_is_min_value(string property)
    {
        using var xml = Xml(Wrap($"""
            <d:response><d:href>/public.php/dav/files/TOKEN/a.pdf</d:href><d:propstat><d:prop>{property}<d:resourcetype/></d:prop>
            <d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>
            """));

        var entry = Assert.Single(DavMultistatus.Parse(xml, Root, out _));

        Assert.Equal(DateTimeOffset.MinValue, entry.Modified);
    }

    [Fact]
    public void Display_name_of_exactly_the_cap_is_kept_whole()
    {
        var name = new string('x', DavMultistatus.MaxNameLength);

        Assert.Equal(name, DavMultistatus.CleanDisplayName(name));
    }

    [Fact]
    public void Display_name_one_over_the_cap_is_cut_to_the_cap()
    {
        var name = new string('x', DavMultistatus.MaxNameLength + 1);

        Assert.Equal(new string('x', DavMultistatus.MaxNameLength), DavMultistatus.CleanDisplayName(name));
    }

    [Fact]
    public void Cut_never_ends_on_half_of_a_surrogate_pair()
    {
        // The emoji's high surrogate sits at the last place the cut keeps.
        var name = new string('x', DavMultistatus.MaxNameLength - 1) + "\U0001F692" + "yy";

        Assert.Equal(new string('x', DavMultistatus.MaxNameLength - 1), DavMultistatus.CleanDisplayName(name));
    }

    [Fact]
    public void Display_name_with_a_format_character_outside_the_basic_plane_is_empty()
    {
        Assert.Equal(string.Empty, DavMultistatus.CleanDisplayName("FF\U000E0001 Musterstadt"));
    }

    [Fact]
    public void Display_name_with_a_character_outside_the_basic_plane_is_kept()
    {
        Assert.Equal("FF \U0001F692", DavMultistatus.CleanDisplayName("FF \U0001F692"));
    }

    [Fact]
    public void Display_name_is_trimmed()
    {
        Assert.Equal("FF Musterstadt", DavMultistatus.CleanDisplayName("  FF Musterstadt  "));
    }
}
