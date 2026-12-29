using System.Net;
using System.Text;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.Testing;
using static FwAssist.AppLogic.Tests.DavFixtures;

namespace FwAssist.AppLogic.Tests;

public sealed class ShareLibraryTests : IDisposable
{
    private const string Host = "https://cloud.example.org";
    private const string NewPrefix = "/public.php/dav/files/AbCdEf123456789/";
    private const string LegacyPrefix = "/public.php/webdav/";
    private const string TokenB = "ZzZzZz987654321";
    private const string NoConnection = "Keine Verbindung zum Server. Internetverbindung prüfen.";

    private readonly FakeHandler _handler = new();
    private readonly HttpClient _http;
    private readonly string _root = Directory.CreateTempSubdirectory("fwassist-test-").FullName;

    public ShareLibraryTests() => _http = new HttpClient(_handler);

    private static NextcloudShareLink Link()
    {
        Assert.True(NextcloudShareLink.TryParse($"{Host}/s/AbCdEf123456789", out var link));
        return link;
    }

    private readonly FakeTimeProvider _time = new();

    private ShareLibrary Library() => new(_http, _root, _time);

    public void Dispose()
    {
        _http.Dispose();
        _handler.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Lists_subfolders_one_level_at_a_time()
    {
        var seen = new List<string>();
        _handler.Respond(r =>
        {
            Assert.Equal("PROPFIND", r.Method.Method);
            Assert.Equal("1", Assert.Single(r.Headers.GetValues("Depth")));
            Assert.Equal("XMLHttpRequest", Assert.Single(r.Headers.GetValues("X-Requested-With")));
            Assert.Null(r.Headers.Authorization);
            seen.Add(RequestPath(r));
            return RequestPath(r) switch
            {
                NewPrefix => Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Atemschutz/"), DavFile(NewPrefix + "Readme.pdf")),
                NewPrefix + "Atemschutz/" => Multistatus(Folder(NewPrefix + "Atemschutz/"), DavFile(NewPrefix + "Atemschutz/Plan.pdf")),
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
            if (RequestPath(r) == NewPrefix)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            Assert.Equal("Basic", r.Headers.Authorization?.Scheme);
            Assert.Equal(expected, r.Headers.Authorization?.Parameter);
            return Multistatus(Folder(LegacyPrefix), DavFile(LegacyPrefix + "Plan.pdf"));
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

    // Android's own handler refuses PROPFIND with a WebException; it once crashed the app (#182).
    [Fact]
    public async Task Handler_web_exception_while_listing_is_the_network_message()
    {
        _handler.Respond(_ => throw new WebException("Expected one of [GET] but was PROPFIND"));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Keine Verbindung zum Server. Internetverbindung prüfen.", e.Message);
    }

    [Fact]
    public async Task Handler_web_exception_while_syncing_keeps_nothing_and_is_the_network_message()
    {
        _handler.Respond(_ => throw new WebException("Expected one of [GET] but was PROPFIND"));
        var library = Library();

        var e = await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("Keine Verbindung zum Server. Internetverbindung prüfen.", e.Message);
        Assert.Empty(RootFiles());
    }

    [Fact]
    public async Task Listing_larger_than_the_cap_is_refused()
    {
        _handler.Respond(_ => new HttpResponseMessage((HttpStatusCode)207)
        {
            Content = new UnknownLengthContent(new byte[(int)ShareLibrary.MaxListingBytes + 1]),
        });

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Antwort des Servers ist zu groß.", e.Message);
    }

    [Fact]
    public async Task Sixth_folder_level_is_listed()
    {
        var requested = new List<string>();
        _handler.Respond(r =>
        {
            var here = RequestPath(r);
            requested.Add(here);
            var level = here[NewPrefix.Length..].Count(c => c == '/');
            return level < ShareLibrary.MaxDepth
                ? Multistatus(Folder(here), DavFile(here + "f.pdf"), Folder(here + "d/"))
                : Multistatus(Folder(here), DavFile(here + "f.pdf"));
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal(7, requested.Count);
        Assert.Equal(7, files.Count);
        Assert.Equal("d/d/d/d/d/d/f.pdf", files[^1].Path);
    }

    // Leaving a deeper folder out would commit the share without its documents, and say nothing.
    [Fact]
    public async Task Folder_below_the_sixth_level_fails_the_listing()
    {
        var requested = new List<string>();
        _handler.Respond(r =>
        {
            requested.Add(RequestPath(r));
            var here = RequestPath(r);
            return Multistatus(Folder(here), DavFile(here + "f.pdf"), Folder(here + "d/"));
        });

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe ist zu tief verschachtelt.", e.Message);
        Assert.DoesNotContain(requested, p => p.EndsWith("/d/d/d/d/d/d/d/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Exactly_the_folder_cap_is_listed()
    {
        var requested = new List<string>();
        _handler.Respond(r =>
        {
            requested.Add(RequestPath(r));
            return RequestPath(r) == NewPrefix
                ? Multistatus(new[] { Folder(NewPrefix) }.Concat(Enumerable.Range(0, ShareLibrary.MaxFolders).Select(i => Folder($"{NewPrefix}d{i}/"))).ToArray())
                : Multistatus(Folder(RequestPath(r)));
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Empty(files);
        Assert.Equal(1 + ShareLibrary.MaxFolders, requested.Count);
        Assert.Contains($"{NewPrefix}d{ShareLibrary.MaxFolders - 1}/", requested);
    }

    // A Depth: 1 answer names the folder and its children; a grandchild would be listed twice.
    [Fact]
    public async Task Grandchild_in_a_folder_listing_fails_it()
    {
        _handler.Respond(r => RequestPath(r) == NewPrefix
            ? Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Atemschutz/"), DavFile(NewPrefix + "Atemschutz/Plan.pdf"))
            : Multistatus(Folder(RequestPath(r)), DavFile(RequestPath(r) + "Plan.pdf")));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Der Server hat ungültige Einträge geliefert. Die vorhandenen Dokumente bleiben erhalten.", e.Message);
    }

    // Folders are listed when their turn comes, so a share already over the file cap stops listing.
    [Fact]
    public async Task No_further_folder_is_listed_once_the_file_cap_is_passed()
    {
        var requested = new List<string>();
        _handler.Respond(r =>
        {
            var here = RequestPath(r);
            requested.Add(here);
            return here == NewPrefix
                ? Multistatus(Folder(NewPrefix), Folder(NewPrefix + "a/"), Folder(NewPrefix + "b/"))
                : Multistatus([Folder(here), .. Enumerable.Range(0, ShareLibrary.MaxFiles + 1).Select(i => DavFile($"{here}f{i}.pdf"))]);
        });

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe enthält zu viele Dateien.", e.Message);
        Assert.DoesNotContain(NewPrefix + "b/", requested);
    }

    [Fact]
    public async Task One_folder_over_the_cap_is_refused()
    {
        _handler.Respond(r => RequestPath(r) == NewPrefix
            ? Multistatus(new[] { Folder(NewPrefix) }.Concat(Enumerable.Range(0, ShareLibrary.MaxFolders + 1).Select(i => Folder($"{NewPrefix}d{i}/"))).ToArray())
            : Multistatus(Folder(RequestPath(r))));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe enthält zu viele Ordner.", e.Message);
    }

    [Fact]
    public async Task More_than_a_thousand_files_is_refused()
    {
        _handler.Respond(_ => Multistatus([Folder(NewPrefix), .. Enumerable.Range(0, 1001).Select(i => DavFile($"{NewPrefix}f{i}.pdf"))]));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Die Freigabe enthält zu viele Dateien.", e.Message);
    }

    [Fact]
    public async Task Exactly_a_thousand_files_is_accepted()
    {
        _handler.Respond(_ => Multistatus([Folder(NewPrefix), .. Enumerable.Range(0, 1000).Select(i => DavFile($"{NewPrefix}f{i}.pdf"))]));

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal(1000, files.Count);
    }

    [Fact]
    public async Task More_than_two_hundred_folders_is_refused()
    {
        _handler.Respond(r => RequestPath(r) == NewPrefix
            ? Multistatus([Folder(NewPrefix), .. Enumerable.Range(0, 201).Select(i => Folder($"{NewPrefix}d{i}/"))])
            : Multistatus(Folder(RequestPath(r))));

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
        _handler.Respond(r => RequestPath(r) == NewPrefix
            ? Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Gone/"))
            : new HttpResponseMessage(HttpStatusCode.NotFound));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Freigabe nicht gefunden – ist der Link noch gültig?", e.Message);
    }

    private static NextcloudShareLink LinkB()
    {
        Assert.True(NextcloudShareLink.TryParse($"{Host}/s/{TokenB}", out var link));
        return link;
    }

    // GetETag is the ETag header of the GET, raw as a server sends it; null sends none.
    private sealed record Remote(string ETag, Func<HttpContent> Body, long? ListedSize = null, string? GetETag = null);

    private readonly Dictionary<string, Dictionary<string, Remote>> _shares = new() { ["AbCdEf123456789"] = [], [TokenB] = [] };
    private readonly List<string> _gets = [];
    private readonly HashSet<string> _failing = [];
    private readonly List<string> _extraResponses = [];

    private static Remote Text(string etag, string body) => new(etag, () => new StringContent(body), Encoding.UTF8.GetByteCount(body));

    // A flat share served from _shares; every GET is recorded in _gets.
    private void Serve()
    {
        _handler.Respond(r =>
        {
            var path = RequestPath(r);
            var token = path["/public.php/dav/files/".Length..].Split('/')[0];
            var files = _shares[token];
            var prefix = $"/public.php/dav/files/{token}/";
            if (r.Method.Method == "PROPFIND")
            {
                return Multistatus([Folder(prefix), .. files.Select(f => FileOfSize(prefix + Uri.EscapeDataString(f.Key), f.Value.ListedSize ?? 5, f.Value.ETag)), .. _extraResponses]);
            }

            var name = Uri.UnescapeDataString(path[prefix.Length..]);
            _gets.Add(token + "/" + name);
            if (_failing.Contains(name))
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            }

            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = files[name].Body() };
            if (files[name].GetETag is { } etag)
            {
                Assert.True(response.Headers.TryAddWithoutValidation("ETag", etag));
            }

            return response;
        });
    }

    private Dictionary<string, Remote> ShareA => _shares["AbCdEf123456789"];

    private string[] RootFiles() => Directory.EnumerateFiles(_root).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public async Task First_sync_downloads_every_file_and_writes_the_index()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Liste.pdf"] = Text("b", "liste");
        Serve();
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(2, report.Downloaded);
        var current = Assert.IsType<ShareIndex>(library.Current);
        Assert.Equal(_time.GetUtcNow(), current.LastSync);
        Assert.Equal(Link().Text, current.Link);
        foreach (var d in current.Documents)
        {
            Assert.Matches("^[0-9a-f]{64}\\.pdf$", d.LocalFile);
            Assert.True(System.IO.File.Exists(library.PathOf(d)));
        }

        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(library.PathOf(current.Documents.Single(d => d.Name == "Plan.pdf"))));
        AssertSameIndex(current, ShareIndexFromDisk());
    }

    // Records compare their lists by reference, so compare what is in them.
    private static void AssertSameIndex(ShareIndex? expected, ShareIndex? actual)
    {
        Assert.NotNull(expected);
        Assert.NotNull(actual);
        Assert.Equal(expected.Link, actual.Link);
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.LastSync, actual.LastSync);
        Assert.Equal(expected.Documents, actual.Documents);
    }

    private ShareIndex ShareIndexFromDisk()
    {
        // A second library over the same folder reads what the first one wrote.
        var fresh = Library().Current;
        return Assert.IsType<ShareIndex>(fresh);
    }

    [Fact]
    public async Task Unchanged_etag_is_not_downloaded_again()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        _gets.Clear();

        var report = await library.SyncAsync(Link());

        Assert.Empty(_gets);
        Assert.Equal(0, report.Downloaded);
        Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents);
    }

    [Fact]
    public async Task Changed_etag_is_downloaded_again()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        ShareA["Plan.pdf"] = Text("b", "plan 2");

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Downloaded);
        Assert.Equal(0, report.Removed);
        Assert.Equal("plan 2", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.IsType<ShareIndex>(library.Current).Documents.Single())));
    }

    [Fact]
    public async Task File_deleted_on_the_server_is_removed_from_the_phone()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Liste.pdf"] = Text("b", "liste");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var gone = library.PathOf(Assert.IsType<ShareIndex>(library.Current).Documents.Single(d => d.Name == "Liste.pdf"));
        ShareA.Remove("Liste.pdf");

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Removed);
        Assert.False(System.IO.File.Exists(gone));
        Assert.Equal("Plan.pdf", Assert.Single(library.Current.Documents).Name);
    }

    // The share's folder lists itself, even when it is empty; an answer that does not describe it
    // is not a listing, and committing it would delete every document.
    [Theory]
    [InlineData("<?xml version=\"1.0\"?><d:multistatus xmlns:d=\"DAV:\"></d:multistatus>")]
    [InlineData("<?xml version=\"1.0\"?><d:multistatus xmlns:d=\"DAV:\"><d:response><d:href>/public.php/dav/files/AbCdEf123456789/</d:href><d:propstat><d:prop><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response></d:multistatus>")]
    [InlineData("<?xml version=\"1.0\"?><d:multistatus xmlns:d=\"DAV:\"><d:response><d:href>/public.php/dav/files/AbCdEf123456789/</d:href><d:status>HTTP/1.1 403 Forbidden</d:status></d:response></d:multistatus>")]
    [InlineData("<html xmlns=\"http://www.w3.org/1999/xhtml\"><body>Wartung</body></html>")]
    public async Task Answer_that_does_not_list_the_folder_keeps_the_old_documents(string answer)
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        _handler.Respond(_ => new HttpResponseMessage((HttpStatusCode)207) { Content = new StringContent(answer, Encoding.UTF8, "application/xml") });

        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        AssertSameIndex(before, library.Current);
        AssertSameIndex(before, Library().Current);
        Assert.Equal(filesBefore, RootFiles());
    }

    [Fact]
    public async Task Empty_share_that_lists_itself_is_an_empty_copy()
    {
        Serve();

        var report = await Library().SyncAsync(Link());

        Assert.Equal(0, report.Downloaded);
        Assert.Empty(Assert.IsType<ShareIndex>(Library().Current).Documents);
    }

    [Fact]
    public async Task Failed_sync_keeps_the_old_documents()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Liste.pdf"] = Text("b", "liste");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        ShareA["Plan.pdf"] = Text("a2", "plan 2");
        ShareA["Liste.pdf"] = Text("b2", "liste 2");
        ShareA["Neu.pdf"] = Text("c", "neu");
        _failing.Add("Liste.pdf");

        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        AssertSameIndex(before, library.Current);
        AssertSameIndex(before, Library().Current);
        Assert.Equal(filesBefore, RootFiles());
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.IsType<ShareIndex>(before).Documents.Single(d => d.Name == "Plan.pdf"))));
    }

    [Fact]
    public async Task Cancelled_sync_keeps_the_old_documents()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        ShareA["Plan.pdf"] = Text("a2", "plan 2");
        ShareA["Neu.pdf"] = Text("c", "neu");
        using var cts = new CancellationTokenSource();
        var progress = new SyncedProgress(p =>
        {
            if (p.Done == 1)
            {
                cts.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.SyncAsync(Link(), progress, cts.Token));

        AssertSameIndex(before, library.Current);
        Assert.Equal(filesBefore, RootFiles());
    }

    private sealed class SyncedProgress(Action<SyncProgress> action) : IProgress<SyncProgress>
    {
        public void Report(SyncProgress value) => action(value);
    }

    [Fact]
    public async Task Progress_counts_the_files_to_download()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Liste.pdf"] = Text("b", "liste");
        Serve();
        var seen = new List<SyncProgress>();

        await Library().SyncAsync(Link(), new SyncedProgress(seen.Add));

        Assert.Equal([new SyncProgress(0, 2), new SyncProgress(1, 2), new SyncProgress(2, 2)], seen);
    }

    [Fact]
    public async Task New_link_replaces_old_documents_only_after_success()
    {
        ShareA["Plan.pdf"] = Text("a", "plan A");
        _shares[TokenB]["Plan.pdf"] = Text("a", "plan B");
        _shares[TokenB]["Extra.pdf"] = Text("x", "extra");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        _failing.Add("Extra.pdf");

        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(LinkB()));

        AssertSameIndex(before, library.Current);
        Assert.Equal(filesBefore, RootFiles());
        Assert.Equal("plan A", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.IsType<ShareIndex>(before).Documents.Single())));

        _failing.Clear();
        _gets.Clear();
        await library.SyncAsync(LinkB());

        Assert.Equal(2, _gets.Count);
        Assert.Equal(LinkB().Text, Assert.IsType<ShareIndex>(library.Current).Link);
        Assert.Equal(2, library.Current.Documents.Count);
        Assert.Equal(3, RootFiles().Length);
        Assert.Equal("plan B", await System.IO.File.ReadAllTextAsync(library.PathOf(library.Current.Documents.Single(d => d.Name == "Plan.pdf"))));
    }

    [Fact]
    public async Task File_larger_than_the_cap_is_skipped_and_reported()
    {
        ShareA["Gross.pdf"] = new("g", () =>
        {
            var content = new StringContent("x");
            content.Headers.ContentLength = ShareLibrary.MaxFileBytes + 1;
            return content;
        });
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Downloaded);
        Assert.Equal("Gross.pdf", Assert.Single(report.Skipped));
        Assert.Equal("Plan.pdf", Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).Name);
        Assert.Equal(2, RootFiles().Length);
    }

    [Fact]
    public async Task File_listed_over_the_cap_is_skipped_without_a_request()
    {
        ShareA["Gross.pdf"] = new("g", () => new StringContent("x"), ShareLibrary.MaxFileBytes + 1);
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();

        var report = await Library().SyncAsync(Link());

        Assert.Equal("Gross.pdf", Assert.Single(report.Skipped));
        Assert.Equal(["AbCdEf123456789/Plan.pdf"], _gets);
    }

    [Fact]
    public async Task Body_longer_than_announced_is_cut_off_and_skipped()
    {
        ShareA["Lang.pdf"] = new("l", () => new EndlessContent());
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal("Lang.pdf", Assert.Single(report.Skipped));
        Assert.Equal(1, report.Downloaded);
        Assert.Equal(2, RootFiles().Length);
    }

    [Fact]
    public async Task Share_larger_than_the_total_cap_is_refused()
    {
        for (var i = 0; i < 11; i++)
        {
            ShareA[$"Datei{i}.pdf"] = new("e", () => new StringContent("x"), ShareLibrary.MaxFileBytes);
        }

        Serve();

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().SyncAsync(Link()));

        Assert.Equal("Die Freigabe ist zu groß für das Telefon.", e.Message);
        Assert.Empty(_gets);
    }

    [Fact]
    public async Task Leftover_tmp_files_are_deleted_on_next_sync()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var stale = Path.Join(_root, new string('a', 64) + ".pdf.tmp");
        var staleIndex = Path.Join(_root, "index.json.tmp");
        var foreign = Path.Join(_root, "notes.tmp");
        await System.IO.File.WriteAllTextAsync(stale, "x");
        await System.IO.File.WriteAllTextAsync(staleIndex, "x");
        await System.IO.File.WriteAllTextAsync(foreign, "x");

        await Library().SyncAsync(Link());

        Assert.False(System.IO.File.Exists(stale));
        Assert.False(System.IO.File.Exists(staleIndex));
        Assert.True(System.IO.File.Exists(foreign));
    }

    [Fact]
    public async Task Local_name_keeps_the_extension_in_lower_case()
    {
        ShareA["PLAN.PDF"] = Text("c", "3");
        Serve();
        var library = Library();

        await library.SyncAsync(Link());

        Assert.Matches("^[0-9a-f]{64}\\.pdf$", Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).LocalFile);
    }

    // A share is any Wehr's own server: an app, a web page or a script on it never reaches the
    // phone, so nothing can hand it to whatever app claims that type.
    [Fact]
    public async Task Only_pdf_image_and_video_files_are_downloaded_and_the_rest_counted()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Foto.JPG"] = Text("b", "foto");
        ShareA["Einweisung.mp4"] = Text("c", "film");
        ShareA["Update.apk"] = Text("d", "apk");
        ShareA["Seite.html"] = Text("e", "<script>");
        ShareA["Logo.svg"] = Text("f", "<svg onload>");
        ShareA["Dienstplan.docx"] = Text("g", "docx");
        ShareA["Bericht.pdf.apk"] = Text("h", "apk");
        ShareA["Plan.p d f"] = Text("i", "1");
        ShareA["Liesmich"] = Text("j", "2");
        Serve();
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(3, report.Downloaded);
        Assert.Equal(7, report.Ignored);
        Assert.Empty(report.Skipped);
        Assert.Equal(["Einweisung.mp4", "Foto.JPG", "Plan.pdf"], Assert.IsType<ShareIndex>(library.Current).Documents.Select(d => d.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(["AbCdEf123456789/Einweisung.mp4", "AbCdEf123456789/Foto.JPG", "AbCdEf123456789/Plan.pdf"], _gets.Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(4, RootFiles().Length); // three documents and index.json
    }

    [Fact]
    public async Task Refused_files_do_not_count_against_the_total_cap()
    {
        ShareA["Plan.pdf"] = Text("a", new string('p', 40));
        ShareA["Riesig.zip"] = Text("b", new string('z', 90));
        Serve();
        var library = new ShareLibrary(_http, _root, _time, maxFileBytes: 100, maxTotalBytes: 100);

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Ignored);
        Assert.Equal("Plan.pdf", Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).Name);
    }

    // An index written before the allowlist may list such a file; the next sync deletes it.
    [Fact]
    public async Task Refused_file_from_an_older_index_is_removed_on_the_next_sync()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var index = Assert.IsType<ShareIndex>(library.Current);
        var old = new SharedDocument("Dienstplan.docx", "Dienstplan.docx", 4, DateTimeOffset.MinValue, "g", new string('b', 64) + ".docx");
        await System.IO.File.WriteAllTextAsync(Path.Join(_root, old.LocalFile), "docx");
        new FwAssist.AppLogic.Services.JsonFileStore<ShareIndex>(Path.Join(_root, "index.json"), FwAssist.AppLogic.Services.JsonFileContext.Default.ShareIndex).Write(index with { Documents = [.. index.Documents, old] });
        library = Library();
        Assert.Equal(2, Assert.IsType<ShareIndex>(library.Current).Documents.Count);
        ShareA["Dienstplan.docx"] = Text("g", "docx");

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Removed);
        Assert.Equal(1, report.Ignored);
        Assert.Equal("Plan.pdf", Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).Name);
        Assert.False(System.IO.File.Exists(Path.Join(_root, old.LocalFile)));
    }

    private async Task<ShareIndex> SyncRootNamed(string? displayName)
    {
        _handler.Respond(r => r.Method.Method == "PROPFIND"
            ? Multistatus(displayName is null ? Folder(NewPrefix) : NamedFolder(NewPrefix, displayName))
            : new HttpResponseMessage(HttpStatusCode.NotFound));
        var library = Library();
        await library.SyncAsync(Link());
        return Assert.IsType<ShareIndex>(library.Current);
    }

    [Fact]
    public async Task Share_name_comes_from_the_shared_folder()
    {
        var index = await SyncRootNamed("  FF Musterstadt ");

        Assert.Equal("FF Musterstadt", index.Name);
        Assert.Equal("FF Musterstadt", ShareIndexFromDisk().Name);
    }

    [Fact]
    public async Task Share_without_a_display_name_is_named_by_its_host()
    {
        var index = await SyncRootNamed(null);

        Assert.Equal("cloud.example.org", index.Name);
    }

    [Fact]
    public async Task Display_name_with_a_bidi_override_falls_back_to_the_host()
    {
        var index = await SyncRootNamed("FF \u202EMusterstadt");

        Assert.Equal("cloud.example.org", index.Name);
    }

    [Fact]
    public async Task Overlong_display_name_is_cut_to_64_characters()
    {
        var index = await SyncRootNamed(new string('x', 200));

        Assert.Equal(new string('x', 64), index.Name);
    }

    [Fact]
    public async Task Index_written_without_a_name_loads_with_the_host()
    {
        var json =
            $$"""{"Link":"{{Host}}/s/AbCdEf123456789","LastSync":"2026-01-01T00:00:00+00:00","Documents":[]}""";
        await System.IO.File.WriteAllTextAsync(Path.Join(_root, "index.json"), json);

        Assert.Equal("cloud.example.org", Library().Current?.Name);
    }

    [Fact]
    public async Task Index_with_a_foreign_local_file_name_is_treated_as_absent()
    {
        var json =
            """{"Link":"x","LastSync":"2026-01-01T00:00:00+00:00","Documents":[{"Path":"a","Name":"a","Size":1,"Modified":"2026-01-01T00:00:00+00:00","ETag":"e","LocalFile":"../../evil"}]}""";
        await System.IO.File.WriteAllTextAsync(Path.Join(_root, "index.json"), json);

        Assert.Null(Library().Current);
    }

    [Fact]
    public void PathOf_refuses_a_name_outside_the_library()
    {
        var document = new SharedDocument("a", "a", 1, DateTimeOffset.MinValue, "e", "../../evil");

        Assert.Throws<InvalidOperationException>(() => Library().PathOf(document));
    }

    [Fact]
    public async Task Remove_deletes_files_and_index_and_raises_Changed()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var foreign = Path.Join(_root, "notes.txt");
        await System.IO.File.WriteAllTextAsync(foreign, "mine");
        var changed = 0;
        library.Changed += (_, _) => changed++;

        library.Remove();

        Assert.Equal(1, changed);
        Assert.Null(library.Current);
        Assert.Null(Library().Current);
        Assert.Equal(["notes.txt"], RootFiles());
    }

    [Fact]
    public async Task Sync_raises_Changed_once()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        var changed = 0;
        library.Changed += (_, _) => changed++;

        await library.SyncAsync(Link());

        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task Unknown_modified_date_is_carried_into_the_document()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();

        await library.SyncAsync(Link());

        Assert.Equal(DateTimeOffset.MinValue, Assert.IsType<ShareIndex>(library.Current).Documents.Single().Modified);
    }

    [Fact]
    public async Task Body_longer_than_its_listed_size_is_skipped()
    {
        ShareA["Lang.pdf"] = new("l", () => new UnknownLengthContent(Encoding.UTF8.GetBytes("123456")), 5);
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();

        var report = await Library().SyncAsync(Link());

        Assert.Equal("Lang.pdf", Assert.Single(report.Skipped));
        Assert.Equal(1, report.Downloaded);
        Assert.Equal(2, RootFiles().Length);
    }

    [Fact]
    public async Task Content_length_different_from_the_listing_is_skipped()
    {
        ShareA["Kurz.pdf"] = new("k", () => new StringContent("123"), 5);
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();

        var report = await Library().SyncAsync(Link());

        Assert.Equal("Kurz.pdf", Assert.Single(report.Skipped));
        Assert.Equal(2, RootFiles().Length);
    }

    [Fact]
    public async Task Bytes_received_beyond_the_total_cap_abort_the_sync()
    {
        ShareA["A.pdf"] = new("a", () => new UnknownLengthContent(Encoding.UTF8.GetBytes("123456")), 5);
        ShareA["B.pdf"] = new("b", () => new StringContent("12345"), 5);
        Serve();
        var library = new ShareLibrary(_http, _root, _time, 1000, 10);

        var e = await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("Die Freigabe ist zu groß für das Telefon.", e.Message);
        Assert.Null(library.Current);
        Assert.Empty(RootFiles());
    }

    [Fact]
    public async Task Changed_file_gets_a_new_name_and_the_old_one_stays_until_the_index_is_written()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        ShareA["Plan.pdf"] = Text("b", "plan 2");

        // A directory where the index is staged makes the index write fail after the files moved.
        Directory.CreateDirectory(Path.Join(_root, "index.json.tmp"));
        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        AssertSameIndex(before, library.Current);
        var reopened = Library();
        AssertSameIndex(before, reopened.Current);
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(reopened.PathOf(Assert.Single(Assert.IsType<ShareIndex>(reopened.Current).Documents))));
    }

    [Fact]
    public async Task File_without_etag_never_overwrites_the_live_copy()
    {
        ShareA["Plan.pdf"] = Text(string.Empty, "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        _time.Advance(TimeSpan.FromMinutes(1));
        ShareA["Plan.pdf"] = Text(string.Empty, "plan 2");

        Directory.CreateDirectory(Path.Join(_root, "index.json.tmp"));
        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        var reopened = Library();
        AssertSameIndex(before, reopened.Current);
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(reopened.PathOf(Assert.Single(Assert.IsType<ShareIndex>(reopened.Current).Documents))));
    }

    [Fact]
    public async Task Missing_local_file_is_downloaded_again()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var path = library.PathOf(Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents));
        System.IO.File.Delete(path);

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Downloaded);
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task Failed_remove_surfaces_as_ShareException()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        System.IO.File.Delete(Path.Join(_root, "index.json"));
        Directory.CreateDirectory(Path.Join(_root, "index.json"));
        Directory.CreateDirectory(Path.Join(_root, new string('a', 64)));

        Assert.Throws<ShareException>(library.Remove);
    }

    [Fact]
    public async Task Sabre_style_lower_case_escapes_in_a_folder_stay_inside_the_share()
    {
        _handler.Respond(r => Uri.UnescapeDataString(RequestPath(r)) switch
        {
            NewPrefix => Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Objektpl%c3%a4ne/")),
            NewPrefix + "Objektpläne/" => Multistatus(Folder(NewPrefix + "Objektpl%c3%a4ne/"), DavFile(NewPrefix + "Objektpl%c3%a4ne/Schule%20Nord.pdf")),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal("Objektpläne/Schule Nord.pdf", Assert.Single(files).Path);
    }

    [Fact]
    public async Task Folder_with_literal_parentheses_stays_inside_the_share()
    {
        _handler.Respond(r => Uri.UnescapeDataString(RequestPath(r)) switch
        {
            NewPrefix => Multistatus(Folder(NewPrefix), Folder(NewPrefix + "Plan%20(alt)/")),
            NewPrefix + "Plan (alt)/" => Multistatus(Folder(NewPrefix + "Plan%20(alt)/"), DavFile(NewPrefix + "Plan%20(alt)/Lage+Karte.pdf")),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var files = await Library().ListAsync(Link(), CancellationToken.None);

        Assert.Equal("Plan (alt)/Lage+Karte.pdf", Assert.Single(files).Path);
    }

    [Fact]
    public async Task Share_opened_at_a_folder_with_an_umlaut_lists_its_files()
    {
        Assert.True(NextcloudShareLink.TryParse($"{Host}/s/AbCdEf123456789?path=/Objektpläne", out var link));
        _handler.Respond(r => Uri.UnescapeDataString(RequestPath(r)) == NewPrefix + "Objektpläne/"
            ? Multistatus(Folder(NewPrefix + "Objektpl%c3%a4ne/"), DavFile(NewPrefix + "Objektpl%c3%a4ne/Plan.pdf"))
            : new HttpResponseMessage(HttpStatusCode.NotFound));

        var files = await Library().ListAsync(link, CancellationToken.None);

        Assert.Equal("Plan.pdf", Assert.Single(files).Path);
    }

    [Fact]
    public async Task Rejected_href_fails_the_sync_and_keeps_the_old_copy()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        _extraResponses.Add(DavFile("/public.php/dav/files/OTHER/x.pdf"));

        var e = await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("Der Server hat ungültige Einträge geliefert. Die vorhandenen Dokumente bleiben erhalten.", e.Message);
        AssertSameIndex(before, library.Current);
        AssertSameIndex(before, Library().Current);
        Assert.Equal(filesBefore, RootFiles());
    }

    [Fact]
    public async Task Same_share_under_another_link_text_only_updates()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        _gets.Clear();
        Assert.True(NextcloudShareLink.TryParse($"{Host}/index.php/s/AbCdEf123456789/", out var other));

        var report = await library.SyncAsync(other);

        Assert.Empty(_gets);
        Assert.Equal(0, report.Downloaded);
        Assert.Equal(0, report.Removed);
        Assert.Equal(other.Text, Assert.IsType<ShareIndex>(library.Current).Link);
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.Single(library.Current.Documents))));
    }

    [Fact]
    public async Task Same_etag_with_a_new_size_keeps_the_new_bytes()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var local = Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).LocalFile;
        ShareA["Plan.pdf"] = Text("a", "plan 2");

        var report = await library.SyncAsync(Link());

        Assert.Empty(report.Skipped);
        var document = Assert.Single(Assert.IsType<ShareIndex>(Library().Current).Documents);
        Assert.NotEqual(local, document.LocalFile);
        Assert.Equal(6, document.Size);
        Assert.Equal("plan 2", await System.IO.File.ReadAllTextAsync(library.PathOf(document)));
        Assert.Equal(2, RootFiles().Length);
    }

    [Fact]
    public async Task Cancel_on_the_last_progress_report_keeps_the_old_documents()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        ShareA["Plan.pdf"] = Text("a2", "plan 2");
        using var cts = new CancellationTokenSource();
        var progress = new SyncedProgress(p =>
        {
            if (p.Total > 0 && p.Done == p.Total)
            {
                cts.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.SyncAsync(Link(), progress, cts.Token));

        AssertSameIndex(before, library.Current);
        AssertSameIndex(before, Library().Current);
        Assert.Equal(filesBefore, RootFiles());
    }

    // An old version kept for a file that grew too large still counts against the total.
    [Fact]
    public async Task Kept_old_versions_count_against_the_total_cap()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Liste.pdf"] = Text("b", "list");
        Serve();
        var library = new ShareLibrary(_http, _root, _time, 4, 8);
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        ShareA["Plan.pdf"] = Text("a2", "plan!");
        ShareA["Neu.pdf"] = Text("c", "neu!");

        var e = await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("Die Freigabe ist zu groß für das Telefon.", e.Message);
        AssertSameIndex(before, library.Current);
        AssertSameIndex(before, Library().Current);
        Assert.Equal(filesBefore, RootFiles());
    }

    [Fact]
    public async Task Failed_index_write_leaves_no_new_file_behind()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var filesBefore = RootFiles();
        ShareA["Plan.pdf"] = Text("b", "plan 2");
        ShareA["Neu.pdf"] = Text("c", "neu");
        Directory.CreateDirectory(Path.Join(_root, "index.json.tmp"));

        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal(filesBefore, RootFiles());
    }

    // A file restored after its local copy went missing stays: the index that is kept lists it.
    [Fact]
    public async Task Failed_index_write_keeps_a_restored_file_the_index_lists()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var path = library.PathOf(Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents));
        System.IO.File.Delete(path);
        ShareA["Neu.pdf"] = Text("c", "neu");
        Directory.CreateDirectory(Path.Join(_root, "index.json.tmp"));

        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task File_whose_get_carries_another_etag_keeps_its_old_version()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var old = Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents);
        ShareA["Plan.pdf"] = Text("a2", "PLAN") with { GetETag = "\"a3\"" };

        var report = await library.SyncAsync(Link());

        Assert.Equal("Plan.pdf", Assert.Single(report.Skipped));
        Assert.Equal(old, Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents));
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(library.PathOf(old)));
    }

    // A server that writes weak ETags writes them in the listing and on the GET alike.
    [Fact]
    public async Task Weak_etag_in_the_listing_and_on_the_get_is_the_same_version()
    {
        _handler.Respond(r =>
        {
            if (r.Method.Method == "PROPFIND")
            {
                return Multistatus(
                    Folder(NewPrefix),
                    $"<d:response><d:href>{NewPrefix}Plan.pdf</d:href><d:propstat><d:prop><d:getcontentlength>4</d:getcontentlength><d:getetag>W/\"v2\"</d:getetag><d:resourcetype/></d:prop><d:status>HTTP/1.1 200 OK</d:status></d:propstat></d:response>");
            }

            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("plan") };
            Assert.True(response.Headers.TryAddWithoutValidation("ETag", "W/\"v2\""));
            return response;
        });
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Empty(report.Skipped);
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents))));
    }

    [Theory]
    [InlineData("\"a2\"")]
    [InlineData("W/\"a2\"")]
    [InlineData("a2")]
    public async Task File_whose_get_carries_the_listed_etag_is_taken(string header)
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        ShareA["Plan.pdf"] = Text("a2", "PLAN") with { GetETag = header };

        var report = await library.SyncAsync(Link());

        Assert.Empty(report.Skipped);
        Assert.Equal(1, report.Downloaded);
        Assert.Equal("PLAN", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents))));
    }

    [Fact]
    public async Task File_that_changes_mid_sync_keeps_its_old_version()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA["Liste.pdf"] = Text("b", "liste");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var old = Assert.IsType<ShareIndex>(library.Current).Documents.Single(d => d.Name == "Plan.pdf");
        ShareA["Plan.pdf"] = new("a2", () => new StringContent("plan, now longer"), 6);

        var report = await library.SyncAsync(Link());

        Assert.Equal("Plan.pdf", Assert.Single(report.Skipped));
        Assert.Equal(0, report.Removed);
        Assert.Equal(old, Assert.IsType<ShareIndex>(library.Current).Documents.Single(d => d.Name == "Plan.pdf"));
        Assert.Equal("plan", await System.IO.File.ReadAllTextAsync(library.PathOf(old)));
        Assert.Equal(2, Assert.IsType<ShareIndex>(Library().Current).Documents.Count);
    }

    [Fact]
    public async Task File_that_outgrows_the_cap_keeps_its_old_version()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var library = new ShareLibrary(_http, _root, _time, 100, 1000);
        await library.SyncAsync(Link());
        var old = Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents);
        ShareA["Plan.pdf"] = new("a2", () => new StringContent("x"), 101);

        var report = await library.SyncAsync(Link());

        Assert.Equal("Plan.pdf", Assert.Single(report.Skipped));
        Assert.Equal(old, Assert.Single(library.Current.Documents));
        Assert.True(System.IO.File.Exists(library.PathOf(old)));
    }

    [Fact]
    public async Task Legacy_401_after_a_404_reports_not_found()
    {
        _handler.Respond(r => RequestPath(r) == NewPrefix
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Freigabe nicht gefunden – ist der Link noch gültig?", e.Message);
    }

    [Fact]
    public async Task Redirect_of_a_listing_is_refused()
    {
        _handler.Respond(_ => new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("https://evil.example/") } });

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().ListAsync(Link(), CancellationToken.None));

        Assert.Equal("Der Server leitet auf eine andere Adresse um. Abgebrochen.", e.Message);
    }

    [Fact]
    public async Task Redirect_of_a_download_is_refused()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        Serve();
        var serve = _handler.Current;
        _handler.Respond(r => r.Method == HttpMethod.Get ? new HttpResponseMessage(HttpStatusCode.MovedPermanently) : serve(r));

        var e = await Assert.ThrowsAsync<ShareException>(() => Library().SyncAsync(Link()));

        Assert.Equal("Der Server leitet auf eine andere Adresse um. Abgebrochen.", e.Message);
    }

    [Fact]
    public async Task Connection_dropped_mid_download_is_the_network_message()
    {
        ShareA["Plan.pdf"] = new("a", () => new StreamContent(new BrokenStream()), 5);
        Serve();
        var library = Library();

        var e = await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("Keine Verbindung zum Server. Internetverbindung prüfen.", e.Message);
        Assert.Empty(RootFiles());
    }

    // Only a broken idle timeout ever waits this long: the clock the library reads is the fake one.
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Listing_that_stalls_for_the_idle_timeout_is_the_network_message()
    {
        var stream = new StallingStream(Encoding.UTF8.GetBytes("<?xml"));
        _handler.Respond(_ => new HttpResponseMessage((HttpStatusCode)207) { Content = new StreamContent(stream) });

        var listing = Library().ListAsync(Link(), CancellationToken.None);
        await stream.Stalled.WaitAsync(Guard);
        _time.Advance(ShareLibrary.IdleTimeout - TimeSpan.FromSeconds(1));
        Assert.False(listing.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));

        var e = await Assert.ThrowsAsync<ShareException>(() => listing.WaitAsync(Guard));
        Assert.Equal(NoConnection, e.Message);
    }

    [Fact]
    public async Task Download_that_stalls_for_the_idle_timeout_is_the_network_message_and_keeps_the_old_copy()
    {
        ShareA["Plan.pdf"] = Text("a", "plan!");
        Serve();
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        var stream = new StallingStream(Encoding.UTF8.GetBytes("pl"));
        ShareA["Plan.pdf"] = new("a2", () => new StreamContent(stream), 5);

        var sync = library.SyncAsync(Link());
        await stream.Stalled.WaitAsync(Guard);
        _time.Advance(ShareLibrary.IdleTimeout);

        var e = await Assert.ThrowsAsync<ShareException>(() => sync.WaitAsync(Guard));
        Assert.Equal(NoConnection, e.Message);
        AssertSameIndex(before, library.Current);
        Assert.Equal(filesBefore, RootFiles());
    }

    [Fact]
    public async Task Download_that_is_slow_but_never_silent_for_the_idle_timeout_completes()
    {
        var perByte = ShareLibrary.IdleTimeout - TimeSpan.FromSeconds(10);
        ShareA["Plan.pdf"] = new("a", () => new StreamContent(new TricklingStream(Encoding.UTF8.GetBytes("plan!"), _time, perByte)), 5);
        Serve();
        var library = Library();

        var report = await library.SyncAsync(Link()).WaitAsync(Guard);

        Assert.Equal(1, report.Downloaded);
        Assert.Equal("plan!", await System.IO.File.ReadAllTextAsync(library.PathOf(Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents))));
    }

    [Fact]
    public async Task Cancelling_during_a_stall_is_a_cancellation_not_a_network_failure()
    {
        var stream = new StallingStream(Encoding.UTF8.GetBytes("pl"));
        ShareA["Plan.pdf"] = new("a", () => new StreamContent(stream), 5);
        Serve();
        using var cts = new CancellationTokenSource();

        var sync = Library().SyncAsync(Link(), cancellationToken: cts.Token);
        await stream.Stalled.WaitAsync(Guard);
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sync.WaitAsync(Guard));
    }

    private sealed class BrokenStream : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("The connection was reset.");

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class EndlessContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => Task.CompletedTask;

        protected override Task<Stream> CreateContentReadStreamAsync() => Task.FromResult<Stream>(new ZeroStream(ShareLibrary.MaxFileBytes + 1));

        protected override Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken) => CreateContentReadStreamAsync();

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class ZeroStream(long length) : Stream
    {
        private long _left = length;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            var n = (int)Math.Min(buffer.Length, _left);
            buffer[..n].Clear();
            _left -= n;
            return n;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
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
}
