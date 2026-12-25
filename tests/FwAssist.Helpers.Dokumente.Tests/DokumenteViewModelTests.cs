using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.Testing;

namespace FwAssist.Helpers.Dokumente.Tests;

public class DokumenteViewModelTests
{
    private const string LinkA = "https://cloud.example.de/s/AAAAAAAAAAAAAAA";
    private const string LinkB = "https://cloud.example.de/s/BBBBBBBBBBBBBBB";

    private readonly FakeShareShelf _shelf = new();
    private readonly FakeDocumentViewer _viewer = new();
    private readonly InMemoryHelperSettings _settings = new();
    private readonly FakeScreenReader _reader = new();

    private DokumenteViewModel Create() => new(_shelf, _viewer, _settings, _reader, new UtcTime());

    private DokumenteViewModel CreateScanning(FakeQrScanner scanner) => new(_shelf, _viewer, _settings, _reader, new UtcTime(), scanner);

    private static SharedDocument Doc(string path, long size = 1000, DateTimeOffset? modified = null) =>
        new(path, path[(path.LastIndexOf('/') + 1)..], size, modified ?? new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero), "etag", "h" + path.GetHashCode(StringComparison.Ordinal));

    private static ShelfWehr Wehr(string id, string name, DateTimeOffset? sync = null, params SharedDocument[] docs) =>
        new(id, new ShareIndex(LinkA + id, name, sync ?? new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), docs));

    private DokumenteViewModel WithShare(params SharedDocument[] docs)
    {
        _shelf.Put(Wehr("a", "FF Musterstadt", null, docs));
        return Create();
    }

    private DokumenteViewModel WithTwo()
    {
        _shelf.Put(Wehr("b", "FF Zweitdorf", null, Doc("Plan.pdf"), Doc("Ordner/X.pdf")));
        _shelf.Put(Wehr("a", "FF Altstadt", null, Doc("Hinweis.pdf")));
        return Create();
    }

    [Fact]
    public void Without_a_wehr_the_quelle_tab_is_selected()
    {
        var vm = new DokumenteViewModel(_shelf, _viewer, _settings, null, new FakeTimeProvider());

        Assert.True(vm.IsQuelleSelected);
        Assert.False(vm.IsDokumenteSelected);
        Assert.False(vm.HasWehr);
        Assert.Null(vm.StandText);
        Assert.Empty(vm.Documents);
        Assert.Empty(vm.Wehren);
        Assert.Empty(vm.Sources);
    }

    [Fact]
    public async Task Invalid_link_is_an_error()
    {
        var vm = Create();
        vm.LinkInput = "http://example.de/nope";

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("Kein Dokumenten-Link einer Wehr.", vm.Status);
        Assert.True(vm.IsError);
        Assert.True(vm.HasError);
        Assert.False(vm.HasNotice);
        Assert.Empty(_shelf.Added);
        Assert.Contains("Kein Dokumenten-Link einer Wehr.", _reader.Said);
    }

    [Fact]
    public async Task Adding_a_wehr_says_its_name_and_clears_the_field()
    {
        _shelf.NextAdd = (link, _, _) =>
        {
            _shelf.Put(new ShelfWehr("w1", new ShareIndex(link.Text, "FF Musterstadt", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), [Doc("a.pdf")])));
            return Task.FromResult(new SyncReport(1, 0, []));
        };
        var vm = Create();
        vm.LinkInput = "  " + LinkA + " ";

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal(LinkA, Assert.Single(_shelf.Added).Text);
        Assert.Equal("FF Musterstadt hinzugefügt.", vm.Status);
        Assert.False(vm.IsError);
        Assert.True(vm.HasNotice);
        Assert.Null(vm.LinkInput);
        Assert.True(vm.IsDokumenteSelected);
        Assert.Equal("Dokumente", _settings.Get("dokumente.seite"));
        Assert.True(vm.HasWehr);
        Assert.False(vm.IsSyncing);
        Assert.Contains("FF Musterstadt hinzugefügt.", _reader.Said);
    }

    [Fact]
    public async Task Adding_a_wehr_names_the_files_it_skipped()
    {
        _shelf.NextAdd = (link, _, _) =>
        {
            _shelf.Put(new ShelfWehr("w1", new ShareIndex(link.Text, "FF Musterstadt", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), [])));
            return Task.FromResult(new SyncReport(0, 0, ["Ordner/Video.mp4"]));
        };
        var vm = Create();
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("FF Musterstadt hinzugefügt. Übersprungen: Video.mp4.", vm.Status);
        Assert.False(vm.IsError);
        Assert.Contains("FF Musterstadt hinzugefügt. Übersprungen: Video.mp4.", _reader.Said);
    }

    [Fact]
    public async Task Adding_a_wehr_counts_the_files_of_a_refused_type()
    {
        _shelf.NextAdd = (link, _, _) =>
        {
            _shelf.Put(new ShelfWehr("w1", new ShareIndex(link.Text, "FF Musterstadt", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), [])));
            return Task.FromResult(new SyncReport(1, 0, ["Ordner/Video.mp4"], Ignored: 1));
        };
        var vm = Create();
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("FF Musterstadt hinzugefügt. 1 Datei ausgelassen: nur PDF, Bild und Video. Übersprungen: Video.mp4.", vm.Status);
        Assert.False(vm.IsError);
    }

    [Fact]
    public async Task Link_typed_while_a_wehr_is_added_stays_in_the_field()
    {
        DokumenteViewModel? vm = null;
        _shelf.NextAdd = (link, _, _) =>
        {
            Assert.NotNull(vm);
            vm.LinkInput = LinkB;
            _shelf.Put(new ShelfWehr("w1", new ShareIndex(link.Text, "FF Musterstadt", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), [])));
            return Task.FromResult(new SyncReport(0, 0, []));
        };
        vm = Create();
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal(LinkA, Assert.Single(_shelf.Added).Text);
        Assert.Equal(LinkB, vm.LinkInput);
    }

    [Fact]
    public async Task Adding_a_present_wehr_shows_the_shelf_message()
    {
        var vm = WithShare(Doc("a.pdf"));
        _shelf.NextAdd = (_, _, _) => throw new ShareException("Diese Wehr ist schon eingetragen.");
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("Diese Wehr ist schon eingetragen.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Equal(LinkA, vm.LinkInput);
        Assert.Single(vm.Sources);
    }

    [Fact]
    public async Task Adding_a_sixth_wehr_shows_the_shelf_message()
    {
        var vm = Create();
        _shelf.NextAdd = (_, _, _) => throw new ShareException("Mehr als 5 Wehren werden nicht unterstützt.");
        vm.LinkInput = LinkB;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("Mehr als 5 Wehren werden nicht unterstützt.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task Cancelled_add_says_so()
    {
        var vm = Create();
        _shelf.NextAdd = (_, _, _) => throw new OperationCanceledException();
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("Abgleich abgebrochen.", vm.Status);
        Assert.False(vm.IsError);
        Assert.False(vm.IsSyncing);
        Assert.False(vm.HasWehr);
    }

    [Fact]
    public void Field_label_changes_once_a_wehr_is_there()
    {
        var vm = Create();
        Assert.Equal("LINK DEINER WEHR", vm.LinkLabel);

        _shelf.Put(Wehr("a", "FF Musterstadt"));

        Assert.Equal("LINK EINER WEITEREN WEHR", vm.LinkLabel);
    }

    [Fact]
    public async Task Status_counts_one_file_nothing_and_removals()
    {
        var vm = WithShare();

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, [], []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("1 Datei geladen.", vm.Status);

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(0, 0, [], []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("Alles aktuell.", vm.Status);

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(0, 3, [], []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("3 Dateien entfernt.", vm.Status);

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(0, 1, [], []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("1 Datei entfernt.", vm.Status);

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(2, 1, [], []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("2 Dateien geladen, 1 entfernt.", vm.Status);
        Assert.False(vm.IsError);
    }

    [Fact]
    public async Task Update_with_one_failing_wehr_names_it()
    {
        var vm = WithTwo();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, [], [new ShelfFailure("FF Zweitdorf", "Keine Verbindung.")]));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("FF Zweitdorf: Keine Verbindung.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Contains("FF Zweitdorf: Keine Verbindung.", _reader.Said);
    }

    [Fact]
    public async Task Update_with_a_failing_wehr_also_names_the_files_skipped_elsewhere()
    {
        var vm = WithTwo();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, ["Ordner/Video.mp4"], [new ShelfFailure("FF Zweitdorf", "Keine Verbindung.")]));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("FF Zweitdorf: Keine Verbindung.\nÜbersprungen: Video.mp4.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Contains("FF Zweitdorf: Keine Verbindung.\nÜbersprungen: Video.mp4.", _reader.Said);
    }

    [Fact]
    public async Task Update_with_two_failing_wehren_names_both()
    {
        var vm = WithTwo();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(0, 0, [], [new ShelfFailure("FF Altstadt", "Kein Netz."), new ShelfFailure("FF Zweitdorf", "Zu gross.")]));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("FF Altstadt: Kein Netz.\nFF Zweitdorf: Zu gross.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task Cancelled_update_says_so()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _shelf.NextSyncAll = async (_, token) =>
        {
            vm.CancelSyncCommand.Execute(null);
            await Task.Delay(Timeout.Infinite, token);
            return new ShelfSyncReport(0, 0, [], []);
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("Abgleich abgebrochen.", vm.Status);
        Assert.False(vm.IsError);
        Assert.False(vm.IsSyncing);
        Assert.Single(vm.Documents);
    }

    [Fact]
    public async Task Skipped_files_are_named()
    {
        var vm = WithShare();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, ["Atemschutz/Video.mp4", "Gross.zip"], []));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("1 Datei geladen. Übersprungen: Video.mp4, Gross.zip.", vm.Status);
        Assert.False(vm.IsError);
    }

    [Fact]
    public async Task Files_of_a_refused_type_are_counted_after_the_result()
    {
        var vm = WithShare();

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, [], [], Ignored: 3));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("1 Datei geladen. 3 Dateien ausgelassen: nur PDF, Bild und Video.", vm.Status);
        Assert.False(vm.IsError);

        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(0, 0, [], [], Ignored: 1));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("Alles aktuell. 1 Datei ausgelassen: nur PDF, Bild und Video.", vm.Status);
    }

    [Fact]
    public async Task Update_with_a_failing_wehr_also_counts_the_refused_files()
    {
        var vm = WithShare();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, [], [new ShelfFailure("FF Zweitdorf", "Keine Verbindung.")], Ignored: 2));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("FF Zweitdorf: Keine Verbindung.\n2 Dateien ausgelassen: nur PDF, Bild und Video.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task Three_skipped_files_are_all_named()
    {
        var vm = WithShare();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, ["a.mp4", "b.mp4", "c.mp4"], []));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("1 Datei geladen. Übersprungen: a.mp4, b.mp4, c.mp4.", vm.Status);
    }

    [Fact]
    public async Task More_than_three_skipped_files_name_three_and_count_the_rest()
    {
        var vm = WithShare();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(1, 0, [.. Enumerable.Range(1, 1000).Select(i => $"Videos/v{i}.mp4")], []));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("1 Datei geladen. Übersprungen: v1.mp4, v2.mp4, v3.mp4 und 997 weitere.", vm.Status);
    }

    [Fact]
    public async Task Progress_names_the_wehr_while_updating_and_is_cleared_after()
    {
        var vm = WithShare();
        double seen = -1;
        string? seenText = null;
        bool syncing = false;
        _shelf.NextSyncAll = (progress, _) =>
        {
            progress?.Report(new ShelfProgress("FF Musterstadt", 12, 40));
            seen = vm.Progress;
            seenText = vm.ProgressText;
            syncing = vm.IsSyncing;
            return Task.FromResult(new ShelfSyncReport(40, 0, [], []));
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal(0.3, seen, 5);
        Assert.Equal("FF Musterstadt: 12 / 40 Dateien", seenText);
        Assert.True(syncing);
        Assert.Null(vm.ProgressText);
        Assert.False(vm.IsSyncing);
    }

    [Fact]
    public async Task Progress_without_a_total_stays_empty()
    {
        var vm = WithShare();
        double seen = -1;
        _shelf.NextSyncAll = (progress, _) =>
        {
            progress?.Report(new ShelfProgress("FF Musterstadt", 0, 0));
            seen = vm.Progress;
            return Task.FromResult(new ShelfSyncReport(0, 0, [], []));
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal(0, seen, 5);
    }

    [Fact]
    public async Task A_second_update_does_not_start_while_one_runs()
    {
        var vm = WithShare();
        var gate = new TaskCompletionSource<ShelfSyncReport>();
        _shelf.NextSyncAll = (_, _) => gate.Task;

        var first = vm.SyncCommand.ExecuteAsync(null);
        Assert.True(vm.IsSyncing);
        Assert.False(vm.SyncCommand.CanExecute(null));
        Assert.False(vm.AddWehrCommand.CanExecute(null));
        Assert.False(vm.RemoveCommand.CanExecute(vm.Sources[0]));
        vm.LinkInput = LinkB;
        await vm.AddWehrCommand.ExecuteAsync(null);
        Assert.Empty(_shelf.Added);

        gate.SetResult(new ShelfSyncReport(0, 0, [], []));
        await first;
        Assert.True(vm.SyncCommand.CanExecute(null));
        Assert.True(vm.RemoveCommand.CanExecute(vm.Sources[0]));
        Assert.Equal(1, _shelf.SyncAllCalls);
    }

    [Fact]
    public void Update_is_not_offered_without_a_wehr()
    {
        Assert.False(Create().SyncCommand.CanExecute(null));
    }

    [Fact]
    public void One_wehr_shows_its_root_directly()
    {
        var vm = WithShare(
            Doc("Hinweis.pdf"),
            Doc("Atemschutz/Plan.pdf"),
            Doc("Atemschutz/Alt/X.pdf"),
            Doc("Gefahrstoffe/Y.pdf"));

        Assert.Empty(vm.Wehren);
        Assert.False(vm.ShowsWehren);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
        Assert.Equal(["Atemschutz", "Gefahrstoffe"], vm.Folders.Select(f => f.Name));
        Assert.Equal(["2 Dateien", "1 Datei"], vm.Folders.Select(f => f.Detail));
        Assert.Equal(["Atemschutz", "Gefahrstoffe"], vm.Folders.Select(f => f.Path));
        Assert.False(vm.CanGoUp);
    }

    [Fact]
    public void Two_wehren_show_one_row_each_sorted_by_name()
    {
        var vm = WithTwo();

        Assert.True(vm.ShowsWehren);
        Assert.Equal(["FF Altstadt", "FF Zweitdorf"], vm.Wehren.Select(w => w.Name));
        Assert.Equal(["1 Datei", "2 Dateien"], vm.Wehren.Select(w => w.FileCountText));
        Assert.Empty(vm.Documents);
        Assert.Empty(vm.Folders);
        Assert.False(vm.CanGoUp);
    }

    [Fact]
    public void Opening_a_wehr_shows_its_root_and_up_goes_back_to_the_wehren()
    {
        var vm = WithTwo();

        vm.OpenWehrCommand.Execute(vm.Wehren[1]);

        Assert.False(vm.ShowsWehren);
        Assert.Empty(vm.Wehren);
        Assert.Equal(["Plan.pdf"], vm.Documents.Select(d => d.Name));
        Assert.Equal("Ordner", Assert.Single(vm.Folders).Name);
        Assert.True(vm.CanGoUp);
        Assert.Equal("Wehren", vm.UpText);

        vm.OpenFolderCommand.Execute(vm.Folders[0]);
        Assert.Equal("FF Zweitdorf", vm.UpText);
        vm.GoUpCommand.Execute(null);
        Assert.Equal(string.Empty, vm.CurrentFolder);
        Assert.Equal("Wehren", vm.UpText);

        vm.GoUpCommand.Execute(null);

        Assert.True(vm.ShowsWehren);
        Assert.Equal(2, vm.Wehren.Count);
        Assert.Empty(vm.Documents);
        Assert.False(vm.CanGoUp);
    }

    [Fact]
    public void Names_are_sorted_ignoring_case()
    {
        var vm = WithShare(Doc("b.pdf"), Doc("A.pdf"), Doc("c.pdf"), Doc("zeta/x.pdf"), Doc("Alpha/x.pdf"), Doc("beta/x.pdf"));

        Assert.Equal(["A.pdf", "b.pdf", "c.pdf"], vm.Documents.Select(d => d.Name));
        Assert.Equal(["Alpha", "beta", "zeta"], vm.Folders.Select(f => f.Name));
    }

    [Fact]
    public void Opening_a_folder_and_going_up()
    {
        var vm = WithShare(Doc("Atemschutz/Plan.pdf"), Doc("Atemschutz/Alt/X.pdf"), Doc("Atemschutz/Alt/Z.pdf"), Doc("Gefahrstoffe/Y.pdf"));

        vm.OpenFolderCommand.Execute(vm.Folders[0]);

        Assert.Equal("Atemschutz", vm.CurrentFolder);
        Assert.True(vm.CanGoUp);
        Assert.Equal("Übersicht", vm.UpText);
        Assert.Equal(["Plan.pdf"], vm.Documents.Select(d => d.Name));
        Assert.Equal("Atemschutz/Alt", Assert.Single(vm.Folders).Path);
        Assert.Equal("2 Dateien", vm.Folders[0].Detail);

        vm.OpenFolderCommand.Execute(vm.Folders[0]);

        Assert.Equal("Atemschutz/Alt", vm.CurrentFolder);
        Assert.Equal("Atemschutz", vm.UpText);
        Assert.Equal(["X.pdf", "Z.pdf"], vm.Documents.Select(d => d.Name));

        vm.GoUpCommand.Execute(null);
        Assert.Equal("Atemschutz", vm.CurrentFolder);
        vm.GoUpCommand.Execute(null);
        Assert.Equal(string.Empty, vm.CurrentFolder);
        Assert.False(vm.CanGoUp);
    }

    [Fact]
    public void A_folder_that_disappears_sends_the_list_to_the_top()
    {
        var vm = WithShare(Doc("Atemschutz/Plan.pdf"), Doc("Hinweis.pdf"));
        vm.OpenFolderCommand.Execute(vm.Folders[0]);

        _shelf.Put(Wehr("a", "FF Musterstadt", null, Doc("Hinweis.pdf")));

        Assert.Equal(string.Empty, vm.CurrentFolder);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public void Opening_a_document_hands_its_local_path_to_the_viewer()
    {
        var doc = Doc("Hinweis.pdf");
        var vm = WithShare(doc);

        vm.OpenDocumentCommand.Execute(vm.Documents[0]);

        var (path, name) = Assert.Single(_viewer.Opened);
        Assert.Equal(_shelf.PathOf("a", doc), path);
        Assert.Equal("Hinweis.pdf", name);
        Assert.Null(vm.Status);
    }

    // An index from before the allowlist may still list such a file until the next update.
    [Theory]
    [InlineData("Dienstplan.docx")]
    [InlineData("Logo.svg")]
    [InlineData("Update.apk")]
    public void A_document_of_a_refused_type_is_never_handed_to_the_viewer(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var vm = WithShare(Doc(name));

        vm.OpenDocumentCommand.Execute(vm.Documents[0]);

        Assert.Empty(_viewer.Opened);
        Assert.Equal("Nur PDF, Bild und Video werden geöffnet.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public void Viewer_refusal_is_an_error()
    {
        _viewer.Result = false;
        var vm = WithShare(Doc("Hinweis.pdf"));

        vm.OpenDocumentCommand.Execute(vm.Documents[0]);

        Assert.Equal("Keine App zum Öffnen dieser Datei gefunden.", vm.Status);
        Assert.True(vm.IsError);

        _viewer.Result = true;
        vm.OpenDocumentCommand.Execute(vm.Documents[0]);
        Assert.Null(vm.Status);
        Assert.False(vm.IsError);
    }

    [Fact]
    public void Sources_list_one_row_per_wehr_with_host_size_and_stand()
    {
        var vm = WithTwo();

        Assert.Equal(["FF Altstadt", "FF Zweitdorf"], vm.Sources.Select(s => s.Name));
        Assert.Equal(["a", "b"], vm.Sources.Select(s => s.Id));
        Assert.All(vm.Sources, s => Assert.Equal("cloud.example.de", s.Host));
        Assert.Equal(["1 KB", "2 KB"], vm.Sources.Select(s => s.SizeText));
        Assert.All(vm.Sources, s => Assert.Equal("Stand: 03.12.2026 14:20", s.StandText));
    }

    [Fact]
    public void Sources_say_what_each_wehr_publishes_for_the_app()
    {
        var wehrdaten = new FakeWehrdaten();
        wehrdaten.SetStatus("a", "Wehrdaten: 42 Kontakte (Stand 01.12.2026)");
        _shelf.Put(Wehr("a", "FF Altstadt", null, Doc("Hinweis.pdf")));
        _shelf.Put(Wehr("b", "FF Zweitdorf", null, Doc("Plan.pdf")));

        var vm = new DokumenteViewModel(_shelf, _viewer, _settings, _reader, new UtcTime(), wehrdaten: wehrdaten);

        Assert.Equal("Wehrdaten: 42 Kontakte (Stand 01.12.2026)", vm.Sources[0].WehrdatenText);
        Assert.True(vm.Sources[0].HasWehrdatenText);
        Assert.Null(vm.Sources[1].WehrdatenText);
        Assert.False(vm.Sources[1].HasWehrdatenText);
    }

    [Fact]
    public void Sources_follow_the_shelf_to_a_refused_wehrdaten_file()
    {
        var wehrdaten = new FakeWehrdaten();
        _shelf.Put(Wehr("a", "FF Altstadt", null, Doc("Hinweis.pdf")));
        var vm = new DokumenteViewModel(_shelf, _viewer, _settings, _reader, new UtcTime(), wehrdaten: wehrdaten);
        Assert.Null(vm.Sources[0].WehrdatenText);

        wehrdaten.SetStatus("a", "kontakte.json ist kein gültiges JSON (Zeile 3).");
        _shelf.RaiseChanged();

        Assert.Equal("kontakte.json ist kein gültiges JSON (Zeile 3).", vm.Sources[0].WehrdatenText);
    }

    [Fact]
    public void Without_wehrdaten_the_sources_say_nothing_about_them()
    {
        var vm = WithTwo();

        Assert.All(vm.Sources, s => Assert.False(s.HasWehrdatenText));
    }

    [Fact]
    public async Task Update_names_a_refused_wehrdaten_file_with_its_wehr_as_an_error()
    {
        var vm = WithTwo();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(
            1, 0, [], [], WehrdatenFehler: [new ShelfFailure("FF Zweitdorf", "kontakte.json: „format“ muss „fwassist.kontakte“ sein.")]));

        await vm.SyncCommand.ExecuteAsync(null);

        const string expected = "1 Datei geladen.\nFF Zweitdorf: kontakte.json: „format“ muss „fwassist.kontakte“ sein.";
        Assert.Equal(expected, vm.Status);
        Assert.True(vm.IsError);
        Assert.Contains(expected, _reader.Said);
    }

    [Fact]
    public async Task Update_with_a_failing_wehr_also_names_a_refused_wehrdaten_file()
    {
        var vm = WithTwo();
        _shelf.NextSyncAll = (_, _) => Task.FromResult(new ShelfSyncReport(
            0, 0, [], [new ShelfFailure("FF Altstadt", "Keine Verbindung.")], WehrdatenFehler: [new ShelfFailure("FF Zweitdorf", "kontakte.json ist kein gültiges JSON.")]));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("FF Altstadt: Keine Verbindung.\nFF Zweitdorf: kontakte.json ist kein gültiges JSON.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task Adding_a_wehr_with_a_refused_wehrdaten_file_says_so()
    {
        _shelf.NextAdd = (link, _, _) =>
        {
            _shelf.Put(new ShelfWehr("w1", new ShareIndex(link.Text, "FF Musterstadt", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), [Doc("a.pdf")])));
            return Task.FromResult(new SyncReport(1, 0, [], WehrdatenFehler: ["kontakte.json, Eintrag 1: „name“ fehlt."]));
        };
        var vm = Create();
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("FF Musterstadt hinzugefügt.\nkontakte.json, Eintrag 1: „name“ fehlt.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public void Removing_a_wehr_asks_first_and_removes_only_it()
    {
        var vm = WithTwo();
        var first = vm.Sources[0];
        var second = vm.Sources[1];

        Assert.False(first.IsConfirming);
        vm.RemoveCommand.Execute(first);
        Assert.True(vm.Sources[0].IsConfirming);
        Assert.False(vm.Sources[1].IsConfirming);
        Assert.Empty(_shelf.Removed);

        vm.RemoveCommand.Execute(second);
        Assert.False(vm.Sources[0].IsConfirming);
        Assert.True(vm.Sources[1].IsConfirming);

        vm.CancelRemoveCommand.Execute(null);
        Assert.All(vm.Sources, s => Assert.False(s.IsConfirming));
        Assert.Empty(_shelf.Removed);

        vm.RemoveCommand.Execute(vm.Sources[0]);
        vm.ConfirmRemoveCommand.Execute(vm.Sources[0]);

        Assert.Equal(["a"], _shelf.Removed);
        var left = Assert.Single(vm.Sources);
        Assert.Equal("b", left.Id);
        Assert.False(left.IsConfirming);
        Assert.True(vm.HasWehr);
        Assert.Equal(["Plan.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public void Removing_the_last_wehr_goes_to_the_quelle()
    {
        var vm = WithShare(Doc("a.pdf"));
        vm.IsDokumenteSelected = true;

        vm.RemoveCommand.Execute(vm.Sources[0]);
        vm.ConfirmRemoveCommand.Execute(vm.Sources[0]);

        Assert.False(vm.HasWehr);
        Assert.True(vm.IsQuelleSelected);
        Assert.Empty(vm.Documents);
        Assert.Null(vm.StandText);
        Assert.Equal("LINK DEINER WEHR", vm.LinkLabel);
        Assert.Null(vm.Status);
    }

    [Fact]
    public void Removing_the_open_wehr_returns_to_the_top()
    {
        var vm = WithTwo();
        vm.OpenWehrCommand.Execute(vm.Wehren[1]);
        vm.OpenFolderCommand.Execute(vm.Folders[0]);

        var open = vm.Sources.Single(s => s.Id == "b");
        vm.RemoveCommand.Execute(open);
        vm.ConfirmRemoveCommand.Execute(open);

        Assert.Equal(string.Empty, vm.CurrentFolder);
        Assert.False(vm.CanGoUp);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public void A_wehr_that_vanishes_while_open_sends_the_list_to_the_top()
    {
        var vm = WithTwo();
        vm.OpenWehrCommand.Execute(vm.Wehren[1]);

        _shelf.Remove("b");

        Assert.False(vm.CanGoUp);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public void Failed_remove_says_so_and_the_wehr_is_no_longer_listed()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        vm.IsDokumenteSelected = true;
        _shelf.RemoveFailure = new ShareException("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.");
        var row = vm.Sources[0];
        vm.RemoveCommand.Execute(row);

        vm.ConfirmRemoveCommand.Execute(row);

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", vm.Status);
        Assert.True(vm.IsError);
        Assert.False(vm.HasWehr);
        Assert.Empty(vm.Sources);
        Assert.Empty(vm.Documents);
        Assert.True(vm.IsQuelleSelected);
    }

    [Fact]
    public void Remove_that_fails_before_unlisting_keeps_the_wehr_and_closes_the_confirm()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _shelf.RemoveFailure = new ShareException("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.");
        _shelf.RemoveFailureKeepsWehr = true;
        var row = vm.Sources[0];
        vm.RemoveCommand.Execute(row);

        vm.ConfirmRemoveCommand.Execute(row);

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", vm.Status);
        Assert.True(vm.IsError);
        Assert.True(vm.HasWehr);
        Assert.Single(vm.Sources);
        Assert.False(vm.Sources[0].IsConfirming);
    }

    [Fact]
    public void An_unexpected_failure_while_removing_is_an_error_not_a_crash()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _shelf.RemoveFailure = new InvalidOperationException("boom");
        _shelf.RemoveFailureKeepsWehr = true;
        var row = vm.Sources[0];
        vm.RemoveCommand.Execute(row);

        vm.ConfirmRemoveCommand.Execute(row);

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", vm.Status);
        Assert.True(vm.IsError);
        Assert.False(vm.Sources[0].IsConfirming);
    }

    [Fact]
    public async Task An_unexpected_failure_while_adding_is_an_error_not_a_crash()
    {
        var vm = Create();
        _shelf.NextAdd = (_, _, _) => throw new InvalidOperationException("boom");
        vm.LinkInput = LinkA;

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", vm.Status);
        Assert.True(vm.IsError);
        Assert.False(vm.IsSyncing);
    }

    [Fact]
    public async Task An_unexpected_failure_while_updating_is_an_error_not_a_crash()
    {
        var vm = WithShare();
        _shelf.NextSyncAll = (_, _) => throw new InvalidOperationException("boom");

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task Update_with_one_failing_wehr_names_it_and_shows_the_others_new_documents()
    {
        var vm = WithTwo();
        vm.OpenWehrCommand.Execute(vm.Wehren[1]);
        _shelf.NextSyncAll = (_, _) =>
        {
            _shelf.Put(Wehr("b", "FF Zweitdorf", null, Doc("Plan.pdf"), Doc("Neu.pdf")));
            return Task.FromResult(new ShelfSyncReport(1, 0, [], [new ShelfFailure("FF Altstadt", "Keine Verbindung.")]));
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("FF Altstadt: Keine Verbindung.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Equal(["Neu.pdf", "Plan.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public async Task Cancel_during_the_second_wehr_says_so_and_shows_the_first_wehrs_new_documents()
    {
        var vm = WithTwo();
        vm.OpenWehrCommand.Execute(vm.Wehren[0]);
        _shelf.NextSyncAll = (_, _) =>
        {
            _shelf.Put(Wehr("a", "FF Altstadt", null, Doc("Hinweis.pdf"), Doc("Neu.pdf")));
            throw new OperationCanceledException();
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("Abgleich abgebrochen.", vm.Status);
        Assert.False(vm.IsError);
        Assert.Equal(["Hinweis.pdf", "Neu.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public void With_several_wehren_the_first_folder_level_goes_up_to_the_name_of_its_wehr()
    {
        var vm = WithTwo();
        vm.OpenWehrCommand.Execute(vm.Wehren[1]);

        vm.OpenFolderCommand.Execute(vm.Folders[0]);

        Assert.Equal("FF Zweitdorf", vm.UpText);
    }

    [Fact]
    public void A_document_that_is_gone_says_so_and_the_rows_are_rebuilt()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        var row = vm.Documents[0];
        _shelf.Remove("a");

        vm.OpenDocumentCommand.Execute(row);

        Assert.Equal("Dieses Dokument ist nicht mehr auf dem Telefon.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Empty(_viewer.Opened);
        Assert.Empty(vm.Documents);
    }

    [Fact]
    public void Stand_shows_the_last_sync_in_german_format()
    {
        var vm = WithShare(Doc("a.pdf"));

        Assert.Equal("Stand: 03.12.2026 14:20", vm.StandText);
    }

    [Fact]
    public void Stand_is_the_oldest_update()
    {
        _shelf.Put(Wehr("a", "FF Altstadt", new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)));
        _shelf.Put(Wehr("b", "FF Zweitdorf", new DateTimeOffset(2026, 11, 30, 7, 5, 0, TimeSpan.Zero)));

        var vm = Create();

        Assert.Equal("Stand: 30.11.2026 07:05", vm.StandText);
    }

    [Fact]
    public void Stand_and_dates_are_in_local_time()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        _shelf.Put(Wehr("a", "FF Musterstadt", null, Doc("a.pdf", modified: new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero))));
        var vm = new DokumenteViewModel(_shelf, _viewer, _settings, null, new UtcTime(zone));

        Assert.Equal("Stand: 03.12.2026 16:20", vm.StandText);
        Assert.Equal("1 KB · 02.12.2026", vm.Documents[0].Detail);
    }

    [Fact]
    public void Details_give_size_and_date_and_omit_an_unknown_date()
    {
        var vm = WithShare(
            Doc("a.pdf", 850 * 1024),
            Doc("b.pdf", (long)(1.2 * 1024 * 1024), new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero)),
            Doc("c.pdf", 2048, DateTimeOffset.MinValue));

        Assert.Equal("850 KB · 01.12.2026", vm.Documents[0].Detail);
        Assert.Equal("1,2 MB · 01.12.2026", vm.Documents[1].Detail);
        Assert.Equal("2 KB", vm.Documents[2].Detail);
    }

    [Fact]
    public void Size_text_sums_all_documents_including_those_in_folders()
    {
        var vm = WithShare(Doc("a.pdf", 512 * 1024), Doc("x/b.pdf", (1024 * 1024) + (512 * 1024)));

        Assert.Equal("2,0 MB", vm.Sources[0].SizeText);
    }

    [Fact]
    public void Just_below_a_megabyte_is_still_kilobytes()
    {
        var vm = WithShare(Doc("a.pdf", (1024 * 1024) - 1), Doc("b.pdf", 1024 * 1024));

        Assert.Equal("1.024 KB", vm.Documents[0].Detail.Split(' ')[0] + " KB");
        Assert.StartsWith("1,0 MB", vm.Documents[1].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void The_tab_is_stored_and_a_wehr_opens_on_the_documents_by_default()
    {
        var vm = WithShare();
        Assert.True(vm.IsDokumenteSelected);

        vm.IsQuelleSelected = true;
        vm.IsDokumenteSelected = false;

        Assert.True(vm.IsQuelleSelected);
        Assert.Equal("Quelle", _settings.Get("dokumente.seite"));
        Assert.True(Create().IsQuelleSelected);
    }

    [Fact]
    public void A_stored_tab_that_is_no_tab_is_ignored()
    {
        _shelf.Put(Wehr("a", "FF Musterstadt"));
        _settings.Set("dokumente.seite", "17");

        Assert.True(Create().IsDokumenteSelected);
    }

    [Fact]
    public void Changes_of_the_shelf_rebuild_the_rows()
    {
        var vm = WithShare(Doc("a.pdf"));

        _shelf.Put(Wehr("a", "FF Musterstadt", null, Doc("a.pdf"), Doc("b.pdf")));

        Assert.Equal(2, vm.Documents.Count);
    }

    [Fact]
    public void The_module_reads_dates_through_the_services_clock()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        _shelf.Put(Wehr("a", "FF Musterstadt"));
        var services = new HelperServices(new UtcTime(zone), new ManualTicker(), DeviceOnlySettings: _settings, Documents: _shelf, DocumentViewer: _viewer);

        var vm = Assert.IsType<DokumenteViewModel>(new DokumenteModule().CreateViewModel(services));

        Assert.Equal("Stand: 03.12.2026 16:20", vm.StandText);
    }

    private static ShelfWehr NamedOn(string id, string name, string host, params SharedDocument[] docs) =>
        new(id, new ShareIndex($"https://{host}/s/{id.ToUpperInvariant()}AAAAAAAAAAAAAA", name, new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), docs));

    [Fact]
    public void Two_wehren_with_the_same_name_are_told_apart_everywhere()
    {
        _shelf.Put(NamedOn("a", "Einsatzunterlagen", "a.example", Doc("Ordner/X.pdf")));
        _shelf.Put(NamedOn("b", "Einsatzunterlagen", "b.example", Doc("Plan.pdf")));
        var vm = Create();

        Assert.Equal(["Einsatzunterlagen · a.example", "Einsatzunterlagen · b.example"], vm.Wehren.Select(w => w.Name));
        Assert.Equal(["Einsatzunterlagen · a.example", "Einsatzunterlagen · b.example"], vm.Sources.Select(s => s.Name));
        Assert.StartsWith("Einsatzunterlagen · b.example vom Telefon löschen?", vm.Sources[1].ConfirmText, StringComparison.Ordinal);

        vm.OpenWehrCommand.Execute(vm.Wehren[0]);
        vm.OpenFolderCommand.Execute(vm.Folders[0]);

        Assert.Equal("Einsatzunterlagen · a.example", vm.UpText);
    }

    [Fact]
    public async Task Adding_a_wehr_whose_name_is_taken_says_the_shown_name()
    {
        _shelf.Put(NamedOn("a", "Einsatzunterlagen", "a.example"));
        _shelf.NextAdd = (link, _, _) =>
        {
            _shelf.Put(new ShelfWehr("b", new ShareIndex(link.Text, "Einsatzunterlagen", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), [])));
            return Task.FromResult(new SyncReport(0, 0, []));
        };
        var vm = Create();
        vm.LinkInput = "https://a.example/s/BBBBBBBBBBBBBBB";

        await vm.AddWehrCommand.ExecuteAsync(null);

        Assert.Equal("Einsatzunterlagen · a.example (2) hinzugefügt.", vm.Status);
    }

    [Fact]
    public void At_five_wehren_no_further_one_can_be_added()
    {
        for (var i = 1; i <= 4; i++)
        {
            _shelf.Put(Wehr("w" + i, "FF " + i));
        }

        var vm = Create();
        Assert.True(vm.CanAddMore);

        _shelf.Put(Wehr("w5", "FF 5"));

        Assert.False(vm.CanAddMore);
        Assert.Equal("Höchstens 5 Wehren. Zum Wechseln eine entfernen.", DokumenteViewModel.CapText);
    }

    [Fact]
    public void An_unexpected_remove_failure_shows_the_shelfs_disk_message()
    {
        _shelf.RemoveFailure = new InvalidOperationException("boom");
        var vm = WithShare(Doc("a.pdf"));

        vm.ConfirmRemoveCommand.Execute(vm.Sources[0]);

        Assert.Equal(ShareLibrary.DiskError, vm.Status);
    }

    private sealed class UtcTime(TimeZoneInfo? zone = null) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zone ?? TimeZoneInfo.Utc;
    }

    [Fact]
    public async Task Scanned_link_adds_a_wehr_like_a_typed_one()
    {
        var scanner = new FakeQrScanner { Result = "  " + LinkA + " " };
        var vm = CreateScanning(scanner);
        vm.LinkInput = "halb getippt";

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Single(_shelf.Added);
        Assert.Equal("cloud.example.de hinzugefügt.", vm.Status);
        Assert.False(vm.IsError);
        Assert.True(vm.IsDokumenteSelected);
        Assert.Null(vm.LinkInput);
    }

    [Fact]
    public async Task Backing_out_of_the_scanner_changes_nothing()
    {
        var vm = CreateScanning(new FakeQrScanner { Result = null });
        vm.LinkInput = "halb getippt";

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Empty(_shelf.Added);
        Assert.Null(vm.Status);
        Assert.Equal("halb getippt", vm.LinkInput);
        Assert.True(vm.CanScan);
    }

    [Fact]
    public async Task Scanned_text_that_is_no_share_link_is_an_error()
    {
        var vm = CreateScanning(new FakeQrScanner { Result = "http://example.de/nope" });

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Kein Dokumenten-Link einer Wehr.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Empty(_shelf.Added);
    }

    [Fact]
    public async Task Scanning_a_wehr_already_there_shows_the_shelf_message()
    {
        _shelf.NextAdd = (_, _, _) => throw new ShareException("Diese Wehr ist schon auf dem Telefon.");
        var vm = CreateScanning(new FakeQrScanner { Result = LinkA });

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Diese Wehr ist schon auf dem Telefon.", vm.Status);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task Unavailable_scanner_hides_the_button_and_says_why()
    {
        const string why = "Der QR-Scanner kann die Kamera nicht öffnen. Den Link bitte von Hand eintragen.";
        var vm = CreateScanning(new FakeQrScanner { Failure = new QrScannerUnavailableException(why) });
        Assert.True(vm.CanScan);
        Assert.False(vm.ShowScanUnavailable);

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.False(vm.CanScan);
        Assert.True(vm.ShowScanUnavailable);
        Assert.Equal(why, vm.ScanUnavailableText);
        Assert.NotEqual(why, vm.Status);
        Assert.Contains(why, _reader.Said);
        vm.LinkInput = LinkA;
        await vm.AddWehrCommand.ExecuteAsync(null);
        Assert.Single(_shelf.Added);
    }

    [Fact]
    public async Task Refused_camera_permission_says_so_and_keeps_the_field()
    {
        const string refused = "Ohne Kamera-Freigabe kein Scannen. Den Link bitte von Hand eintragen.";
        var vm = CreateScanning(new FakeQrScanner { Failure = new QrScannerUnavailableException(refused, canRetry: true) });
        vm.LinkInput = "halb getippt";

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal(refused, vm.Status);
        Assert.True(vm.IsError);
        Assert.Contains(refused, _reader.Said);
        Assert.Equal("halb getippt", vm.LinkInput);
        Assert.Empty(_shelf.Added);
    }

    [Fact]
    public async Task Scanning_is_offered_again_after_a_refusal()
    {
        var scanner = new FakeQrScanner { Failure = new QrScannerUnavailableException("Ohne Kamera-Freigabe kein Scannen. Den Link bitte von Hand eintragen.", canRetry: true) };
        var vm = CreateScanning(scanner);

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.True(vm.CanScan);
        Assert.False(vm.ShowScanUnavailable);
        Assert.True(vm.ScanCommand.CanExecute(null));

        scanner.Failure = null;
        scanner.Result = LinkA;
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Single(_shelf.Added);
        Assert.False(vm.IsError);
    }

    [Fact]
    public async Task A_camera_that_could_not_open_this_time_keeps_the_scanner_offered()
    {
        const string why = "Der QR-Scanner kann die Kamera nicht öffnen. Den Link bitte von Hand eintragen.";
        var vm = CreateScanning(new FakeQrScanner { Failure = new QrScannerUnavailableException(why, canRetry: true) });

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.True(vm.CanScan);
        Assert.False(vm.ShowScanUnavailable);
        Assert.True(vm.ScanCommand.CanExecute(null));
        Assert.Equal(why, vm.Status);
        Assert.True(vm.IsError);
        Assert.Contains(why, _reader.Said);
    }

    [Fact]
    public async Task The_same_scan_failure_twice_is_announced_twice()
    {
        const string why = "Der QR-Scanner kann die Kamera nicht öffnen. Den Link bitte von Hand eintragen.";
        var vm = CreateScanning(new FakeQrScanner { Failure = new QrScannerUnavailableException(why, canRetry: true) });

        await vm.ScanCommand.ExecuteAsync(null);
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal(2, _reader.Said.Count(s => s == why));
        Assert.Equal(why, vm.Status);
    }

    [Fact]
    public async Task Two_different_scan_failures_are_each_announced_once()
    {
        const string why = "Der QR-Scanner kann die Kamera nicht öffnen. Den Link bitte von Hand eintragen.";
        var scanner = new FakeQrScanner { Failure = new QrScannerUnavailableException(why, canRetry: true) };
        var vm = CreateScanning(scanner);

        await vm.ScanCommand.ExecuteAsync(null);
        scanner.Failure = new InvalidOperationException("kaputt");
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal([why, "QR-Code konnte nicht gelesen werden."], _reader.Said);
    }

    [Fact]
    public async Task An_unreadable_code_twice_is_announced_twice()
    {
        var vm = CreateScanning(new FakeQrScanner { Failure = new InvalidOperationException("kaputt") });

        await vm.ScanCommand.ExecuteAsync(null);
        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal(2, _reader.Said.Count(s => s == "QR-Code konnte nicht gelesen werden."));
    }

    [Fact]
    public async Task While_the_scanner_is_open_nothing_else_can_start_and_afterwards_everything_can()
    {
        _shelf.Put(Wehr("a", "FF Musterstadt", null, Doc("Plan.pdf")));
        var scanner = new FakeQrScanner { Open = new TaskCompletionSource<string?>() };
        var vm = CreateScanning(scanner);
        var changed = new List<string>();
        vm.ScanCommand.CanExecuteChanged += (_, _) => changed.Add("scan");
        vm.SyncCommand.CanExecuteChanged += (_, _) => changed.Add("sync");
        vm.AddWehrCommand.CanExecuteChanged += (_, _) => changed.Add("add");

        var scan = vm.ScanCommand.ExecuteAsync(null);

        Assert.Contains("sync", changed);
        Assert.Contains("add", changed);
        Assert.Contains("scan", changed);
        Assert.False(vm.SyncCommand.CanExecute(null));
        Assert.False(vm.AddWehrCommand.CanExecute(null));

        changed.Clear();
        scanner.Open.SetResult(null);
        await scan;

        Assert.Contains("sync", changed);
        Assert.Contains("add", changed);
        Assert.Contains("scan", changed);
        Assert.True(vm.SyncCommand.CanExecute(null));
        Assert.True(vm.AddWehrCommand.CanExecute(null));
        Assert.True(vm.ScanCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_unavailable_scanner_tells_the_view_about_the_button_the_hint_and_its_text()
    {
        const string why = "Der QR-Scanner kann die Kamera nicht öffnen. Den Link bitte von Hand eintragen.";
        var vm = CreateScanning(new FakeQrScanner { Failure = new QrScannerUnavailableException(why) });
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Contains(nameof(DokumenteViewModel.CanScan), changed);
        Assert.Contains(nameof(DokumenteViewModel.ShowScanUnavailable), changed);
        Assert.Contains(nameof(DokumenteViewModel.ScanUnavailableText), changed);
        Assert.Contains(why, _reader.SaidAtOnce);
    }

    [Fact]
    public void The_fifth_wehr_takes_the_scan_button_away_and_tells_the_view()
    {
        for (var i = 1; i <= 4; i++)
        {
            _shelf.Put(Wehr("w" + i, "FF Wehr " + i));
        }

        var vm = CreateScanning(new FakeQrScanner());
        Assert.True(vm.CanScan);
        Assert.True(vm.ScanCommand.CanExecute(null));
        var changed = new List<string?>();
        var commandChanged = 0;
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        vm.ScanCommand.CanExecuteChanged += (_, _) => commandChanged++;

        _shelf.Put(Wehr("w5", "FF Wehr 5"));

        Assert.False(vm.CanScan);
        Assert.False(vm.ScanCommand.CanExecute(null));
        Assert.Contains(nameof(DokumenteViewModel.CanScan), changed);
        Assert.Contains(nameof(DokumenteViewModel.ShowScanUnavailable), changed);
        Assert.True(commandChanged > 0);
    }

    [Fact]
    public async Task Failing_scanner_is_an_error_not_a_crash()
    {
        var vm = CreateScanning(new FakeQrScanner { Failure = new InvalidOperationException("boom") });

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal("QR-Code konnte nicht gelesen werden.", vm.Status);
        Assert.True(vm.IsError);
        Assert.True(vm.CanScan);
        Assert.Contains("QR-Code konnte nicht gelesen werden.", _reader.Said);
    }

    [Fact]
    public void Without_a_scanner_nothing_is_offered()
    {
        var vm = Create();

        Assert.False(vm.CanScan);
        Assert.False(vm.ShowScanUnavailable);
        Assert.False(vm.ScanCommand.CanExecute(null));
    }

    [Fact]
    public void At_five_wehren_scanning_is_not_offered()
    {
        for (var i = 1; i <= 5; i++)
        {
            _shelf.Put(Wehr("w" + i, "FF " + i));
        }

        var vm = CreateScanning(new FakeQrScanner { Result = LinkB });

        Assert.False(vm.CanScan);
        Assert.False(vm.ScanCommand.CanExecute(null));
    }

    [Fact]
    public async Task Scanning_is_disabled_while_an_update_runs()
    {
        _shelf.Put(Wehr("w1", "FF 1"));
        var vm = CreateScanning(new FakeQrScanner { Result = LinkB });
        var gate = new TaskCompletionSource<ShelfSyncReport>();
        _shelf.NextSyncAll = (_, _) => gate.Task;

        var run = vm.SyncCommand.ExecuteAsync(null);
        Assert.False(vm.ScanCommand.CanExecute(null));
        gate.SetResult(new ShelfSyncReport(0, 0, [], []));
        await run;
        Assert.True(vm.ScanCommand.CanExecute(null));
    }

    [Fact]
    public async Task Update_cannot_start_while_scanning()
    {
        _shelf.Put(Wehr("w1", "FF 1"));
        var scanner = new GatedScanner();
        var vm = new DokumenteViewModel(_shelf, _viewer, _settings, _reader, new UtcTime(), scanner);

        var scan = vm.ScanCommand.ExecuteAsync(null);
        Assert.False(vm.SyncCommand.CanExecute(null));
        Assert.False(vm.AddWehrCommand.CanExecute(null));
        Assert.False(vm.ScanCommand.CanExecute(null));

        scanner.Complete(null);
        await scan;
        Assert.True(vm.SyncCommand.CanExecute(null));
        Assert.True(vm.AddWehrCommand.CanExecute(null));
    }

    [Fact]
    public async Task Scanned_text_over_the_link_cap_is_no_share_link()
    {
        var vm = CreateScanning(new FakeQrScanner { Result = LinkA + "?path=" + new string('a', NextcloudShareLink.MaxLinkLength) });

        await vm.ScanCommand.ExecuteAsync(null);

        Assert.Equal("Kein Dokumenten-Link einer Wehr.", vm.Status);
        Assert.Empty(_shelf.Added);
    }

    private sealed class GatedScanner : IQrScanner
    {
        private readonly TaskCompletionSource<string?> _gate = new();

        public Task<string?> ScanAsync(CancellationToken cancellationToken = default) => _gate.Task;

        public void Complete(string? text) => _gate.SetResult(text);
    }
}
