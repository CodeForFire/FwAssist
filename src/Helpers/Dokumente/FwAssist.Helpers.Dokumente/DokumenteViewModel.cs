using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.AppLogic.Services.Wehrdaten;
using FwAssist.Core;

namespace FwAssist.Helpers.Dokumente;

/// <summary>
/// The documents of up to five Wehren, kept on the phone from Nextcloud shares and opened in the
/// phone's viewer. Two tabs: the documents by Wehr and folder, and the source, where a Wehr is added,
/// the copies are updated and a Wehr is removed. What the phone holds is the shelf's: no link is
/// stored here, only which tab was open.
/// </summary>
public sealed partial class DokumenteViewModel : ObservableObject
{
    private const string SeiteKey = DokumenteModule.HelperId + ".seite";
    private const long Megabyte = 1024 * 1024;
    private const int MaxSkippedNames = 3;

    private readonly IShareShelf _shelf;
    private readonly IDocumentViewer _viewer;
    private readonly IHelperSettings _settings;
    private readonly TimeProvider _time;
    private readonly IQrScanner? _qrScanner;
    private readonly IScreenReader? _screenReader;
    private readonly IWehrdaten? _wehrdaten;

    // Set once the scanner said it cannot run here; kept for the process, like the shelf's view model.
    private bool _scanUnavailable;
    private string _scanUnavailableText = string.Empty;

    // The scanner is showing; a second tap must not open another.
    private bool _isScanning;

    // The Wehr whose folders are shown while there are several; null at the list of Wehren, and
    // always null with a single Wehr, whose root is the top.
    private string? _openWehrId;

    // The Wehr whose ENTFERNEN waits for the second tap; one at a time.
    private string? _confirmingId;

    // The running update, so ABBRECHEN can stop it.
    private CancellationTokenSource? _syncCancel;

    public DokumenteViewModel(IShareShelf shelf, IDocumentViewer viewer, IHelperSettings settings, IScreenReader? screenReader, TimeProvider time, IQrScanner? qrScanner = null, IWehrdaten? wehrdaten = null)
    {
        ArgumentNullException.ThrowIfNull(shelf);
        ArgumentNullException.ThrowIfNull(viewer);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(time);
        _shelf = shelf;
        _viewer = viewer;
        _settings = settings;
        _time = time;
        _qrScanner = qrScanner;
        _screenReader = screenReader;
        _wehrdaten = wehrdaten;

        var open = Enum.TryParse<DokumenteSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite) ? seite : DokumenteSeite.Dokumente;
        _seite = shelf.Wehren.Count == 0 ? DokumenteSeite.Quelle : open;

