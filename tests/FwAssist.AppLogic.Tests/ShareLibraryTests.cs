using System.Net;
using System.Text;
using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.AppLogic.Tests;

public sealed class ShareLibraryTests : IDisposable
{
    private const string Host = "https://cloud.example.org";
    private const string NewPrefix = "/public.php/dav/files/AbCdEf123456789/";
    private const string LegacyPrefix = "/public.php/webdav/";

    private readonly FakeHandler _handler = new();
    private readonly HttpClient _http;
    private readonly string _root = Directory.CreateTempSubdirectory("fwassist-test-").FullName;

    public ShareLibraryTests() => _http = new HttpClient(_handler);

    private static NextcloudShareLink Link()
    {
        Assert.True(NextcloudShareLink.TryParse($"{Host}/s/AbCdEf123456789", out var link));
        return link;
    }

    private ShareLibrary Library() => new(_http, _root, TimeProvider.System);

    public void Dispose()
    {
        _http.Dispose();
        _handler.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private static string Folder(string href) =>
        $"<d:response><d:href>{href}</d:href><d:propstat><d:prop><d:resourcetype><d:collection/></d:resourcetype></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>";

    private static string File(string href) =>
        $"<d:response><d:href>{href}</d:href><d:propstat><d:prop><d:getcontentlength>5</d:getcontentlength><d:getetag>\"e\"</d:getetag><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>";

    private static HttpResponseMessage Multistatus(params string[] responses) =>
        new((HttpStatusCode)207) { Content = new StringContent($"<?xml version=\"1.0\"?><d:multistatus xmlns:d=\"DAV:\">{string.Concat(responses)}</d:multistatus>", Encoding.UTF8, "application/xml") };

    [Fact]
    public async Task Lists_subfolders_one_level_at_a_time()
    {
        var seen = new List<string>();
        _handler.Respond(r =>
        {
            Assert.Equal("PROPFIND", r.Method.Method);
            Assert.Equal("1", Assert.Single(r.Headers.GetValues("Depth")));
            Assert.Null(r.Headers.Authorization);
            seen.Add(r.RequestUri!.AbsolutePath);
            return r.RequestUri.AbsolutePath switch
            {
                NewPrefix => Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Atemschutz/"), File(NewPrefix + "Readme.pdf")),
                NewPrefix + "Atemschutz/" => Multistatus(Folder(NewPrefix + "Atemschutz/"), File(NewPrefix + "Atemschutz/Plan.pdf")),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            };
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal(["Readme.pdf", "Atemschutz/Plan.pdf"], files.Select(f => f.Path).ToArray());
        Assert.Equal([NewPrefix, NewPrefix + "Atemschutz/"], seen);
    }

    [Fact]
    public async Task Falls_back_to_the_legacy_endpoint_on_404()
    {
        var expected = Convert.ToBase64String(Encoding.UTF8.GetBytes("AbCdEf123456789:"));
        _handler.Respond(r =>
        {
            if (r.RequestUri!.AbsolutePath == NewPrefix)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            Assert.Equal("Basic", r.Headers.Authorization?.Scheme);
            Assert.Equal(expected, r.Headers.Authorization?.Parameter);
            return Multistatus(Folder(LegacyPrefix), File(LegacyPrefix + "Plan.pdf"));
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal("Plan.pdf", Assert.Single(files).Path);
        Assert.Null(_http.DefaultRequestHeaders.Authorization);
    }

    [Fact]
    public async Task Missing_share_on_both_endpoints_reports_not_found()
    {
        _handler.Respond(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Freigabe nicht gefunden – ist der Link noch gültig?", e.Message);
        Assert.Equal(2, _handler.Requests);
    }

    [Fact]
    public async Task Password_protected_share_is_named()
    {
        _handler.Respond(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe ist passwortgeschützt. Das wird noch nicht unterstützt.", e.Message);
    }

    [Fact]
    public async Task Other_statuses_name_the_code()
    {
        _handler.Respond(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Der Server antwortet mit einem Fehler (HTTP 500).", e.Message);
    }

    [Fact]
    public async Task Network_failure_is_a_share_exception()
    {
        _handler.Respond(_ => throw new HttpRequestException("boom"));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Keine Verbindung zum Server. Internetverbindung prüfen.", e.Message);
    }

    [Fact]
    public async Task Listing_larger_than_the_cap_is_refused()
    {
        _handler.Respond(_ => new HttpResponseMessage((HttpStatusCode)207)
        {
            Content = new UnknownLengthContent(new byte[(int)ShareLibrary.MaxListingBytes + 1]),
        });

        await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));
    }

    [Fact]
    public async Task Seventh_folder_level_is_not_entered()
    {
        var requested = new List<string>();
        _handler.Respond(r =>
        {
            requested.Add(r.RequestUri!.AbsolutePath);
            var here = r.RequestUri.AbsolutePath;
            return Multistatus(Folder(here), File(here + "f.pdf"), Folder(here + "d/"));
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal(7, requested.Count);
        Assert.Equal(7, files.Count);
        Assert.Equal("d/d/d/d/d/d/f.pdf", files[^1].Path);
        Assert.DoesNotContain(requested, p => p.EndsWith("/d/d/d/d/d/d/d/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task More_than_a_thousand_files_is_refused()
    {
        _handler.Respond(_ => Multistatus(Enumerable.Range(0, 1001).Select(i => File($"{NewPrefix}f{i}.pdf")).ToArray()));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe enthält zu viele Dateien.", e.Message);
    }

    [Fact]
    public async Task Exactly_a_thousand_files_is_accepted()
    {
        _handler.Respond(_ => Multistatus(Enumerable.Range(0, 1000).Select(i => File($"{NewPrefix}f{i}.pdf")).ToArray()));

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal(1000, files.Count);
    }

    [Fact]
    public async Task More_than_two_hundred_folders_is_refused()
    {
        _handler.Respond(r => r.RequestUri!.AbsolutePath == NewPrefix
            ? Multistatus(Enumerable.Range(0, 201).Select(i => Folder($"{NewPrefix}d{i}/")).ToArray())
            : Multistatus());

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe enthält zu viele Ordner.", e.Message);
        Assert.True(_handler.Requests <= 201);
    }

    [Fact]
    public async Task Redirect_to_another_host_is_refused()
    {
        _handler.Respond(r => new HttpResponseMessage((HttpStatusCode)207)
        {
            RequestMessage = new HttpRequestMessage(r.Method, "https://evil.example/public.php/dav/files/x/"),
            Content = new StringContent("<d:multistatus xmlns:d=\"DAV:\"/>"),
        });

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Der Server leitet auf eine andere Adresse um. Abgebrochen.", e.Message);
    }

    [Fact]
    public async Task Timeout_without_cancellation_is_the_network_message()
    {
        _handler.Respond(_ => throw new TaskCanceledException("timeout"));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Keine Verbindung zum Server. Internetverbindung prüfen.", e.Message);
    }

    [Fact]
    public async Task Missing_subfolder_mid_walk_reports_not_found()
    {
        _handler.Respond(r => r.RequestUri!.AbsolutePath == NewPrefix
            ? Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Gone/"))
            : new HttpResponseMessage(HttpStatusCode.NotFound));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Freigabe nicht gefunden – ist der Link noch gültig?", e.Message);
    }

    private sealed class UnknownLengthContent(byte[] body) : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(body).AsTask();

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private Func<HttpRequestMessage, HttpResponseMessage> _respond = _ => new HttpResponseMessage(HttpStatusCode.InternalServerError);

        public int Requests { get; private set; }

        public void Respond(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(_respond(request));
        }
    }
}
