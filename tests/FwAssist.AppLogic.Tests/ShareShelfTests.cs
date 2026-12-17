using System.Net;
using System.Security.Cryptography;
using System.Text;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.Testing;
using static FwAssist.AppLogic.Tests.DavFixtures;

namespace FwAssist.AppLogic.Tests;

public sealed class ShareShelfTests : IDisposable
{
    private const string Host = "https://cloud.example.org";
    private const string NotFoundMessage = "Freigabe nicht gefunden – ist der Link noch gültig?";

    private readonly FakeHandler _handler = new();
    private readonly HttpClient _http;
    private readonly FakeTimeProvider _time = new();
    private readonly string _root = Directory.CreateTempSubdirectory("fwassist-shelf-").FullName;

    // token -> (shared folder name, files by name -> (etag, body))
    private readonly Dictionary<string, (string Name, Dictionary<string, (string ETag, string Body)> Files)> _shares = [];
    private readonly HashSet<string> _down = [];
    private Action<string>? _onRequest;

    public ShareShelfTests()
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

    private ShareShelf Shelf() => new(_http, _root, _time);

    private static NextcloudShareLink Link(string token, string form = "{0}/s/{1}")
    {
        Assert.True(NextcloudShareLink.TryParse(string.Format(System.Globalization.CultureInfo.InvariantCulture, form, Host, token), out var link));
        return link;
    }

    private void Share(string token, string name, params (string File, string ETag, string Body)[] files) =>
        _shares[token] = (name, files.ToDictionary(f => f.File, f => (f.ETag, f.Body)));