        // How an update ended, or why it did not. The progress in between is not read out.
        screenReader.AnnounceChanges(this, nameof(Status), () => Status);
        shelf.Changed += (_, _) => Rebuild();
        Rebuild();
    }

    /// <summary>The files of <see cref="CurrentFolder"/>, by name.</summary>
    public ObservableCollection<DocumentRow> Documents { get; } = new();

    /// <summary>The folders directly below <see cref="CurrentFolder"/>, by name.</summary>
    public ObservableCollection<FolderRow> Folders { get; } = new();

    /// <summary>The Wehren to choose from; filled only at the top while there are two or more.</summary>
    public ObservableCollection<WehrRow> Wehren { get; } = new();

    /// <summary>One row per Wehr under QUELLE, by name.</summary>
    public ObservableCollection<WehrSourceRow> Sources { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDokumenteSelected))]
    [NotifyPropertyChangedFor(nameof(IsQuelleSelected))]
    private DokumenteSeite _seite;

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsDokumenteSelected
    {
        get => Seite == DokumenteSeite.Dokumente;
        set => Choose(value, DokumenteSeite.Dokumente);
    }

    public bool IsQuelleSelected
    {
        get => Seite == DokumenteSeite.Quelle;
        set => Choose(value, DokumenteSeite.Quelle);
    }

    /// <summary>At least one Wehr is on the phone.</summary>
    public bool HasWehr => _shelf.Wehren.Count > 0;

    /// <summary>DOKUMENTE lists the Wehren rather than a folder: there are two or more and none is open.</summary>
    public bool ShowsWehren => _shelf.Wehren.Count >= 2 && _openWehrId is null;

    /// <summary>Another Wehr fits: fewer than <see cref="ShareShelf.MaxWehren"/> are on the phone.</summary>
    public bool CanAddMore => _shelf.Wehren.Count < ShareShelf.MaxWehren;

    /// <summary>Shown instead of the link field once no further Wehr fits.</summary>
    public static string CapText { get; } = $"Höchstens {Formatting.Number(ShareShelf.MaxWehren)} Wehren. Zum Wechseln eine entfernen.";

    /// <summary>The label of the link field: the first Wehr is "deiner", every further one "einer weiteren".</summary>
    public string LinkLabel => HasWehr ? "LINK EINER WEITEREN WEHR" : "LINK DEINER WEHR";

    /// <summary>"Stand: 03.12.2026 14:20" of the oldest update of any Wehr, or null with none.</summary>
    public string? StandText => _shelf.Wehren.Count > 0
        ? StandOf(_shelf.Wehren.Min(w => w.Index.LastSync))
        : null;

    /// <summary>The folder shown, as a path from the Wehr's root; empty for the top.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoUp))]
    [NotifyPropertyChangedFor(nameof(UpText))]
    private string _currentFolder = string.Empty;

    /// <summary>There is a level above: a folder's parent, or the list of Wehren from a Wehr's root.</summary>
    public bool CanGoUp => CurrentFolder.Length > 0 || _openWehrId is not null;

    /// <summary>"Wehren" at a Wehr's root, "Übersicht" at the first folder level, else the folder above; the view draws the arrow.</summary>
    public string UpText
    {
        get
        {
            if (CurrentFolder.Length == 0)
            {
                return "Wehren";
            }

            var parent = ParentOf(CurrentFolder);
            if (parent.Length > 0)
            {
                return LastSegment(parent);
            }

            // With several Wehren the level above a first folder is its Wehr, not an overview.
            return _openWehrId is { } open && ShelfNames.Of(_shelf.Wehren).TryGetValue(open, out var name)
                ? name
                : "Übersicht";
        }
    }

    /// <summary>What the Quelle field holds.</summary>
    [ObservableProperty]
    private string? _linkInput;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddWehrCommand))]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmRemoveCommand))]
    private bool _isSyncing;

    /// <summary>0..1 while files download.</summary>
    [ObservableProperty]
    private double _progress;

    /// <summary>"FF Musterstadt: 12 / 40 Dateien" while files download.</summary>
    [ObservableProperty]
    private string? _progressText;

    /// <summary>What went wrong, or what just finished; German, shown on the screen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string? _status;

    /// <summary><see cref="Status"/> says what went wrong, not what just finished: not told by colour alone.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private bool _isError;

    public bool HasError => Status is not null && IsError;

    public bool HasNotice => Status is not null && !IsError;

    [RelayCommand]
    private void OpenWehr(WehrRow? row)
    {
        if (row is null)
        {
            return;
        }

        _openWehrId = row.Id;
        CurrentFolder = string.Empty;
        Rebuild();
    }

    [RelayCommand]
    private void OpenFolder(FolderRow? row)
    {
        if (row is null)
        {
            return;
        }

        CurrentFolder = row.Path;
        Rebuild();
    }

    [RelayCommand]
    private void GoUp()
    {
        if (CurrentFolder.Length > 0)
        {
            CurrentFolder = ParentOf(CurrentFolder);
        }
        else
        {
            _openWehrId = null;
        }

        Rebuild();
    }

    [RelayCommand]
    private void OpenDocument(DocumentRow? row)
    {
        if (row is null)
        {
            return;
        }

        string path;
        try
        {
            path = _shelf.PathOf(row.WehrId, row.Document);
        }
        catch (InvalidOperationException)
        {
            // The Wehr or the file left the phone since the row was listed; the rows are listed again.
            Say("Dieses Dokument ist nicht mehr auf dem Telefon.", isError: true);
            Rebuild();
            return;
        }

        // The sync never keeps another type, but an index from before that rule still may list one.
        if (!DocumentTypes.IsAllowed(row.Name))
        {
            Say("Nur PDF, Bild und Video werden geöffnet.", isError: true);
        }
        else if (_viewer.TryOpen(path, row.Name))
        {
            Say(null);
        }
        else
        {
            Say("Keine App zum Öffnen dieser Datei gefunden.", isError: true);
        }
    }

    private bool CanSync => !IsSyncing && !_isScanning && HasWehr;

    /// <summary>Updates every Wehr; one that fails keeps its copy and is named in the status.</summary>
    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task Sync() =>
        await Run(async (progress, token) =>
        {
            var report = await _shelf.SyncAllAsync(progress, token);
            var wehrdaten = string.Concat((report.WehrdatenFehler ?? []).Select(f => $"\n{f.Name}: {f.Message}"));
            return report.Failed.Count > 0
                ? (string.Join("\n", report.Failed.Select(f => $"{f.Name}: {f.Message}")) + Ignored(report.Ignored, "\n") + Skipped(report.Skipped, "\n") + wehrdaten, true)
                : (Describe(report) + wehrdaten, wehrdaten.Length > 0);
        });

    /// <summary>Stops the running update; the phone keeps the copy it had.</summary>
    [RelayCommand]
    private void CancelSync() => _syncCancel?.Cancel();

    private bool CanAdd => !IsSyncing && !_isScanning;

    /// <summary>A scanner was supplied, it has not said it cannot run here, and another Wehr fits.</summary>
    public bool CanScan => _qrScanner is not null && !_scanUnavailable && CanAddMore;

    /// <summary>A scanner was supplied but cannot run here: the hint takes the button's place.</summary>
    public bool ShowScanUnavailable => _qrScanner is not null && _scanUnavailable && CanAddMore;

    /// <summary>Why there is no scan button, and what to do instead: the scanner's own German message.</summary>
    public string ScanUnavailableText => _scanUnavailableText;

    private bool CanScanNow => CanScan && !IsSyncing && !_isScanning;

    /// <summary>Scans the Wehr's QR code and adds that Wehr exactly as HINZUFÜGEN does with a typed link.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "The last-resort catch surfaces as Status, shown on the screen and announced.")]
    [RelayCommand(CanExecute = nameof(CanScanNow))]
    private async Task Scan()
    {
        if (_qrScanner is not { } scanner)
        {
            return;
        }

        string? text;
        _isScanning = true;
        NotifyScanningChanged();
        try
        {
            text = await scanner.ScanAsync();
        }
        catch (OperationCanceledException)
        {
            text = null;
        }
        catch (QrScannerUnavailableException ex) when (ex.CanRetry)
        {
            // The member may change their mind, or the camera be free next time: the button stays, and
            // the message is a status.
            SayScanFailure(ex.Message);
            text = null;
        }
        catch (QrScannerUnavailableException ex)
        {
            _scanUnavailable = true;
            _scanUnavailableText = ex.Message;
            OnPropertyChanged(nameof(CanScan));
            OnPropertyChanged(nameof(ShowScanUnavailable));
            OnPropertyChanged(nameof(ScanUnavailableText));

            // The hint under the button shows the text; Status would repeat it on the same page, so the
            // screen reader is told directly.
            _screenReader?.Announce(ex.Message, atOnce: true);
            text = null;
        }
        catch (Exception)
        {
            // Whatever else the scanner throws, the command ends in a status, never in a crash.
            SayScanFailure("QR-Code konnte nicht gelesen werden.");
            text = null;
        }
        finally
        {
            _isScanning = false;
            NotifyScanningChanged();
        }

        if (text is not null)
        {
            await AddFrom(text);
        }
    }

    // An update or a typed add must not start while the scanner is open. ScanCommand needs no call
    // here: as an AsyncRelayCommand it already says so itself when it starts and when it ends.
    private void NotifyScanningChanged()
    {
        SyncCommand.NotifyCanExecuteChanged();
        AddWehrCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Takes the link from the field and adds that Wehr; the shelf refuses one already there and a sixth.</summary>
    [RelayCommand(CanExecute = nameof(CanAdd))]
    private Task AddWehr() => AddFrom(LinkInput);

    // The one way a Wehr is added, whether the link was typed or scanned.
    private async Task AddFrom(string? text)
    {
        // What the field holds as the add starts: typed or scanned, it is cleared afterwards unless
        // something was typed into it meanwhile.
        var field = LinkInput;
        if (!NextcloudShareLink.TryParse(text, out var link))
        {
            Say("Kein Dokumenten-Link einer Wehr.", isError: true);
            return;
        }

        await Run(async (progress, token) =>
        {
            var report = await _shelf.AddAsync(link, progress, token);
            var wehren = _shelf.Wehren;
            var added = wehren.FirstOrDefault(w => NextcloudShareLink.TryParse(w.Index.Link, out var held) && held.IsSameShare(link));
            var name = added is null ? link.Host : ShelfNames.Of(wehren)[added.Id];

            // The field stays editable during the add; a link typed meanwhile is kept.
            if (LinkInput == field)
            {
                LinkInput = null;
            }

            Seite = DokumenteSeite.Dokumente;
            var wehrdaten = string.Concat((report.WehrdatenFehler ?? []).Select(m => $"\n{m}"));
            return ($"{name} hinzugefügt.{Ignored(report.Ignored, " ")}{Skipped(report.Skipped, " ")}{wehrdaten}", wehrdaten.Length > 0);
        });
    }

    private bool CanChange => !IsSyncing;

    /// <summary>The first tap on ENTFERNEN: asks again, because the files must be fetched back with a network.</summary>
    [RelayCommand(CanExecute = nameof(CanChange))]
    private void Remove(WehrSourceRow? row)
    {
        if (row is not null)
        {
            Confirm(row.Id);
        }
    }

    /// <summary>The second tap: deletes that Wehr's copy. A failure is shown; the Wehr stays listed only if it was not yet unlisted.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "The last-resort catch surfaces as Status, shown on the screen and announced.")]
    [RelayCommand(CanExecute = nameof(CanChange))]
    private void ConfirmRemove(WehrSourceRow? row)
    {
        Confirm(null);
        if (row is null)
        {
            return;
        }

        // The shelf unlists the Wehr first, so a failed delete still leaves it gone from the lists.
        string? error = null;
        try
        {
            _shelf.Remove(row.Id);
        }
        catch (ShareException e)
        {
            error = e.Message;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Whatever else the shelf throws, the command ends in a status, never in a crash.
            error = ShareLibrary.DiskError;
        }

        if (!HasWehr)
        {
            Seite = DokumenteSeite.Quelle;
        }

        Say(error, isError: error is not null);
        Rebuild();
    }

    [RelayCommand]
    private void CancelRemove() => Confirm(null);

    partial void OnSeiteChanged(DokumenteSeite value) => _settings.Set(SeiteKey, value.ToString());

    partial void OnIsSyncingChanged(bool value)
    {
        if (value)
        {
            Confirm(null);
        }
    }

    private void Confirm(string? id)
    {
        _confirmingId = id;
        foreach (var row in Sources)
        {
            row.IsConfirming = id is not null && string.Equals(row.Id, id, StringComparison.Ordinal);
        }
    }

    private void Choose(bool value, DokumenteSeite seite)
    {
        if (value)
        {
            Seite = seite;
        }
    }

    // Runs one add or update: the bar, the cancel token and the three ways it can end.
    [SuppressMessage("Design", "CA1031", Justification = "The last-resort catch surfaces as Status, shown on the screen and announced.")]
    private async Task Run(Func<IProgress<ShelfProgress>, CancellationToken, Task<(string Text, bool IsError)>> work)
    {
        if (IsSyncing)
        {
            return;
        }

        using var cancel = new CancellationTokenSource();
        _syncCancel = cancel;
        IsSyncing = true;
        Progress = 0;
        ProgressText = null;
        Say(null);
        try
        {
            var (text, isError) = await work(new ShelfProgressReport(ReportProgress), cancel.Token);
            Say(text, isError);
        }
        catch (OperationCanceledException)
        {
            Say("Abgleich abgebrochen.");
        }
        catch (ShareException e)
        {
            Say(e.Message, isError: true);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Whatever else the shelf throws, the command ends in a status, never in a crash.
            Say(ShareLibrary.DiskError, isError: true);
        }
        finally
        {
            _syncCancel = null;
            IsSyncing = false;
            ProgressText = null;
            Rebuild();
        }
    }

    private void ReportProgress(ShelfProgress p)
    {
        Progress = p.Total > 0 ? Math.Clamp((double)p.Done / p.Total, 0, 1) : 0;
        ProgressText = $"{p.Name}: {Formatting.Number(p.Done)} / {Formatting.Number(p.Total)} Dateien";
    }

    private static string Describe(ShelfSyncReport report)
    {
        var text = "Alles aktuell.";
        if (report.Downloaded > 0 && report.Removed > 0)
        {
            text = $"{Files(report.Downloaded)} geladen, {Formatting.Number(report.Removed)} entfernt.";
        }
        else if (report.Downloaded > 0)
        {
            text = $"{Files(report.Downloaded)} geladen.";
        }
        else if (report.Removed > 0)
        {
            text = $"{Files(report.Removed)} entfernt.";
        }

        return text + Ignored(report.Ignored, " ") + Skipped(report.Skipped, " ");
    }

    // The files left out for their type after a separator, or nothing when there were none.
    private static string Ignored(int count, string separator) =>
        count > 0 ? $"{separator}{Files(count)} ausgelassen: nur PDF, Bild und Video." : string.Empty;

    // The skipped files after a separator, or nothing when none was skipped.
    private static string Skipped(IReadOnlyList<string> skipped, string separator) =>
        skipped.Count > 0 ? $"{separator}Übersprungen: {SkippedNames(skipped)}." : string.Empty;

    // A share may skip hundreds of files; three names say what kind, the count says how many.
    private static string SkippedNames(IReadOnlyList<string> skipped)
    {
        var names = string.Join(", ", skipped.Take(MaxSkippedNames).Select(LastSegment));
        return skipped.Count > MaxSkippedNames
            ? $"{names} und {Formatting.Number(skipped.Count - MaxSkippedNames)} weitere"
            : names;
    }

    private static string Files(int count) => count == 1 ? "1 Datei" : $"{Formatting.Number(count)} Dateien";

    // The kind before the text: whoever hears the text change must find the kind already right.
    // A scan that fails as the last one did leaves Status as it is, so AnnounceChanges stays silent:
    // the member tapped again and hears nothing. The repeat is said here instead.
    private void SayScanFailure(string text)
    {
        if (IsError && string.Equals(Status, text, StringComparison.Ordinal))
        {
            _screenReader?.Announce(text);
        }

        Say(text, isError: true);
    }

    private void Say(string? text, bool isError = false)
    {
        IsError = isError;
        Status = text;
    }

    private string StandOf(DateTimeOffset lastSync) =>
        $"Stand: {Formatting.Timestamp(TimeZoneInfo.ConvertTime(lastSync, _time.LocalTimeZone))}";

    // Lists what the shelf holds: the Wehren, or the folder shown of the open one. A Wehr that vanished
    // or a folder that vanished sends the list to the top.
    private void Rebuild()
    {
        var wehren = _shelf.Wehren;
        if (_openWehrId is { } open)
        {
            if (wehren.All(w => w.Id != open))
            {
                _openWehrId = null;
                CurrentFolder = string.Empty;
            }
            else if (wehren.Count < 2)
            {
                _openWehrId = null;
            }
        }

        var shown = _openWehrId is null
            ? (wehren.Count == 1 ? wehren[0] : null)
            : wehren.First(w => w.Id == _openWehrId);
        var documents = shown?.Index.Documents ?? [];
        if (shown is null || (CurrentFolder.Length > 0 && !documents.Any(d => IsBelow(d.Path, CurrentFolder))))
        {
            CurrentFolder = string.Empty;
        }

        var prefix = CurrentFolder.Length == 0 ? string.Empty : CurrentFolder + "/";
        var below = documents.Where(d => d.Path.StartsWith(prefix, StringComparison.Ordinal)).ToList();

        var files = below
            .Where(d => d.Path.IndexOf('/', prefix.Length) < 0)
            .OrderBy(d => d.Name, Formatting.NameOrder)
            .Select(d => new DocumentRow(shown?.Id ?? string.Empty, d, d.Name, DetailOf(d)))
            .ToList();
        var folders = below
            .Where(d => d.Path.IndexOf('/', prefix.Length) >= 0)
            .GroupBy(d => d.Path[prefix.Length..d.Path.IndexOf('/', prefix.Length)], StringComparer.Ordinal)
            .OrderBy(g => g.Key, Formatting.NameOrder)
            .Select(g => new FolderRow(prefix + g.Key, g.Key, Files(g.Count())))
            .ToList();

        Fill(Documents, files);
        Fill(Folders, folders);
        var names = ShelfNames.Of(wehren);
        Fill(Wehren, ShowsWehren ? wehren.Select(w => new WehrRow(w.Id, names[w.Id], Files(w.Index.Documents.Count))).ToList() : []);

        if (_confirmingId is not null && wehren.All(w => w.Id != _confirmingId))
        {
            _confirmingId = null;
        }

        Fill(Sources, wehren.Select(w => SourceOf(w, names[w.Id])).ToList());

        OnPropertyChanged(nameof(HasWehr));
        OnPropertyChanged(nameof(ShowsWehren));
        OnPropertyChanged(nameof(LinkLabel));
        OnPropertyChanged(nameof(CanAddMore));
        OnPropertyChanged(nameof(CanScan));
        OnPropertyChanged(nameof(ShowScanUnavailable));
        ScanCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(StandText));
        OnPropertyChanged(nameof(CanGoUp));
        OnPropertyChanged(nameof(UpText));
        SyncCommand.NotifyCanExecuteChanged();
    }

    private WehrSourceRow SourceOf(ShelfWehr wehr, string name) =>
        new(
            wehr.Id,
            name,
            NextcloudShareLink.TryParse(wehr.Index.Link, out var link) ? link.Host : string.Empty,
            SizeOf(wehr.Index.Documents.Sum(d => d.Size)),
            StandOf(wehr.Index.LastSync),
            _wehrdaten?.StatusOf(wehr.Id))
        {
            IsConfirming = string.Equals(wehr.Id, _confirmingId, StringComparison.Ordinal),
        };

    private static void Fill<T>(ObservableCollection<T> target, List<T> rows)
    {
        target.Clear();
        foreach (var row in rows)
        {
            target.Add(row);
        }
    }

    private string DetailOf(SharedDocument d) =>
        d.Modified == DateTimeOffset.MinValue
            ? SizeOf(d.Size)
            : $"{SizeOf(d.Size)} · {Formatting.Date(TimeZoneInfo.ConvertTime(d.Modified, _time.LocalTimeZone))}";

    // Below 1 MB in whole KB, else MB with one decimal.
    private static string SizeOf(long bytes) =>
        bytes < Megabyte
            ? $"{Formatting.Number((int)Math.Round(bytes / 1024.0))} KB"
            : $"{Formatting.Number(bytes / (decimal)Megabyte, 1)} MB";

    private static bool IsBelow(string path, string folder) => path.StartsWith(folder + "/", StringComparison.Ordinal);

    private static string ParentOf(string folder)
    {
        var slash = folder.LastIndexOf('/');
        return slash < 0 ? string.Empty : folder[..slash];
    }

    private static string LastSegment(string path) => path[(path.LastIndexOf('/') + 1)..];

    // Reports where it is called. Progress<T> would post each report once more, after the run may
    // have finished and reset the bar.
    private sealed class ShelfProgressReport(Action<ShelfProgress> report) : IProgress<ShelfProgress>
    {
        public void Report(ShelfProgress value) => report(value);
    }
}
