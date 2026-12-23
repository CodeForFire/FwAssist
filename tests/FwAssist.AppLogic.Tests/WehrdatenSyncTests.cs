using System.Net;
using System.Text;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.AppLogic.Services.Wehrdaten;
using FwAssist.Testing;
using static FwAssist.AppLogic.Tests.DavFixtures;

namespace FwAssist.AppLogic.Tests;

/// <summary>
/// The Wehrdaten half of a sync (#210): the known files of a share's <c>.fwassist</c> folder, served by
/// a WebDAV tree with real subfolders, through <see cref="ShareLibrary"/>, <see cref="ShareShelf"/> and
/// <see cref="ShelfWehrdaten"/>.
/// </summary>
public sealed class WehrdatenSyncTests : IDisposable
{
    private const string Host = "https://cloud.example.org";
    private const string TokenA = "AbCdEf123456789";
    private const string TokenB = "ZzZzZz987654321";
    private const string Kontakte = ".fwassist/kontakte.json";

    private readonly FakeHandler _handler = new();
    private readonly HttpClient _http;
    private readonly FakeTimeProvider _time = new();
    private readonly string _root = Directory.CreateTempSubdirectory("fwassist-wehrdaten-").FullName;

    // token -> (shared folder's name, files by path relative to the share root)
    private readonly Dictionary<string, (string Name, Dictionary<string, Remote> Files)> _shares = new(StringComparer.Ordinal)
    {
        [TokenA] = ("FF Musterstadt", new(StringComparer.Ordinal)),
        [TokenB] = ("FF Beispieldorf", new(StringComparer.Ordinal)),
    };

    private readonly List<string> _gets = [];
    private readonly List<string> _listed = [];
    private readonly HashSet<string> _failing = new(StringComparer.Ordinal);
    private readonly HashSet<string> _redirecting = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Exception> _throwing = new(StringComparer.Ordinal);

    public WehrdatenSyncTests()
    {
        _http = new HttpClient(_handler);
        _handler.Respond(Serve);
    }

    public void Dispose()
    {
        _http.Dispose();
        _handler.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    // ListedSize overrides what the listing says, to make a body that does not match it.
    private sealed record Remote(string ETag, byte[] Body, long? ListedSize = null);

    private sealed class SyncedProgress(Action<SyncProgress> action) : IProgress<SyncProgress>
    {
        public void Report(SyncProgress value) => action(value);
    }

    private Dictionary<string, Remote> ShareA => _shares[TokenA].Files;

    private static Remote Text(string etag, string body) => new(etag, Encoding.UTF8.GetBytes(body));

    private static NextcloudShareLink Link(string token = TokenA)
    {
        Assert.True(NextcloudShareLink.TryParse($"{Host}/s/{token}", out var link));
        return link;
    }

    private ShareLibrary Library() => new(_http, _root, _time);

    private string[] RootFiles() => Directory.EnumerateFiles(_root).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal).ToArray();

    // A share with folders: a PROPFIND lists the folder asked for and what lies directly in it.
    private HttpResponseMessage Serve(HttpRequestMessage request)
    {
        var path = RequestPath(request);
        var token = path["/public.php/dav/files/".Length..].Split('/')[0];
        var prefix = $"/public.php/dav/files/{token}/";
        var (name, files) = _shares[token];
        var relative = Uri.UnescapeDataString(path[prefix.Length..]);
        if (request.Method.Method != "PROPFIND")
        {
            _gets.Add(relative);
            if (_failing.Contains(relative))
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            if (_throwing.TryGetValue(relative, out var failure))
            {
                throw failure;
            }

            if (_redirecting.Contains(relative))
            {
                return new HttpResponseMessage(HttpStatusCode.Found);
            }

            return files.TryGetValue(relative, out var remote)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(remote.Body) }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        _listed.Add(relative);
        var folder = relative.TrimEnd('/');
        var below = folder.Length == 0 ? string.Empty : folder + "/";
        var children = files.Keys.Where(k => k.StartsWith(below, StringComparison.Ordinal)).Select(k => k[below.Length..]).ToList();
        var responses = new List<string> { folder.Length == 0 ? NamedFolder(prefix, name) : Folder(prefix + Escape(below)) };
        responses.AddRange(children.Where(c => c.Contains('/', StringComparison.Ordinal))
            .Select(c => c[..c.IndexOf('/', StringComparison.Ordinal)])
            .Distinct(StringComparer.Ordinal)
            .Select(f => Folder(prefix + Escape(below + f) + "/")));
        responses.AddRange(children.Where(c => !c.Contains('/', StringComparison.Ordinal))
            .Select(c => FileOfSize(prefix + Escape(below + c), files[below + c].ListedSize ?? files[below + c].Body.Length, files[below + c].ETag)));
        return Multistatus([.. responses]);
    }

