using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.Core;

namespace FwAssist.Helpers.Dokumente;

/// <summary>
/// The Wehr's documents, kept on the phone from a Nextcloud share and opened in the phone's viewer.
/// Two tabs: the documents by folder, and the source, where the share link is entered and the copy
/// is updated or removed. The link is the Wehr's own and sits in the device-only settings.
/// </summary>
public sealed partial class DokumenteViewModel : ObservableObject
{
    private const string LinkKey = DokumenteModule.HelperId + ".link";
    private const string SeiteKey = DokumenteModule.HelperId + ".seite";
    private const long Megabyte = 1024 * 1024;

    private readonly IShareLibrary _library;
    private readonly IDocumentViewer _viewer;
    private readonly IHelperSettings _settings;
    private readonly TimeProvider _time;

    // The share this phone follows; null until a valid link was entered.
    private NextcloudShareLink? _link;

    // The link entered while another share is kept, waiting for ConfirmReplace.
    private NextcloudShareLink? _replacement;

    // The running sync, so ABBRECHEN can stop it.
    private CancellationTokenSource? _syncCancel;

    public DokumenteViewModel(IShareLibrary library, IDocumentViewer viewer, IHelperSettings settings, IScreenReader? screenReader, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(viewer);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(time);
        _library = library;
        _viewer = viewer;
        _settings = settings;
        _time = time;

        // The stored text came from this class, but the file is the user's phone: parse it again.
        _link = NextcloudShareLink.TryParse(settings.Get(LinkKey), out var stored) ? stored : null;

        // The documents on the phone are the truth: a stored link that names another share yields to them.
        if (library.Current is { } held
            && !string.Equals(held.Link, _link?.Text, StringComparison.Ordinal)
            && NextcloudShareLink.TryParse(held.Link, out var heldLink))
        {
            _link = heldLink;
            settings.Set(LinkKey, heldLink.Text);
        }

        var open = Enum.TryParse<DokumenteSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite) ? seite : DokumenteSeite.Dokumente;
        _seite = _link is null ? DokumenteSeite.Quelle : open;

