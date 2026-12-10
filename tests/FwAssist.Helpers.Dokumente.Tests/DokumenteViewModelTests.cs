using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.Testing;

namespace FwAssist.Helpers.Dokumente.Tests;

public class DokumenteViewModelTests
{
    private const string LinkA = "https://cloud.example.de/s/AAAAAAAAAAAAAAA";
    private const string LinkB = "https://cloud.example.de/s/BBBBBBBBBBBBBBB";

    private readonly FakeShareLibrary _library = new();
    private readonly FakeDocumentViewer _viewer = new();
    private readonly InMemoryHelperSettings _settings = new();
    private readonly FakeScreenReader _reader = new();

    private DokumenteViewModel Create() => new(_library, _viewer, _settings, _reader, new UtcTime());

    private static SharedDocument Doc(string path, long size = 1000, DateTimeOffset? modified = null) =>
        new(path, path[(path.LastIndexOf('/') + 1)..], size, modified ?? new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero), "etag", "h" + path.GetHashCode(StringComparison.Ordinal));

    private static ShareIndex Index(params SharedDocument[] docs) =>
        new(LinkA, "cloud.example.de", new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.Zero), docs);

    private DokumenteViewModel WithShare(params SharedDocument[] docs)
    {
        _settings.Set("dokumente.link", LinkA);
        _library.Current = Index(docs);
        return Create();
    }

    [Fact]
    public void Without_a_share_the_quelle_tab_is_selected_and_has_no_host()
    {
        var vm = new DokumenteViewModel(_library, _viewer, _settings, null, new FakeTimeProvider());

        Assert.True(vm.IsQuelleSelected);
        Assert.False(vm.IsDokumenteSelected);
        Assert.False(vm.HasShare);
        Assert.Null(vm.Host);
        Assert.Null(vm.StandText);
        Assert.Empty(vm.Documents);
    }

    [Fact]
    public async Task Invalid_link_says_so_and_stores_nothing()
    {
        var vm = Create();
        vm.LinkInput = "http://example.de/nope";

        await vm.ApplyLinkCommand.ExecuteAsync(null);

        Assert.Equal("Kein Dokumenten-Link einer Wehr.", vm.Status);
        Assert.True(vm.IsError);
        Assert.True(vm.HasError);
        Assert.False(vm.HasNotice);
        Assert.Null(_settings.Get("dokumente.link"));
        Assert.Empty(_library.Synced);
        Assert.Contains("Kein Dokumenten-Link einer Wehr.", _reader.Said);
    }

    [Fact]
    public async Task Valid_link_is_stored_and_synced()
    {
        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(2, 0, []));
        var vm = Create();
        vm.LinkInput = "  " + LinkA + " ";

        await vm.ApplyLinkCommand.ExecuteAsync(null);

        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
        Assert.Equal(LinkA, Assert.Single(_library.Synced).Text);
        Assert.True(vm.IsDokumenteSelected);
        Assert.Equal("Dokumente", _settings.Get("dokumente.seite"));
        Assert.Equal("2 Dateien geladen.", vm.Status);
        Assert.False(vm.IsError);
        Assert.True(vm.HasNotice);
        Assert.True(vm.HasShare);
        Assert.Equal("cloud.example.de", vm.Host);
        Assert.False(vm.IsSyncing);
        Assert.Null(vm.LinkInput);
    }

    [Fact]
    public async Task Status_counts_one_file_nothing_and_removals()
    {
        var vm = WithShare();
        vm.LinkInput = LinkA;

        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(1, 0, []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("1 Datei geladen.", vm.Status);

        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(0, 0, []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("Alles aktuell.", vm.Status);

        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(0, 3, []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("3 Dateien entfernt.", vm.Status);

        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(0, 1, []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("1 Datei entfernt.", vm.Status);

        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(2, 1, []));
        await vm.SyncCommand.ExecuteAsync(null);
        Assert.Equal("2 Dateien geladen, 1 entfernt.", vm.Status);
    }

    [Fact]
    public async Task Different_link_asks_before_replacing()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        vm.LinkInput = LinkB;

        await vm.ApplyLinkCommand.ExecuteAsync(null);

        Assert.True(vm.ConfirmingReplace);
        Assert.Empty(_library.Synced);
        Assert.Equal(LinkA, _settings.Get("dokumente.link"));

        await vm.ConfirmReplaceCommand.ExecuteAsync(null);

        Assert.False(vm.ConfirmingReplace);
        Assert.Equal(LinkB, Assert.Single(_library.Synced).Text);
        Assert.Equal(LinkB, _settings.Get("dokumente.link"));
    }

    [Fact]
    public async Task Cancelling_the_replacement_keeps_the_old_share()
    {
        var vm = WithShare();
        vm.LinkInput = LinkB;
        await vm.ApplyLinkCommand.ExecuteAsync(null);

        vm.CancelReplaceCommand.Execute(null);
        await vm.ConfirmReplaceCommand.ExecuteAsync(null);

        Assert.False(vm.ConfirmingReplace);
        Assert.Empty(_library.Synced);
        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
    }

    [Fact]
    public async Task Failed_replacement_keeps_the_old_share()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _library.NextSync = (_, _, _) => throw new ShareException("Keine Verbindung.");
        vm.LinkInput = LinkB;
        await vm.ApplyLinkCommand.ExecuteAsync(null);

        await vm.ConfirmReplaceCommand.ExecuteAsync(null);

        Assert.Equal("Keine Verbindung.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
        Assert.Equal("cloud.example.de", vm.Host);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public async Task Cancelled_replacement_keeps_the_old_share()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _library.NextSync = (_, _, _) => throw new OperationCanceledException();
        vm.LinkInput = LinkB;
        await vm.ApplyLinkCommand.ExecuteAsync(null);

        await vm.ConfirmReplaceCommand.ExecuteAsync(null);

        Assert.Equal("Abgleich abgebrochen.", vm.Status);
        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public async Task Failed_first_link_stays_stored_for_a_retry()
    {
        _library.NextSync = (_, _, _) => throw new ShareException("Keine Verbindung.");
        var vm = Create();
        vm.LinkInput = LinkA;

        await vm.ApplyLinkCommand.ExecuteAsync(null);

        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
        Assert.True(vm.HasShare);
        Assert.True(vm.SyncCommand.CanExecute(null));
    }

    [Fact]
    public void Stored_link_that_disagrees_with_the_index_yields_to_the_index()
    {
        _settings.Set("dokumente.link", LinkB);
        _library.Current = Index(Doc("a.pdf"));

        var vm = Create();

        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
        Assert.Equal("cloud.example.de", vm.Host);
        Assert.True(vm.HasShare);
    }

    [Fact]
    public async Task Removing_the_share_drops_a_pending_replacement()
    {
        var vm = WithShare();
        vm.LinkInput = LinkB;
        await vm.ApplyLinkCommand.ExecuteAsync(null);
        vm.RemoveCommand.Execute(null);

        vm.ConfirmRemoveCommand.Execute(null);

        Assert.False(vm.ConfirmingReplace);
        await vm.ConfirmReplaceCommand.ExecuteAsync(null);
        Assert.Empty(_library.Synced);
    }

    [Fact]
    public async Task Same_link_again_only_updates()
    {
        var vm = WithShare();
        vm.LinkInput = LinkA;

        await vm.ApplyLinkCommand.ExecuteAsync(null);

        Assert.False(vm.ConfirmingReplace);
        Assert.Equal(LinkA, Assert.Single(_library.Synced).Text);
    }

    [Fact]
    public void Top_level_lists_root_files_and_topics()
    {
        var vm = WithShare(
            Doc("Hinweis.pdf"),
            Doc("Atemschutz/Plan.pdf"),
            Doc("Atemschutz/Alt/X.pdf"),
            Doc("Gefahrstoffe/Y.pdf"));

        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
        Assert.Equal(["Atemschutz", "Gefahrstoffe"], vm.Folders.Select(f => f.Name));
        Assert.Equal(["2 Dateien", "1 Datei"], vm.Folders.Select(f => f.Detail));
        Assert.Equal(["Atemschutz", "Gefahrstoffe"], vm.Folders.Select(f => f.Path));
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

        _library.Current = Index(Doc("Hinweis.pdf"));
        _library.RaiseChanged();

        Assert.Equal(string.Empty, vm.CurrentFolder);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
    }

    [Fact]
    public void Opening_a_document_hands_its_local_path_to_the_viewer()
    {
        var doc = Doc("Hinweis.pdf");
        var vm = WithShare(doc);
        vm.LinkInput = null;

        vm.OpenDocumentCommand.Execute(vm.Documents[0]);

        var (path, name) = Assert.Single(_viewer.Opened);
        Assert.Equal(_library.PathOf(doc), path);
        Assert.Equal("Hinweis.pdf", name);
        Assert.Null(vm.Status);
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
    public async Task Sync_error_keeps_the_document_list()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _library.NextSync = (_, _, _) => throw new ShareException("Keine Verbindung.");

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("Keine Verbindung.", vm.Status);
        Assert.True(vm.IsError);
        Assert.Equal(["Hinweis.pdf"], vm.Documents.Select(d => d.Name));
        Assert.False(vm.IsSyncing);
        Assert.True(vm.IsQuelleSelected || vm.IsDokumenteSelected);
    }

    [Fact]
    public async Task Skipped_files_are_named()
    {
        var vm = WithShare();
        _library.NextSync = (_, _, _) => Task.FromResult(new SyncReport(1, 0, ["Atemschutz/Video.mp4", "Gross.zip"]));

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("1 Datei geladen. Übersprungen: Video.mp4, Gross.zip.", vm.Status);
        Assert.False(vm.IsError);
    }

    [Fact]
    public async Task Cancelling_a_sync_says_so_and_keeps_the_copy()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _library.NextSync = async (_, _, token) =>
        {
            vm.CancelSyncCommand.Execute(null);
            await Task.Delay(Timeout.Infinite, token);
            return new SyncReport(0, 0, []);
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal("Abgleich abgebrochen.", vm.Status);
        Assert.False(vm.IsError);
        Assert.False(vm.IsSyncing);
        Assert.Single(vm.Documents);
    }

    [Fact]
    public async Task Progress_is_shown_while_syncing_and_cleared_after()
    {
        var vm = WithShare();
        double seen = -1;
        string? seenText = null;
        bool syncing = false;
        _library.NextSync = (_, progress, _) =>
        {
            progress?.Report(new SyncProgress(12, 40));
            seen = vm.Progress;
            seenText = vm.ProgressText;
            syncing = vm.IsSyncing;
            return Task.FromResult(new SyncReport(40, 0, []));
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal(0.3, seen, 5);
        Assert.Equal("12 / 40 Dateien", seenText);
        Assert.True(syncing);
        Assert.Null(vm.ProgressText);
        Assert.False(vm.IsSyncing);
    }

    [Fact]
    public async Task Progress_without_a_total_stays_empty()
    {
        var vm = WithShare();
        double seen = -1;
        _library.NextSync = (_, progress, _) =>
        {
            progress?.Report(new SyncProgress(0, 0));
            seen = vm.Progress;
            return Task.FromResult(new SyncReport(0, 0, []));
        };

        await vm.SyncCommand.ExecuteAsync(null);

        Assert.Equal(0, seen, 5);
    }

    [Fact]
    public async Task A_second_sync_does_not_start_while_one_runs()
    {
        var vm = WithShare();
        var gate = new TaskCompletionSource<SyncReport>();
        _library.NextSync = (_, _, _) => gate.Task;

        var first = vm.SyncCommand.ExecuteAsync(null);
        Assert.True(vm.IsSyncing);
        Assert.False(vm.SyncCommand.CanExecute(null));
        Assert.False(vm.ApplyLinkCommand.CanExecute(null));
        Assert.False(vm.RemoveCommand.CanExecute(null));
        vm.LinkInput = LinkA;
        await vm.ApplyLinkCommand.ExecuteAsync(null);
        Assert.Single(_library.Synced);

        gate.SetResult(new SyncReport(0, 0, []));
        await first;
        Assert.True(vm.SyncCommand.CanExecute(null));
        Assert.True(vm.RemoveCommand.CanExecute(null));
    }

    [Fact]
    public void Remove_asks_first_then_clears_link_and_library()
    {
        var vm = WithShare(Doc("Atemschutz/Plan.pdf"));
        vm.OpenFolderCommand.Execute(vm.Folders[0]);
        vm.LinkInput = LinkA;

        Assert.False(vm.ConfirmRemoveCommand.CanExecute(null));
        vm.RemoveCommand.Execute(null);
        Assert.True(vm.ConfirmingRemove);
        Assert.Equal(0, _library.Removed);

        vm.CancelRemoveCommand.Execute(null);
        Assert.False(vm.ConfirmingRemove);
        vm.RemoveCommand.Execute(null);
        vm.ConfirmRemoveCommand.Execute(null);

        Assert.False(vm.ConfirmingRemove);
        Assert.Equal(1, _library.Removed);
        Assert.True(string.IsNullOrEmpty(_settings.Get("dokumente.link")));
        Assert.False(vm.HasShare);
        Assert.Null(vm.Host);
        Assert.Null(vm.LinkInput);
        Assert.Equal(string.Empty, vm.CurrentFolder);
        Assert.True(vm.IsQuelleSelected);
        Assert.Empty(vm.Documents);
        Assert.Empty(vm.Folders);
        Assert.Null(vm.StandText);
        Assert.Null(vm.Status);
        Assert.False(vm.RemoveCommand.CanExecute(null));
        Assert.False(Create().HasShare);
    }

    [Fact]
    public void Remove_is_not_offered_without_a_share()
    {
        Assert.False(Create().RemoveCommand.CanExecute(null));
    }

    [Fact]
    public void Stand_shows_the_last_sync_in_german_format()
    {
        var vm = WithShare(Doc("a.pdf"));

        Assert.Equal("Stand: 03.12.2026 14:20", vm.StandText);
    }

    [Fact]
    public void Stand_and_dates_are_in_local_time()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        _settings.Set("dokumente.link", LinkA);
        _library.Current = Index(Doc("a.pdf", modified: new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero)));
        var vm = new DokumenteViewModel(_library, _viewer, _settings, null, new UtcTime(zone));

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

        Assert.Equal("2,0 MB", vm.SizeText);
        Assert.Equal("0 KB", new DokumenteViewModel(new FakeShareLibrary(), _viewer, _settings, null, new UtcTime()).SizeText);
    }

    [Fact]
    public void Just_below_a_megabyte_is_still_kilobytes()
    {
        var vm = WithShare(Doc("a.pdf", (1024 * 1024) - 1), Doc("b.pdf", 1024 * 1024));

        Assert.Equal("1.024 KB", vm.Documents[0].Detail.Split(' ')[0] + " KB");
        Assert.StartsWith("1,0 MB", vm.Documents[1].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Folder_and_document_state_survives_a_new_view_model()
    {
        _settings.Set("dokumente.link", LinkA);
        _settings.Set("dokumente.seite", "Quelle");
        _library.Current = Index(Doc("Hinweis.pdf"), Doc("Atemschutz/Plan.pdf"));

        var vm = Create();

        Assert.True(vm.HasShare);
        Assert.Equal("cloud.example.de", vm.Host);
        Assert.True(vm.IsQuelleSelected);
        Assert.Single(vm.Documents);
        Assert.Single(vm.Folders);
    }

    [Fact]
    public void The_tab_is_stored_and_a_share_opens_on_the_documents_by_default()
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
    public void A_stored_tab_that_is_no_tab_is_ignored_and_a_garbage_link_is_no_share()
    {
        _settings.Set("dokumente.link", LinkA);
        _settings.Set("dokumente.seite", "17");
        Assert.True(Create().IsDokumenteSelected);

        _settings.Set("dokumente.link", "not a link");
        Assert.False(Create().HasShare);
    }

    [Fact]
    public void Changes_of_the_library_rebuild_the_rows()
    {
        var vm = WithShare(Doc("a.pdf"));

        _library.Current = Index(Doc("a.pdf"), Doc("b.pdf"));
        _library.RaiseChanged();

        Assert.Equal(2, vm.Documents.Count);
    }

    [Fact]
    public async Task Same_share_under_another_link_text_only_updates()
    {
        const string sameShare = "https://cloud.example.de/index.php/s/AAAAAAAAAAAAAAA/";
        var vm = WithShare(Doc("Hinweis.pdf"));
        vm.LinkInput = sameShare;

        await vm.ApplyLinkCommand.ExecuteAsync(null);

        Assert.False(vm.ConfirmingReplace);
        Assert.Equal(sameShare, Assert.Single(_library.Synced).Text);
        Assert.Equal(sameShare, _settings.Get("dokumente.link"));
        Assert.False(vm.IsError);
    }

    [Fact]
    public void Failed_remove_says_so_and_keeps_the_link()
    {
        var vm = WithShare(Doc("Hinweis.pdf"));
        _library.RemoveFailure = new ShareException("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.");
        vm.RemoveCommand.Execute(null);

        vm.ConfirmRemoveCommand.Execute(null);

        Assert.Equal("Die Dokumente konnten nicht auf dem Telefon gespeichert werden.", vm.Status);
        Assert.True(vm.IsError);
        Assert.True(vm.HasShare);
        Assert.Equal(LinkA, _settings.Get("dokumente.link"));
        Assert.False(vm.ConfirmingRemove);
    }

    [Fact]
    public void The_module_reads_dates_through_the_services_clock()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        _settings.Set("dokumente.link", LinkA);
        _library.Current = Index(Doc("a.pdf"));
        var services = new HelperServices(new UtcTime(zone), new ManualTicker(), DeviceOnlySettings: _settings, Documents: _library, DocumentViewer: _viewer);

        var vm = Assert.IsType<DokumenteViewModel>(new DokumenteModule().CreateViewModel(services));

        Assert.Equal("Stand: 03.12.2026 16:20", vm.StandText);
    }

    private sealed class UtcTime(TimeZoneInfo? zone = null) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zone ?? TimeZoneInfo.Utc;
    }
}