    private static string Escape(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    private static string KontakteJson(params string[] eintraege) =>
        $$"""
        { "format": "fwassist.kontakte", "version": 1, "stand": "2026-12-01",
          "eintraege": [ {{string.Join(", ", eintraege)}} ] }
        """;

    private static string Leitstelle => """{ "name": "Leitstelle Musterkreis", "gruppe": "Leitstelle", "telefon": [ { "art": "Einsatz", "nummer": "+49 30 1234567" } ] }""";

    private static string Fachberater => """{ "name": "Erika Musterfrau", "funktion": "Fachberater Gefahrgut", "telefon": [ { "nummer": "0170 1234567" } ] }""";

    private static string Kaputt => """{ "name": "Max Mustermann", "telefon": [ { "nummer": "0170/abc" } ] }""";

    [Fact]
    public async Task A_valid_kontakte_json_is_kept_apart_from_the_documents()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();

        var report = await library.SyncAsync(Link());

        var index = Assert.IsType<ShareIndex>(library.Current);
        Assert.Equal("Plan.pdf", Assert.Single(index.Documents).Path);
        var data = Assert.Single(index.Wehrdaten ?? []);
        Assert.Equal(Kontakte, data.Path);
        Assert.True(File.Exists(library.PathOf(data)));
        Assert.Empty(index.WehrdatenFehler ?? []);
        Assert.Equal(1, report.Downloaded);
        Assert.Equal(0, report.Ignored);
        Assert.Empty(report.WehrdatenFehler ?? []);
    }

    [Fact]
    public async Task An_invalid_kontakte_json_keeps_the_previous_copy_while_the_documents_still_update()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var before = Assert.Single(library.Current?.Wehrdaten ?? []);
        ShareA["Liste.pdf"] = Text("b", "liste");
        ShareA[Kontakte] = Text("k2", KontakteJson(Leitstelle, Kaputt));

        var report = await library.SyncAsync(Link());

        const string expected = "kontakte.json, Eintrag 2 (Max Mustermann): Telefonnummer „0170/abc“ ist keine Nummer. Die bisherigen Kontakte bleiben.";
        Assert.Equal([expected], report.WehrdatenFehler);
        var index = Assert.IsType<ShareIndex>(Library().Current);
        Assert.Equal(["Liste.pdf", "Plan.pdf"], index.Documents.Select(d => d.Path).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(before, Assert.Single(index.Wehrdaten ?? []));
        Assert.Equal(new WehrdatenFehler("kontakte", expected), Assert.Single(index.WehrdatenFehler ?? []));
        Assert.Equal(KontakteJson(Leitstelle), Encoding.UTF8.GetString(await File.ReadAllBytesAsync(library.PathOf(before))));
    }