    private HttpResponseMessage Serve(HttpRequestMessage r)
    {
        var path = RequestPath(r);
        if (!path.StartsWith("/public.php/dav/files/", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound); // the legacy endpoint: no share here has one
        }

        var token = path["/public.php/dav/files/".Length..].Split('/')[0];
        _onRequest?.Invoke(token);
        if (_down.Contains(token) || !_shares.TryGetValue(token, out var share))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        var prefix = $"/public.php/dav/files/{token}/";
        if (r.Method.Method == "PROPFIND")
        {
            return Multistatus([NamedFolder(prefix, share.Name), .. share.Files.Select(f => FileOfSize(prefix + Uri.EscapeDataString(f.Key), Encoding.UTF8.GetByteCount(f.Value.Body), f.Value.ETag))]);
        }

        var name = Uri.UnescapeDataString(path[prefix.Length..]);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(share.Files[name].Body) };
    }

    private string FolderOf(string id) => Path.Join(_root, id);

    private static string ExpectedId(NextcloudShareLink link) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{link.Base}\n{link.Token}\n{link.RootPath}")))[..16];

    [Fact]
    public async Task Two_wehren_sync_into_separate_folders()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        var changed = 0;
        shelf.Changed += (_, _) => changed++;

        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));

        Assert.Equal(2, shelf.Wehren.Count);
        Assert.Equal(2, changed);
        Assert.Equal(["Alpha", "Beta"], shelf.Wehren.Select(w => w.Index.Name).ToArray());
        foreach (var wehr in shelf.Wehren)
        {
            Assert.True(File.Exists(Path.Join(FolderOf(wehr.Id), "index.json")));
            var document = Assert.Single(wehr.Index.Documents);
            var path = shelf.PathOf(wehr.Id, document);
            Assert.StartsWith(FolderOf(wehr.Id) + Path.DirectorySeparatorChar, path, StringComparison.Ordinal);
            Assert.True(File.Exists(path));
        }

        Assert.Equal(2, Directory.GetDirectories(_root).Length);
        Assert.Empty(Directory.GetFiles(_root));
    }

    [Fact]
    public async Task Same_share_under_another_link_text_is_already_present()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        var requests = _handler.Requests;

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenAlpha0001", "{0}/index.php/s/{1}/")));

        Assert.Equal("Diese Wehr ist schon eingetragen.", e.Message);
        Assert.Equal(requests, _handler.Requests);
        Assert.Single(shelf.Wehren);
    }

    [Fact]
    public async Task Sixth_wehr_is_refused()
    {
        var shelf = Shelf();
        for (var i = 0; i < ShareShelf.MaxWehren; i++)
        {
            Share($"TokenWehr{i}0001", $"Wehr {i}", ("Plan.pdf", "a", "plan"));
            await shelf.AddAsync(Link($"TokenWehr{i}0001"));
        }

        Share("TokenSixth0001", "Sechste", ("Plan.pdf", "a", "plan"));
        var requests = _handler.Requests;
        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenSixth0001")));

        Assert.Equal("Mehr als 5 Wehren werden nicht unterstützt.", e.Message);
        Assert.Equal(requests, _handler.Requests);
        Assert.Equal(5, shelf.Wehren.Count);
    }

    [Fact]
    public async Task Failed_first_add_leaves_nothing_behind()
    {
        var shelf = Shelf();
        var changed = 0;
        shelf.Changed += (_, _) => changed++;

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenGone00001")));

        Assert.Equal(NotFoundMessage, e.Message);
        Assert.Empty(shelf.Wehren);
        Assert.Equal(0, changed);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public async Task Cancelled_first_add_leaves_nothing_behind()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        using var cts = new CancellationTokenSource();
        _onRequest = _ => cts.Cancel();
        _handler.Respond(r =>
        {
            var response = Serve(r);
            cts.Token.ThrowIfCancellationRequested();
            return response;
        });
        var shelf = Shelf();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => shelf.AddAsync(Link("TokenAlpha0001"), cancellationToken: cts.Token));

        Assert.Empty(shelf.Wehren);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public async Task An_unexpected_failure_during_an_add_becomes_a_share_exception_and_leaves_nothing_behind()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        _handler.Respond(_ => throw new InvalidOperationException("boom"));
        var shelf = Shelf();

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenAlpha0001")));

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", e.Message);
        Assert.Empty(shelf.Wehren);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public async Task Progress_of_an_add_is_reported_synchronously()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var seen = new List<ShelfProgress>();
        var shelf = Shelf();

        await shelf.AddAsync(Link("TokenAlpha0001"), new InlineProgress(seen.Add));

        // Every report has arrived by the time the add returns: none is posted for later.
        Assert.Equal(Link("TokenAlpha0001").Host, seen[^1].Name);
        Assert.Equal(seen[^1].Total, seen[^1].Done);
    }

    private sealed class InlineProgress(Action<ShelfProgress> report) : IProgress<ShelfProgress>
    {
        public void Report(ShelfProgress value) => report(value);
    }

    [Fact]
    public async Task One_wehr_failing_does_not_stop_the_other()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _down.Add("TokenAlpha0001");
        _shares["TokenBeta00002"].Files["Neu.pdf"] = ("n", "neu");

        var report = await shelf.SyncAllAsync();

        var failure = Assert.Single(report.Failed);
        Assert.Equal("Alpha", failure.Name);
        Assert.Equal(NotFoundMessage, failure.Message);
        Assert.Equal(1, report.Downloaded);
        var alpha = shelf.Wehren.Single(w => w.Index.Name == "Alpha");
        Assert.Equal("Plan.pdf", Assert.Single(alpha.Index.Documents).Name);
        Assert.Equal("plan", await File.ReadAllTextAsync(shelf.PathOf(alpha.Id, alpha.Index.Documents[0])));
        var beta = shelf.Wehren.Single(w => w.Index.Name == "Beta");
        Assert.Equal(["Liste.pdf", "Neu.pdf"], beta.Index.Documents.Select(d => d.Name).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task Cancel_during_the_second_wehr_keeps_the_first_new_and_the_second_old()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _shares["TokenAlpha0001"].Files["Neu.pdf"] = ("n", "neu");
        _shares["TokenBeta00002"].Files["Neu.pdf"] = ("n", "neu");
        using var cts = new CancellationTokenSource();
        _onRequest = token =>
        {
            if (token == "TokenBeta00002")
            {
                cts.Cancel();
            }
        };
        _handler.Respond(r =>
        {
            var response = Serve(r);
            cts.Token.ThrowIfCancellationRequested();
            return response;
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => shelf.SyncAllAsync(cancellationToken: cts.Token));

        Assert.Equal(2, shelf.Wehren.Single(w => w.Index.Name == "Alpha").Index.Documents.Count);
        Assert.Equal("Liste.pdf", Assert.Single(shelf.Wehren.Single(w => w.Index.Name == "Beta").Index.Documents).Name);
        Assert.Empty(Directory.EnumerateFiles(_root, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Removing_one_wehr_leaves_the_other_untouched()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        var alpha = shelf.Wehren[0];
        var beta = shelf.Wehren[1];
        var changed = 0;
        shelf.Changed += (_, _) => changed++;

        shelf.Remove(alpha.Id);

        Assert.Equal(beta.Id, Assert.Single(shelf.Wehren).Id);
        Assert.Equal(1, changed);
        Assert.False(Directory.Exists(FolderOf(alpha.Id)));
        Assert.True(File.Exists(shelf.PathOf(beta.Id, beta.Index.Documents[0])));
        Assert.Equal(beta.Id, Assert.Single(Shelf().Wehren).Id);
    }

    [Fact]
    public async Task Remove_ignores_an_id_that_is_no_wehr()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        var outside = Directory.CreateDirectory(Path.Join(_root, "..", Path.GetFileName(_root) + "-other"));
        try
        {
            shelf.Remove("../" + outside.Name);
            shelf.Remove("0123456789abcdef");

            Assert.True(outside.Exists);
            Assert.Single(shelf.Wehren);
        }
        finally
        {
            outside.Delete();
        }
    }

    [Fact]
    public void Old_single_share_index_is_deleted_on_start()
    {
        File.WriteAllText(Path.Join(_root, "index.json"), "{}");
        File.WriteAllText(Path.Join(_root, new string('a', 64) + ".pdf"), "old");

        var shelf = Shelf();

        Assert.Empty(shelf.Wehren);
        Assert.Empty(Directory.GetFiles(_root));
    }

    [Fact]
    public async Task Folder_that_is_no_wehr_id_is_ignored()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        await Shelf().AddAsync(Link("TokenAlpha0001"));
        var stranger = Directory.CreateDirectory(Path.Join(_root, "notes"));
        await File.WriteAllTextAsync(Path.Join(stranger.FullName, "a.txt"), "x");
        var crashed = Directory.CreateDirectory(Path.Join(_root, "0123456789abcdef"));
        await File.WriteAllTextAsync(Path.Join(crashed.FullName, "x.tmp"), "x");

        var shelf = Shelf();

        Assert.Equal("Alpha", Assert.Single(shelf.Wehren).Index.Name);
        Assert.True(File.Exists(Path.Join(stranger.FullName, "a.txt")));
        Assert.False(Directory.Exists(crashed.FullName));
    }

    [Fact]
    public async Task Total_cap_counts_every_wehr()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "12345"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "12345"));
        var shelf = new ShareShelf(_http, _root, _time, maxFileBytes: 100, maxTotalBytes: 8);
        await shelf.AddAsync(Link("TokenAlpha0001"));

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenBeta00002")));

        Assert.Equal("Zusammen mit den anderen Wehren ist das zu viel für das Telefon (höchstens 1 GB).", e.Message);
        Assert.Equal("Alpha", Assert.Single(shelf.Wehren).Index.Name);
        Assert.Single(Directory.GetDirectories(_root));
    }

    [Fact]
    public async Task A_wehr_too_large_on_its_own_blames_the_share_not_the_others()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "12345"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "123456789"));
        var shelf = new ShareShelf(_http, _root, _time, maxFileBytes: 100, maxTotalBytes: 8);
        await shelf.AddAsync(Link("TokenAlpha0001"));

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenBeta00002")));

        Assert.Equal("Die Freigabe ist zu groß für das Telefon.", e.Message);
    }

    [Fact]
    public async Task An_update_that_outgrows_what_the_others_leave_names_the_shared_cap_and_keeps_the_copy()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "12345"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "12"));
        var shelf = new ShareShelf(_http, _root, _time, maxFileBytes: 100, maxTotalBytes: 8);
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _shares["TokenBeta00002"].Files["Neu.pdf"] = ("n", "12");

        var report = await shelf.SyncAllAsync();

        var failure = Assert.Single(report.Failed);
        Assert.Equal("Beta", failure.Name);
        Assert.Equal("Zusammen mit den anderen Wehren ist das zu viel für das Telefon (höchstens 1 GB).", failure.Message);
        Assert.Single(shelf.Wehren.Single(w => w.Index.Name == "Beta").Index.Documents);
    }

    [Fact]
    public async Task Wehren_are_sorted_by_name()
    {
        Share("TokenZebra0001", "Zebra", ("a.pdf", "a", "a"));
        Share("TokenAlpha0001", "alpha", ("a.pdf", "a", "a"));
        Share("TokenMitte0001", "Mitte", ("a.pdf", "a", "a"));
        var shelf = Shelf();

        await shelf.AddAsync(Link("TokenZebra0001"));
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenMitte0001"));

        Assert.Equal(["alpha", "Mitte", "Zebra"], shelf.Wehren.Select(w => w.Index.Name).ToArray());
        Assert.Equal(["alpha", "Mitte", "Zebra"], Shelf().Wehren.Select(w => w.Index.Name).ToArray());
    }

    [Fact]
    public async Task Ids_are_sixteen_hex_characters_of_the_link_hash()
    {
        Share("TokenAlpha0001", "Alpha", ("a.pdf", "a", "a"));
        var shelf = Shelf();
        var link = Link("TokenAlpha0001");

        await shelf.AddAsync(link);

        var id = Assert.Single(shelf.Wehren).Id;
        Assert.Matches("^[0-9a-f]{16}$", id);
        Assert.Equal(ExpectedId(link), id);
        Assert.True(Directory.Exists(FolderOf(id)));
    }

    [Fact]
    public async Task Folder_with_an_unreadable_index_is_kept_but_not_listed()
    {
        var folder = Directory.CreateDirectory(Path.Join(_root, "0123456789abcdef"));
        await File.WriteAllTextAsync(Path.Join(folder.FullName, "index.json"), "{ not json");
        await File.WriteAllTextAsync(Path.Join(folder.FullName, new string('a', 64) + ".pdf"), "doc");

        var shelf = Shelf();

        Assert.Empty(shelf.Wehren);
        Assert.True(File.Exists(Path.Join(folder.FullName, "index.json")));
        Assert.True(File.Exists(Path.Join(folder.FullName, new string('a', 64) + ".pdf")));
    }

    [Fact]
    public async Task Unreadable_root_starts_an_empty_shelf_and_deletes_nothing()
    {
        if (!OperatingSystem.IsLinux())
        {
            return; // a folder is made unreadable by its Unix mode
        }

        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        await Shelf().AddAsync(Link("TokenAlpha0001"));
        File.SetUnixFileMode(_root, UnixFileMode.None);
        try
        {
            if (CanList(_root))
            {
                return; // the test runs with CAP_DAC_OVERRIDE, as root in a container: no mode stops it
            }

            var shelf = Shelf();

            Assert.Empty(shelf.Wehren);
        }
        finally
        {
            File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        Assert.Single(Shelf().Wehren);
    }

    private static bool CanList(string folder)
    {
        try
        {
            _ = Directory.EnumerateDirectories(folder).ToList();
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    // The folder of a Wehr whose index cannot be read is the only copy of its documents; adding the
    // same link again must not delete it when that add fails.
    [Fact]
    public async Task Failed_add_over_a_folder_with_an_unreadable_index_keeps_that_folder()
    {
        var folder = Directory.CreateDirectory(FolderOf(ExpectedId(Link("TokenAlpha0001"))));
        await File.WriteAllTextAsync(Path.Join(folder.FullName, "index.json"), "{ not json");
        await File.WriteAllTextAsync(Path.Join(folder.FullName, new string('a', 64) + ".pdf"), "doc");
        var shelf = Shelf();

        await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenAlpha0001")));

        Assert.True(File.Exists(Path.Join(folder.FullName, "index.json")));
        Assert.True(File.Exists(Path.Join(folder.FullName, new string('a', 64) + ".pdf")));
    }

    [Fact]
    public async Task Add_over_a_folder_with_an_unreadable_index_recovers_it()
    {
        var folder = Directory.CreateDirectory(FolderOf(ExpectedId(Link("TokenAlpha0001"))));
        await File.WriteAllTextAsync(Path.Join(folder.FullName, "index.json"), "{ not json");
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var shelf = Shelf();

        await shelf.AddAsync(Link("TokenAlpha0001"));

        Assert.Equal("Alpha", Assert.Single(shelf.Wehren).Index.Name);
        Assert.Equal("Alpha", Assert.Single(Shelf().Wehren).Index.Name);
    }

    // Without a readable index nothing says which file on disk is worth keeping, so a recovery that
    // skips a file commits nothing: the kept files wait for a recovery that gets everything.
    [Fact]
    public async Task Recovery_that_skips_a_file_keeps_the_folder_as_it_was()
    {
        var folder = Directory.CreateDirectory(FolderOf(ExpectedId(Link("TokenAlpha0001"))));
        var cached = Path.Join(folder.FullName, new string('a', 64) + ".pdf");
        await File.WriteAllTextAsync(Path.Join(folder.FullName, "index.json"), "{ not json");
        await File.WriteAllTextAsync(cached, "plan");
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan, now too large"));
        var shelf = new ShareShelf(_http, _root, _time, maxFileBytes: 10, maxTotalBytes: 100);

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(Link("TokenAlpha0001")));

        Assert.Equal("Nicht alle Dokumente konnten geladen werden. Die vorhandenen Dokumente bleiben erhalten.", e.Message);
        Assert.Empty(shelf.Wehren);
        Assert.Equal("plan", await File.ReadAllTextAsync(cached));
        Assert.Equal("{ not json", await File.ReadAllTextAsync(Path.Join(folder.FullName, "index.json")));
    }

    // A refused type is not a file that failed to load: it never will, so it must not block a recovery.
    [Fact]
    public async Task Recovery_of_a_share_holding_a_refused_type_succeeds()
    {
        var folder = Directory.CreateDirectory(FolderOf(ExpectedId(Link("TokenAlpha0001"))));
        await File.WriteAllTextAsync(Path.Join(folder.FullName, "index.json"), "{ not json");
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"), ("Dienstplan.docx", "d", "docx"));
        var shelf = Shelf();

        var report = await shelf.AddAsync(Link("TokenAlpha0001"));

        Assert.Equal(1, report.Ignored);
        Assert.Empty(report.Skipped);
        Assert.Equal("Plan.pdf", Assert.Single(Assert.Single(shelf.Wehren).Index.Documents).Name);
    }

    [Fact]
    public async Task Refused_types_are_counted_over_every_wehr()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _shares["TokenAlpha0001"].Files["Update.apk"] = ("u", "apk");
        _shares["TokenBeta00002"].Files["Seite.html"] = ("s", "html");
        _shares["TokenBeta00002"].Files["Logo.svg"] = ("l", "svg");

        var report = await shelf.SyncAllAsync();

        Assert.Equal(3, report.Ignored);
        Assert.Equal(0, report.Downloaded);
        Assert.Empty(report.Failed);
    }

    [Fact]
    public async Task Fresh_add_that_skips_a_file_is_added_with_the_skip_reported()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"), ("Video.mp4", "v", "far too large"));
        var shelf = new ShareShelf(_http, _root, _time, maxFileBytes: 10, maxTotalBytes: 100);

        var report = await shelf.AddAsync(Link("TokenAlpha0001"));

        Assert.Equal("Video.mp4", Assert.Single(report.Skipped));
        Assert.Equal("Plan.pdf", Assert.Single(Assert.Single(shelf.Wehren).Index.Documents).Name);
    }

    // A Wehr renamed on its server changes how the others are told apart; a failure is named as
    // the list shows it once the update is over.
    [Fact]
    public async Task Failure_is_named_as_the_shelf_shows_it_after_the_update()
    {
        Share("TokenAlpha0001", "Einsatzunterlagen", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Einsatzunterlagen", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        var (first, second) = FirstAndSecondToken(shelf);
        _shares[first] = ("Atemschutz", _shares[first].Files);
        _down.Add(second);

        var report = await shelf.SyncAllAsync();

        Assert.Equal("Einsatzunterlagen", Assert.Single(report.Failed).Name);
        Assert.Equal(ShelfNames.Of(shelf.Wehren)[ExpectedId(Link(second))], report.Failed[0].Name);
    }

    [Fact]
    public async Task Progress_is_named_as_the_shelf_shows_it_at_that_moment()
    {
        Share("TokenAlpha0001", "Einsatzunterlagen", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Einsatzunterlagen", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        var (first, next) = FirstAndSecondToken(shelf);
        _shares[first] = ("Atemschutz", _shares[first].Files);
        _shares[next].Files["Neu.pdf"] = ("n", "neu");
        var seen = new List<ShelfProgress>();

        await shelf.SyncAllAsync(new InlineProgress(seen.Add));

        // Only the second Wehr has a file to fetch; by then the first one is called Atemschutz.
        var second = seen.Where(p => p.Total > 0).ToList();
        Assert.NotEmpty(second);
        Assert.All(second, p => Assert.Equal("Einsatzunterlagen", p.Name));
    }

    // The tokens of the two Wehren in the order an update goes through them.
    private static (string First, string Second) FirstAndSecondToken(ShareShelf shelf)
    {
        var tokens = new List<string>();
        foreach (var wehr in shelf.Wehren)
        {
            Assert.True(NextcloudShareLink.TryParse(wehr.Index.Link, out var link));
            tokens.Add(link.Token);
        }

        Assert.Equal(2, tokens.Count);
        return (tokens[0], tokens[1]);
    }

    [Fact]
    public async Task A_wehr_failing_with_an_unexpected_exception_is_reported_and_the_next_one_updates()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _shares["TokenBeta00002"].Files["Neu.pdf"] = ("n", "neu");
        _onRequest = token =>
        {
            if (token == "TokenAlpha0001")
            {
                throw new InvalidOperationException("boom");
            }
        };

        var report = await shelf.SyncAllAsync();

        var failure = Assert.Single(report.Failed);
        Assert.Equal("Alpha", failure.Name);
        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", failure.Message);
        Assert.Equal(1, report.Downloaded);
        Assert.Equal(2, shelf.Wehren.Single(w => w.Index.Name == "Beta").Index.Documents.Count);
    }

    [Fact]
    public async Task An_id_already_on_the_shelf_is_refused_and_its_folder_survives()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var link = Link("TokenAlpha0001");
        await Shelf().AddAsync(link);
        var id = ExpectedId(link);
        var indexPath = Path.Join(FolderOf(id), "index.json");
        var index = (await File.ReadAllTextAsync(indexPath)).Replace(link.Text, "garbled", StringComparison.Ordinal);
        await File.WriteAllTextAsync(indexPath, index);
        var shelf = Shelf();
        Assert.Single(shelf.Wehren);
        _down.Add("TokenAlpha0001");

        var e = await Assert.ThrowsAsync<ShareException>(() => shelf.AddAsync(link));

        Assert.Equal("Diese Wehr ist schon eingetragen.", e.Message);
        Assert.True(File.Exists(indexPath));
        Assert.Single(shelf.Wehren);
    }

    [Fact]
    public async Task Changed_fires_after_add_sync_and_remove()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var shelf = Shelf();
        var changed = 0;
        shelf.Changed += (_, _) => changed++;

        await shelf.AddAsync(Link("TokenAlpha0001"));
        Assert.Equal(1, changed);

        _shares["TokenAlpha0001"].Files["Neu.pdf"] = ("n", "neu");
        await shelf.SyncAllAsync();
        Assert.Equal(3, changed); // once after the Wehr, once at the end

        shelf.Remove(shelf.Wehren[0].Id);
        Assert.Equal(4, changed);
    }

    [Fact]
    public async Task Failures_and_progress_of_an_update_use_the_shown_names()
    {
        Share("TokenAlpha0001", "Einsatzunterlagen", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Einsatzunterlagen", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        var names = ShelfNames.Of(shelf.Wehren);
        _down.Add("TokenAlpha0001");
        _shares["TokenBeta00002"].Files["Neu.pdf"] = ("n", "neu");
        var seen = new List<ShelfProgress>();

        var report = await shelf.SyncAllAsync(new InlineProgress(seen.Add));

        Assert.Equal(names[ExpectedId(Link("TokenAlpha0001"))], Assert.Single(report.Failed).Name);
        Assert.Contains(" · cloud.example.org", report.Failed[0].Name, StringComparison.Ordinal);
        Assert.All(seen, p => Assert.Equal(names[ExpectedId(Link("TokenBeta00002"))], p.Name));
        Assert.NotEmpty(seen);
    }

    [Fact]
    public async Task A_stalled_wehr_fails_on_its_idle_timeout_and_the_next_one_still_updates()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _shares["TokenAlpha0001"].Files["Plan.pdf"] = ("a2", "plan");
        _shares["TokenBeta00002"].Files["Neu.pdf"] = ("n", "neu");
        var stall = new StallingStream(Encoding.UTF8.GetBytes("pl"));
        _handler.Respond(r => r.Method == HttpMethod.Get && RequestPath(r).Contains("TokenAlpha0001", StringComparison.Ordinal)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(stall) }
            : Serve(r));

        var sync = shelf.SyncAllAsync();
        await stall.Stalled.WaitAsync(TimeSpan.FromSeconds(30));
        _time.Advance(ShareLibrary.IdleTimeout);
        var report = await sync.WaitAsync(TimeSpan.FromSeconds(30));

        var failure = Assert.Single(report.Failed);
        Assert.Equal("Alpha", failure.Name);
        Assert.Equal("Keine Verbindung zum Server. Internetverbindung prüfen.", failure.Message);
        Assert.Equal("a", Assert.Single(shelf.Wehren.Single(w => w.Index.Name == "Alpha").Index.Documents).ETag);
        Assert.Equal(2, shelf.Wehren.Single(w => w.Index.Name == "Beta").Index.Documents.Count);
    }

    [Fact]
    public async Task Changed_fires_after_each_wehr_before_the_next_one_starts()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        Share("TokenBeta00002", "Beta", ("Liste.pdf", "b", "liste"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        await shelf.AddAsync(Link("TokenBeta00002"));
        _shares["TokenAlpha0001"].Files["Neu.pdf"] = ("n", "neu");
        var changed = 0;
        int? beforeBeta = null;
        var alphaDocumentsThen = 0;
        shelf.Changed += (_, _) => changed++;
        _onRequest = token =>
        {
            if (token == "TokenBeta00002" && beforeBeta is null)
            {
                beforeBeta = changed;
                alphaDocumentsThen = shelf.Wehren.Single(w => w.Index.Name == "Alpha").Index.Documents.Count;
            }
        };

        await shelf.SyncAllAsync();

        Assert.Equal(1, beforeBeta);
        Assert.Equal(2, alphaDocumentsThen);
    }

    [Fact]
    public async Task PathOf_a_document_not_in_the_wehrs_index_throws()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        var wehr = Assert.Single(shelf.Wehren);
        var stranger = wehr.Index.Documents[0] with { Path = "Anderes.pdf", LocalFile = new string('0', 64) + ".pdf" };

        Assert.Throws<InvalidOperationException>(() => shelf.PathOf(wehr.Id, stranger));
    }

    [Fact]
    public async Task PathOf_a_document_whose_file_is_gone_throws()
    {
        Share("TokenAlpha0001", "Alpha", ("Plan.pdf", "a", "plan"));
        var shelf = Shelf();
        await shelf.AddAsync(Link("TokenAlpha0001"));
        var wehr = Assert.Single(shelf.Wehren);
        var document = wehr.Index.Documents[0];
        File.Delete(shelf.PathOf(wehr.Id, document));

        Assert.Throws<InvalidOperationException>(() => shelf.PathOf(wehr.Id, document));
    }
}