        // How a sync ended, or why it did not. The progress in between is not read out.
        screenReader.AnnounceChanges(this, nameof(Status), () => Status);
        library.Changed += (_, _) => Rebuild();
        Rebuild();
    }

    /// <summary>The files of <see cref="CurrentFolder"/>, by name.</summary>
    public ObservableCollection<DocumentRow> Documents { get; } = new();

    /// <summary>The folders directly below <see cref="CurrentFolder"/>, by name.</summary>
    public ObservableCollection<FolderRow> Folders { get; } = new();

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

    /// <summary>A valid share link is stored.</summary>
    public bool HasShare => _link is not null;

    /// <summary>The server's name; the link itself holds a secret and is never shown.</summary>
    public string? Host => _link?.Host;

    /// <summary>"Stand: 03.12.2026 14:20", or null before the first sync.</summary>
    public string? StandText => _library.Current is { } index
        ? $"Stand: {Formatting.Timestamp(TimeZoneInfo.ConvertTime(index.LastSync, _time.LocalTimeZone))}"
        : null;

    /// <summary>The size of everything kept on the phone.</summary>
    public string SizeText => SizeOf(_library.Current?.Documents.Sum(d => d.Size) ?? 0);

    /// <summary>The folder shown, as a path from the share root; empty for the top.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoUp))]
    [NotifyPropertyChangedFor(nameof(UpText))]
    private string _currentFolder = string.Empty;

    public bool CanGoUp => CurrentFolder.Length > 0;

    /// <summary>"Übersicht" at the first level, else the folder above; the view draws the arrow.</summary>
    public string UpText
    {
        get
        {
            var parent = ParentOf(CurrentFolder);
            return parent.Length == 0 ? "Übersicht" : LastSegment(parent);
        }
    }

    /// <summary>What the Quelle field holds.</summary>
    [ObservableProperty]
    private string? _linkInput;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApplyLinkCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmReplaceCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmRemoveCommand))]
    private bool _isSyncing;

    /// <summary>0..1 while a sync downloads.</summary>
    [ObservableProperty]
    private double _progress;

    /// <summary>"12 / 40 Dateien" while a sync downloads.</summary>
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

    /// <summary>A different link was entered; the copy of the old share goes only after a second tap.</summary>
    [ObservableProperty]
    private bool _confirmingReplace;

    /// <summary>ENTFERNEN was tapped; the copy goes only after a second tap.</summary>
    [ObservableProperty]
    private bool _confirmingRemove;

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
        CurrentFolder = ParentOf(CurrentFolder);
        Rebuild();
    }

    [RelayCommand]
    private void OpenDocument(DocumentRow? row)
    {
        if (row is null)
        {
            return;
        }

        if (_viewer.TryOpen(_library.PathOf(row.Document), row.Name))
        {
            Say(null);
        }
        else
        {
            Say("Keine App zum Öffnen dieser Datei gefunden.", isError: true);
        }
    }

    private bool CanSync => !IsSyncing && _link is not null;

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task Sync()
    {
        if (_link is { } link)
        {
            await RunSync(link);
        }
    }

    /// <summary>Stops the running sync; the phone keeps the copy it had.</summary>
    [RelayCommand]
    private void CancelSync() => _syncCancel?.Cancel();

    private bool CanApply => !IsSyncing;

    /// <summary>
    /// Takes the link from the field: it is checked, and a link other than the stored one asks first,
    /// because the copy of the old share is replaced.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyLink()
    {
        if (!NextcloudShareLink.TryParse(LinkInput, out var link))
        {
            Say("Kein Dokumenten-Link einer Wehr.", isError: true);
            return;
        }

        if (_link is not null && !_link.IsSameShare(link))
        {
            _replacement = link;
            ConfirmingReplace = true;
            return;
        }

        await RunSync(link);
    }

    private bool CanConfirmReplace => ConfirmingReplace && !IsSyncing;

    [RelayCommand(CanExecute = nameof(CanConfirmReplace))]
    private async Task ConfirmReplace()
    {
        var link = _replacement;
        CancelReplace();
        if (link is not null)
        {
            await RunSync(link);
        }
    }

    [RelayCommand]
    private void CancelReplace()
    {
        _replacement = null;
        ConfirmingReplace = false;
    }

    private bool CanRemove => !IsSyncing && HasShare;

    /// <summary>The first tap on ENTFERNEN: asks again, because the files must be fetched back with a network.</summary>
    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove() => ConfirmingRemove = true;

    private bool CanConfirmRemove => ConfirmingRemove && !IsSyncing;

    /// <summary>The second tap: deletes the copy and forgets the link. A failure keeps the link.</summary>
    [RelayCommand(CanExecute = nameof(CanConfirmRemove))]
    private void ConfirmRemove()
    {
        ConfirmingRemove = false;
        CancelReplace();
        try
        {
            _library.Remove();
        }
        catch (ShareException e)
        {
            Say(e.Message, isError: true);
            return;
        }

        _settings.Set(LinkKey, string.Empty);
        _link = null;
        LinkInput = null;
        CurrentFolder = string.Empty;
        Seite = DokumenteSeite.Quelle;
        Say(null);
        Rebuild();
    }

    [RelayCommand]
    private void CancelRemove() => ConfirmingRemove = false;

    partial void OnSeiteChanged(DokumenteSeite value) => _settings.Set(SeiteKey, value.ToString());

    partial void OnIsSyncingChanged(bool value)
    {
        if (value)
        {
            ConfirmingRemove = false;
        }
    }

    private void Choose(bool value, DokumenteSeite seite)
    {
        if (value)
        {
            Seite = seite;
        }
    }

    private async Task RunSync(NextcloudShareLink link)
    {
        if (IsSyncing)
        {
            return;
        }

        using var cancel = new CancellationTokenSource();
        _syncCancel = cancel;

        // A share already on the phone stays the shown one until the new one arrived; a first link is
        // kept at once, so a failed first attempt can be retried with AKTUALISIEREN.
        var replacing = _library.Current is { } held
            && !(NextcloudShareLink.TryParse(held.Link, out var heldLink) && heldLink.IsSameShare(link));
        if (!replacing)
        {
            SetLink(link);
        }

        IsSyncing = true;
        Progress = 0;
        ProgressText = null;
        Say(null);
        try
        {
            var report = await _library.SyncAsync(link, new SyncProgressReport(ReportProgress), cancel.Token);
            SetLink(link);
            LinkInput = null;
            Say(Describe(report));
            Seite = DokumenteSeite.Dokumente;
        }
        catch (OperationCanceledException)
        {
            Say("Abgleich abgebrochen.");
        }
        catch (ShareException e)
        {
            Say(e.Message, isError: true);
        }
        finally
        {
            _syncCancel = null;
            IsSyncing = false;
            ProgressText = null;
            Rebuild();
        }
    }

    private void ReportProgress(SyncProgress p)
    {
        Progress = p.Total > 0 ? Math.Clamp((double)p.Done / p.Total, 0, 1) : 0;
        ProgressText = $"{Formatting.Number(p.Done)} / {Formatting.Number(p.Total)} Dateien";
    }

    private static string Describe(SyncReport report)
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

        return report.Skipped.Count > 0
            ? $"{text} Übersprungen: {string.Join(", ", report.Skipped.Select(LastSegment))}."
            : text;
    }

    private static string Files(int count) => count == 1 ? "1 Datei" : $"{Formatting.Number(count)} Dateien";

    // The kind before the text: whoever hears the text change must find the kind already right.
    private void Say(string? text, bool isError = false)
    {
        IsError = isError;
        Status = text;
    }

    private void SetLink(NextcloudShareLink link)
    {
        _link = link;
        _settings.Set(LinkKey, link.Text);
        OnPropertyChanged(nameof(HasShare));
        OnPropertyChanged(nameof(Host));
        SyncCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
    }

    // Lists the folder shown from the library's index; a folder that vanished sends the list to the top.
    private void Rebuild()
    {
        var documents = _library.Current?.Documents ?? [];
        if (CurrentFolder.Length > 0 && !documents.Any(d => IsBelow(d.Path, CurrentFolder)))
        {
            CurrentFolder = string.Empty;
        }

        var prefix = CurrentFolder.Length == 0 ? string.Empty : CurrentFolder + "/";
        var below = documents.Where(d => d.Path.StartsWith(prefix, StringComparison.Ordinal)).ToList();

        var files = below
            .Where(d => d.Path.IndexOf('/', prefix.Length) < 0)
            .OrderBy(d => d.Name, Formatting.NameOrder)
            .Select(d => new DocumentRow(d, d.Name, DetailOf(d)))
            .ToList();
        var folders = below
            .Where(d => d.Path.IndexOf('/', prefix.Length) >= 0)
            .GroupBy(d => d.Path[prefix.Length..d.Path.IndexOf('/', prefix.Length)], StringComparer.Ordinal)
            .OrderBy(g => g.Key, Formatting.NameOrder)
            .Select(g => new FolderRow(prefix + g.Key, g.Key, Files(g.Count())))
            .ToList();

        Documents.Clear();
        foreach (var file in files)
        {
            Documents.Add(file);
        }

        Folders.Clear();
        foreach (var folder in folders)
        {
            Folders.Add(folder);
        }

        OnPropertyChanged(nameof(StandText));
        OnPropertyChanged(nameof(SizeText));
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

    // Reports where it is called. Progress<T> would post each report once more, after the sync may
    // have finished and reset the bar.
    private sealed class SyncProgressReport(Action<SyncProgress> report) : IProgress<SyncProgress>
    {
        public void Report(SyncProgress value) => report(value);
    }
}