    [Fact]
    public async Task An_invalid_first_kontakte_json_leaves_nothing_behind_and_promises_no_previous_copy()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Kaputt));
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(["kontakte.json, Eintrag 1 (Max Mustermann): Telefonnummer „0170/abc“ ist keine Nummer."], report.WehrdatenFehler);
        Assert.Empty(library.Current?.Wehrdaten ?? []);
        Assert.Equal(2, RootFiles().Length); // Plan.pdf and index.json
    }

    [Fact]
    public async Task A_kontakte_json_with_a_lone_surrogate_is_refused_and_the_documents_still_update()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson("""{ "name": "Leit\uD800stelle", "telefon": [ { "nummer": "112" } ] }"""));
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.StartsWith("kontakte.json ist kein gültiges JSON", Assert.Single(report.WehrdatenFehler ?? []), StringComparison.Ordinal);
        Assert.Equal("Plan.pdf", Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).Path);
    }

    // A server may refuse a hidden file alone; that must not hold back the Wehr's documents.
    [Fact]
    public async Task A_kontakte_json_the_server_refuses_keeps_the_previous_copy_and_the_documents_still_update()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var before = Assert.Single(library.Current?.Wehrdaten ?? []);
        ShareA["Liste.pdf"] = Text("b", "liste");
        ShareA[Kontakte] = Text("k2", KontakteJson(Fachberater));
        _failing.Add(Kontakte);

        var report = await library.SyncAsync(Link());

        Assert.Equal(["kontakte.json konnte nicht geladen werden: Der Server antwortet mit einem Fehler (HTTP 403). Die bisherigen Kontakte bleiben."], report.WehrdatenFehler);
        Assert.Equal(2, Assert.IsType<ShareIndex>(library.Current).Documents.Count);
        Assert.Equal(before, Assert.Single(library.Current?.Wehrdaten ?? []));
    }

    // The connection may fail for one request alone, or HttpClient's own timeout end it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_kontakte_json_whose_connection_fails_keeps_the_previous_copy_and_the_documents_still_update(bool timeout)
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var before = Assert.Single(library.Current?.Wehrdaten ?? []);
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k2", KontakteJson(Fachberater));
        _throwing[Kontakte] = timeout ? new TaskCanceledException() : new HttpRequestException();

        var report = await library.SyncAsync(Link());

        Assert.Equal(["kontakte.json konnte nicht geladen werden: Keine Verbindung zum Server. Internetverbindung prüfen. Die bisherigen Kontakte bleiben."], report.WehrdatenFehler);
        Assert.Equal("Plan.pdf", Assert.Single(Assert.IsType<ShareIndex>(library.Current).Documents).Path);
        Assert.Equal(before, Assert.Single(library.Current?.Wehrdaten ?? []));
    }

    // Without a readable index the commit would delete the kontakte.json still in the folder.
    [Fact]
    public async Task A_recovery_with_kontakte_on_the_phone_keeps_them_when_the_new_kontakte_json_is_faulty()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehr = Assert.Single(shelf.Wehren);
        var kept = shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Wehrdaten ?? []));
        await File.WriteAllTextAsync(Path.Join(Path.GetDirectoryName(kept), "index.json"), "{ not json");
        ShareA[Kontakte] = Text("k2", KontakteJson(Kaputt));
        var reopened = new ShareShelf(_http, _root, _time);

        var e = await Assert.ThrowsAsync<ShareException>(() => reopened.AddAsync(Link()));

        Assert.EndsWith("Die vorhandenen Daten bleiben erhalten.", e.Message, StringComparison.Ordinal);
        Assert.Empty(reopened.Wehren);
        Assert.Equal(KontakteJson(Leitstelle), Encoding.UTF8.GetString(await File.ReadAllBytesAsync(kept)));
    }

    // Nothing to lose: a faulty file must not keep the Wehr from its documents.
    [Fact]
    public async Task A_recovery_without_kontakte_on_the_phone_succeeds_despite_a_faulty_kontakte_json()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehr = Assert.Single(shelf.Wehren);
        var plan = shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Documents));
        await File.WriteAllTextAsync(Path.Join(Path.GetDirectoryName(plan), "index.json"), "{ not json");
        ShareA[Kontakte] = Text("k", KontakteJson(Kaputt));
        var reopened = new ShareShelf(_http, _root, _time);

        var report = await reopened.AddAsync(Link());

        Assert.Single(report.WehrdatenFehler ?? []);
        Assert.Single(Assert.Single(reopened.Wehren).Index.Documents);
    }

    // A redirect is the server pointing elsewhere; for a data file as for a document, the sync stops.
    [Fact]
    public async Task A_kontakte_json_the_server_redirects_fails_the_sync_and_keeps_everything()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        ShareA[Kontakte] = Text("k2", KontakteJson(Fachberater));
        _redirecting.Add(Kontakte);

        var error = await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.Equal("Der Server leitet auf eine andere Adresse um. Abgebrochen.", error.Message);
        Assert.Equal(before, library.Current);
    }

    // The broken copy is no copy to keep: the message does not promise it, and the index drops it.
    [Fact]
    public async Task A_broken_local_copy_is_not_kept_when_the_new_one_fails_too()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var copy = Assert.Single(library.Current?.Wehrdaten ?? []);
        await File.WriteAllTextAsync(Path.Join(_root, copy.LocalFile), "{ kaputt");
        _failing.Add(Kontakte);

        var report = await library.SyncAsync(Link());

        Assert.Equal(["kontakte.json konnte nicht geladen werden: Der Server antwortet mit einem Fehler (HTTP 403)."], report.WehrdatenFehler);
        Assert.Empty(library.Current?.Wehrdaten ?? []);
    }

    // Each shelf change asks again; a file that did not change is not parsed again.
    [Fact]
    public async Task An_unchanged_kontakte_json_is_parsed_once_across_shelf_changes()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehrdaten = new ShelfWehrdaten(shelf);
        var first = Assert.Single(wehrdaten.Kontakte).Liste;

        await shelf.SyncAllAsync();

        Assert.Same(first, Assert.Single(wehrdaten.Kontakte).Liste);
    }

    [Fact]
    public async Task A_local_copy_that_no_longer_reads_is_downloaded_again_although_the_server_did_not_change()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehrdaten = new ShelfWehrdaten(shelf);
        var wehr = Assert.Single(shelf.Wehren);
        await File.WriteAllTextAsync(shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Wehrdaten ?? [])), "{ kaputt");
        Assert.StartsWith("kontakte.json ist kein gültiges JSON", wehrdaten.StatusOf(wehr.Id), StringComparison.Ordinal);
        _gets.Clear();

        await shelf.SyncAllAsync();

        Assert.Equal([Kontakte], _gets);
        Assert.Equal("Wehrdaten: 1 Kontakt (Stand 01.12.2026)", wehrdaten.StatusOf(wehr.Id));
        Assert.Single(wehrdaten.Kontakte);
    }

    // The new copy takes the broken one's name, which the old index still lists: undoing the run must leave it.
    [Fact]
    public async Task A_failed_index_write_does_not_delete_a_kontakte_json_the_old_index_lists()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var path = Path.Join(_root, Assert.Single(library.Current?.Wehrdaten ?? []).LocalFile);
        await File.WriteAllTextAsync(path, "{ kaputt");

        // A directory where the index is staged makes the index write fail after the files moved.
        Directory.CreateDirectory(Path.Join(_root, "index.json.tmp"));
        await Assert.ThrowsAsync<ShareException>(() => library.SyncAsync(Link()));

        Assert.True(File.Exists(path));
        Assert.Equal(KontakteJson(Leitstelle), await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task A_kontakte_json_over_the_cap_is_refused_without_a_download()
    {
        ShareA[Kontakte] = new Remote("k", Encoding.UTF8.GetBytes(KontakteJson(Leitstelle)), ListedSize: KontaktlisteJson.MaxBytes + 1);
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(["kontakte.json ist zu groß (höchstens 256 KB)."], report.WehrdatenFehler);
        Assert.Empty(_gets);
        Assert.Empty(library.Current?.Wehrdaten ?? []);
    }

    [Fact]
    public async Task A_kontakte_json_that_arrives_incomplete_is_refused()
    {
        ShareA[Kontakte] = new Remote("k", Encoding.UTF8.GetBytes(KontakteJson(Leitstelle)), ListedSize: 10);
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(["kontakte.json kam nicht vollständig an."], report.WehrdatenFehler);
        Assert.Equal(["index.json"], RootFiles());
    }

    [Fact]
    public async Task An_unchanged_kontakte_json_is_not_downloaded_again()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var before = Assert.Single(library.Current?.Wehrdaten ?? []);
        _gets.Clear();

        await library.SyncAsync(Link());

        Assert.Empty(_gets);
        Assert.Equal(before, Assert.Single(library.Current?.Wehrdaten ?? []));
    }

    [Fact]
    public async Task A_deleted_kontakte_json_removes_the_kontakte_from_the_phone()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var file = library.PathOf(Assert.Single(library.Current?.Wehrdaten ?? []));
        ShareA.Remove(Kontakte);

        await library.SyncAsync(Link());

        Assert.Empty(library.Current?.Wehrdaten ?? []);
        Assert.False(File.Exists(file));
    }

    [Fact]
    public async Task Only_the_known_names_of_the_folder_are_fetched_and_nothing_below_it_is_listed()
    {
        ShareA[".fwassist/notiz.pdf"] = Text("a", "pdf");
        ShareA[".fwassist/kontakte.json.exe"] = Text("b", "exe");
        ShareA[".fwassist/Kontakte.json"] = Text("c", KontakteJson(Leitstelle));
        ShareA[".fwassist/sub/kontakte.json"] = Text("d", KontakteJson(Leitstelle));
        ShareA[".fwassist/sub/plan.pdf"] = Text("e", "pdf");
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Empty(_gets);
        Assert.DoesNotContain(_listed, p => p.StartsWith(".fwassist/sub", StringComparison.Ordinal));
        Assert.Equal(0, report.Ignored);
        Assert.Empty(report.WehrdatenFehler ?? []);
        var index = Assert.IsType<ShareIndex>(library.Current);
        Assert.Empty(index.Documents);
        Assert.Empty(index.Wehrdaten ?? []);
    }

    [Fact]
    public async Task A_kontakte_json_outside_the_folder_stays_refused_like_any_json()
    {
        ShareA["kontakte.json"] = Text("k", KontakteJson(Leitstelle));
        var library = Library();

        var report = await library.SyncAsync(Link());

        Assert.Equal(1, report.Ignored);
        Assert.Empty(_gets);
        Assert.Empty(library.Current?.Wehrdaten ?? []);
    }

    [Fact]
    public async Task A_cancelled_sync_keeps_the_previous_kontakte_and_leaves_no_file_behind()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var library = Library();
        await library.SyncAsync(Link());
        var before = library.Current;
        var filesBefore = RootFiles();
        ShareA["Plan.pdf"] = Text("a2", "plan 2");
        ShareA[Kontakte] = Text("k2", KontakteJson(Leitstelle, Fachberater));
        using var cts = new CancellationTokenSource();
        var progress = new SyncedProgress(p =>
        {
            if (p.Total > 0 && p.Done == p.Total)
            {
                cts.Cancel();
            }
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.SyncAsync(Link(), progress, cts.Token));

        Assert.Equal(before?.Wehrdaten, Library().Current?.Wehrdaten);
        Assert.Equal(filesBefore, RootFiles());
    }

    [Fact]
    public async Task An_index_from_before_wehrdaten_still_loads()
    {
        const string old = """{"Link":"https://cloud.example.org/s/AbCdEf123456789","Name":"FF Musterstadt","LastSync":"2026-11-01T10:00:00+00:00","Documents":[]}""";
        await File.WriteAllTextAsync(Path.Join(_root, "index.json"), old);

        var index = Assert.IsType<ShareIndex>(Library().Current);

        Assert.Equal("FF Musterstadt", index.Name);
        Assert.Null(index.Wehrdaten);
        Assert.Null(index.WehrdatenFehler);
    }

    [Fact]
    public async Task An_index_listing_wehrdaten_under_an_unknown_name_is_not_trusted()
    {
        const string forged = """{"Link":"https://cloud.example.org/s/AbCdEf123456789","Name":"FF","LastSync":"2026-11-01T10:00:00+00:00","Documents":[],"Wehrdaten":[{"Path":".fwassist/other.json","Name":"other.json","Size":1,"Modified":"2026-11-01T10:00:00+00:00","ETag":"e","LocalFile":"0000000000000000000000000000000000000000000000000000000000000000.json"}]}""";
        await File.WriteAllTextAsync(Path.Join(_root, "index.json"), forged);

        Assert.Null(Library().Current);
    }

    // An index is read back from disk, so a hand-edited or broken one must not name what is not a Wehrdaten file.
    [Theory]
    [InlineData("""[null]""", null)]
    [InlineData("""[{"Path":"","Name":"kontakte.json","Size":1,"Modified":"2026-11-01T10:00:00+00:00","ETag":"e","LocalFile":"0000000000000000000000000000000000000000000000000000000000000000.json"}]""", null)]
    [InlineData("""[{"Path":".fwassist/kontakte.json","Name":"","Size":1,"Modified":"2026-11-01T10:00:00+00:00","ETag":"e","LocalFile":"0000000000000000000000000000000000000000000000000000000000000000.json"}]""", null)]
    [InlineData("""[{"Path":".fwassist/kontakte.json","Name":"kontakte.json","Size":1,"Modified":"2026-11-01T10:00:00+00:00","ETag":"e","LocalFile":"../index.json"}]""", null)]
    [InlineData(null, """[null]""")]
    [InlineData(null, """[{"Art":null,"Message":"m"}]""")]
    [InlineData(null, """[{"Art":"kontakte","Message":null}]""")]
    public async Task An_index_with_a_broken_wehrdaten_entry_is_not_trusted(string? wehrdaten, string? fehler)
    {
        var json = """{"Link":"https://cloud.example.org/s/AbCdEf123456789","Name":"FF","LastSync":"2026-11-01T10:00:00+00:00","Documents":[]"""
            + (wehrdaten is null ? string.Empty : $",\"Wehrdaten\":{wehrdaten}")
            + (fehler is null ? string.Empty : $",\"WehrdatenFehler\":{fehler}")
            + "}";
        await File.WriteAllTextAsync(Path.Join(_root, "index.json"), json);

        Assert.Null(Library().Current);
    }

    [Fact]
    public async Task An_index_with_valid_wehrdaten_and_fehler_is_read_back_whole()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        await Library().SyncAsync(Link());
        ShareA[Kontakte] = Text("k2", KontakteJson(Kaputt));
        await Library().SyncAsync(Link());

        var index = Assert.IsType<ShareIndex>(Library().Current);

        Assert.Single(index.Wehrdaten ?? []);
        Assert.Equal("kontakte", Assert.Single(index.WehrdatenFehler ?? []).Art);
    }

    [Fact]
    public async Task The_copy_of_another_share_keeps_no_kontakte_when_this_shares_file_fails()
    {
        _shares[TokenB].Files[Kontakte] = Text("k", KontakteJson(Leitstelle));
        await Library().SyncAsync(Link(TokenB));
        ShareA[Kontakte] = Text("k", KontakteJson(Kaputt));

        var report = await Library().SyncAsync(Link());

        Assert.Equal(["kontakte.json, Eintrag 1 (Max Mustermann): Telefonnummer „0170/abc“ ist keine Nummer."], report.WehrdatenFehler);
        Assert.Empty(Library().Current?.Wehrdaten ?? []);
    }

    [Fact]
    public async Task The_shelf_opens_a_document_of_an_index_from_before_wehrdaten()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        await new ShareShelf(_http, _root, _time).AddAsync(Link());
        var folder = Assert.Single(Directory.GetDirectories(_root));
        var index = Path.Join(folder, "index.json");
        var json = await File.ReadAllTextAsync(index);
        json = json.Replace(",\"Wehrdaten\":[]", string.Empty, StringComparison.Ordinal).Replace(",\"WehrdatenFehler\":[]", string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("Wehrdaten", json, StringComparison.Ordinal);
        await File.WriteAllTextAsync(index, json);
        var shelf = new ShareShelf(_http, _root, _time);
        var wehr = Assert.Single(shelf.Wehren);

        var path = shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Documents));

        Assert.Equal("plan", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task The_shelf_names_the_wehr_of_a_refused_file_and_still_updates_its_documents()
    {
        ShareA["Plan.pdf"] = Text("a", "plan");
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        ShareA[Kontakte] = Text("k", KontakteJson(Kaputt));
        ShareA["Liste.pdf"] = Text("b", "liste");

        var report = await shelf.SyncAllAsync();

        Assert.Empty(report.Failed);
        Assert.Equal(1, report.Downloaded);
        var fehler = Assert.Single(report.WehrdatenFehler ?? []);
        Assert.Equal("FF Musterstadt", fehler.Name);
        Assert.StartsWith("kontakte.json, Eintrag 1", fehler.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shelf_wehrdaten_reads_the_kontaktliste_of_each_wehr_under_its_shown_name()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle, Fachberater));
        _shares[TokenB].Files[Kontakte] = Text("k", KontakteJson(Fachberater));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        await shelf.AddAsync(Link(TokenB));
        var wehrdaten = new ShelfWehrdaten(shelf);

        var kontakte = wehrdaten.Kontakte;

        Assert.Equal(["FF Beispieldorf", "FF Musterstadt"], kontakte.Select(k => k.Wehr).ToArray());
        var musterstadt = kontakte[1];
        Assert.Equal(new DateOnly(2026, 12, 1), musterstadt.Liste.Stand);
        Assert.Equal(["Leitstelle Musterkreis", "Erika Musterfrau"], musterstadt.Liste.Eintraege.Select(e => e.Name).ToArray());
        Assert.Equal("Wehrdaten: 2 Kontakte (Stand 01.12.2026)", wehrdaten.StatusOf(musterstadt.WehrId));
        Assert.Equal("Wehrdaten: 1 Kontakt (Stand 01.12.2026)", wehrdaten.StatusOf(kontakte[0].WehrId));
    }

    [Fact]
    public async Task Shelf_wehrdaten_shows_the_kept_kontakte_and_the_refusal_on_two_lines()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehrdaten = new ShelfWehrdaten(shelf);
        var id = Assert.Single(shelf.Wehren).Id;
        Assert.Single(wehrdaten.Kontakte);
        ShareA[Kontakte] = Text("k2", "{ kaputt");

        await shelf.SyncAllAsync();

        Assert.Equal("Wehrdaten: 1 Kontakt (Stand 01.12.2026)\nkontakte.json ist kein gültiges JSON (Zeile 1). Die bisherigen Kontakte bleiben.", wehrdaten.StatusOf(id));
        Assert.Single(wehrdaten.Kontakte);
    }

    [Fact]
    public async Task Shelf_wehrdaten_follows_a_sync_and_says_so()
    {
        var shelf = new ShareShelf(_http, _root, _time);
        ShareA["Plan.pdf"] = Text("a", "plan");
        await shelf.AddAsync(Link());
        var wehrdaten = new ShelfWehrdaten(shelf);
        Assert.Empty(wehrdaten.Kontakte);
        Assert.Null(wehrdaten.StatusOf(Assert.Single(shelf.Wehren).Id));
        var changed = 0;
        wehrdaten.Changed += (_, _) => changed++;
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));

        await shelf.SyncAllAsync();

        Assert.True(changed > 0);
        Assert.Equal("Leitstelle Musterkreis", Assert.Single(Assert.Single(wehrdaten.Kontakte).Liste.Eintraege).Name);
    }

    // A file can change on disk without the shelf saying so, and the list must not lag behind the QUELLE line.
    [Fact]
    public async Task Shelf_wehrdaten_shows_a_file_that_changed_without_a_shelf_change()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehr = Assert.Single(shelf.Wehren);
        var path = shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Wehrdaten ?? []));
        var wehrdaten = new ShelfWehrdaten(shelf);
        Assert.Single(wehrdaten.Kontakte);

        File.Delete(path);
        Assert.Empty(wehrdaten.Kontakte);

        await File.WriteAllTextAsync(path, KontakteJson(Leitstelle));
        Assert.Single(wehrdaten.Kontakte);
    }

    // The lock fails the read but not the look at length and write time, which stay the same after it.
    [Fact]
    public async Task Shelf_wehrdaten_reads_again_after_a_read_that_failed_once()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehr = Assert.Single(shelf.Wehren);
        var path = shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Wehrdaten ?? []));
        var wehrdaten = new ShelfWehrdaten(shelf);

        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.StartsWith("kontakte.json konnte auf dem Telefon nicht gelesen werden.", wehrdaten.StatusOf(wehr.Id), StringComparison.Ordinal);
        }

        Assert.Equal("Wehrdaten: 1 Kontakt (Stand 01.12.2026)", wehrdaten.StatusOf(wehr.Id));
    }

    [Fact]
    public async Task Shelf_wehrdaten_says_when_the_phone_lost_its_copy()
    {
        ShareA[Kontakte] = Text("k", KontakteJson(Leitstelle));
        var shelf = new ShareShelf(_http, _root, _time);
        await shelf.AddAsync(Link());
        var wehr = Assert.Single(shelf.Wehren);
        File.Delete(shelf.PathOf(wehr.Id, Assert.Single(wehr.Index.Wehrdaten ?? [])));
        var wehrdaten = new ShelfWehrdaten(shelf);

        Assert.Empty(wehrdaten.Kontakte);
        Assert.Equal("kontakte.json konnte auf dem Telefon nicht gelesen werden. AKTUALISIEREN lädt sie neu.", wehrdaten.StatusOf(wehr.Id));
        Assert.Null(wehrdaten.StatusOf("0000000000000000"));
    }
}
