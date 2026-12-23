using FwAssist.AppLogic.Services.Documents;
using FwAssist.Core;

namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>
/// The Wehrdaten the shelf holds. The sync already checked every file before it kept it; this reads
/// it again with the same parser when it is first asked for, and keeps the result while the file is
/// unchanged on the phone. A file that cannot be read gives a status line on QUELLE, never an exception.
/// </summary>
public sealed class ShelfWehrdaten : IWehrdaten
{
    private const string Unreadable = "kontakte.json konnte auf dem Telefon nicht gelesen werden. AKTUALISIEREN lädt sie neu.";

    private readonly IShareShelf _shelf;

    // By local name, with the file's length and write time: a sync that fetched a copy anew under the
    // same name wrote it again. Only a file that could be read is kept, so a failure is retried.
    private readonly Dictionary<string, (FileStamp Stamp, Kontaktliste? Liste, string? Problem)> _read = new(StringComparer.Ordinal);

    public ShelfWehrdaten(IShareShelf shelf)
    {
        ArgumentNullException.ThrowIfNull(shelf);
        _shelf = shelf;

        _shelf.Changed += (_, _) =>
        {
            Forget();
            Changed?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    /// <remarks>Put together on every call, so a file that changed without a <see cref="Changed"/> shows; only the parses are kept.</remarks>
    public IReadOnlyList<WehrKontakte> Kontakte => ReadAll();

    /// <inheritdoc />
    public string? StatusOf(string wehrId)
    {
        ArgumentNullException.ThrowIfNull(wehrId);
        if (_shelf.Wehren.FirstOrDefault(w => string.Equals(w.Id, wehrId, StringComparison.Ordinal)) is not { } wehr)
        {
            return null;
        }

        var lines = new List<string>();
        var (liste, problem) = Read(wehr);
        if (liste is not null)
        {
            var count = liste.Eintraege.Count;
            lines.Add($"Wehrdaten: {Formatting.Number(count)} {(count == 1 ? "Kontakt" : "Kontakte")} (Stand {Formatting.Date(liste.Stand)})");
        }

        if (problem is not null)
        {
            lines.Add(problem);
        }

        lines.AddRange((wehr.Index.WehrdatenFehler ?? []).Select(f => f.Message));
        return lines.Count == 0 ? null : string.Join('\n', lines);
    }

    private List<WehrKontakte> ReadAll()
    {
        var wehren = _shelf.Wehren;
        var names = ShelfNames.Of(wehren);
        return wehren.SelectMany(wehr => Of(wehr, names[wehr.Id])).ToList();

        IEnumerable<WehrKontakte> Of(ShelfWehr wehr, string name) =>
            Read(wehr).Liste is { Eintraege.Count: > 0 } liste ? [new WehrKontakte(wehr.Id, name, liste)] : [];
    }

    private (Kontaktliste? Liste, string? Problem) Read(ShelfWehr wehr)
    {
        var art = WehrdatenArt.Kontakte;
        var document = (wehr.Index.Wehrdaten ?? []).FirstOrDefault(d => string.Equals(d.Path, art.Path, StringComparison.Ordinal));
        if (document is null)
        {
            return (null, null);
        }

        var stamp = StampOf(wehr.Id, document);
        if (stamp is not null && _read.TryGetValue(document.LocalFile, out var known) && known.Stamp == stamp)
        {
            return (known.Liste, known.Problem);
        }

        var (liste, problem) = stamp is null ? (null, Unreadable) : Parse(wehr.Id, document, art);
        if (stamp is not null && !string.Equals(problem, Unreadable, StringComparison.Ordinal))
        {
            _read[document.LocalFile] = (stamp, liste, problem);
        }

        return (liste, problem);
    }

    // What no index lists any more is not kept.
    private void Forget()
    {
        var current = _shelf.Wehren.SelectMany(w => w.Index.Wehrdaten ?? []).Select(d => d.LocalFile).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in _read.Keys.Where(k => !current.Contains(k)).ToList())
        {
            _read.Remove(gone);
        }
    }

    // Null when the phone's copy cannot be looked at; Parse then is not tried.
    private FileStamp? StampOf(string wehrId, SharedDocument document)
    {
        try
        {
            var file = new FileInfo(_shelf.PathOf(wehrId, document));
            return file.Exists ? new FileStamp(file.Length, file.LastWriteTimeUtc) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    // A failure to read the phone's own copy surfaces as the QUELLE line Unreadable; the helpers then
    // show no contacts of this Wehr. PathOf throws InvalidOperationException for a file that is gone.
    private (Kontaktliste? Liste, string? Problem) Parse(string wehrId, SharedDocument document, WehrdatenArt art)
    {
        try
        {
            var path = _shelf.PathOf(wehrId, document);
            if (new FileInfo(path).Length > art.MaxBytes)
            {
                return (null, WehrdatenJson.TooBig(art));
            }

            return KontaktlisteJson.TryParse(File.ReadAllBytes(path), out var liste, out var error)
                ? (liste, null)
                : (null, error);
        }
        catch (IOException)
        {
            return (null, Unreadable);
        }
        catch (UnauthorizedAccessException)
        {
            return (null, Unreadable);
        }
        catch (InvalidOperationException)
        {
            return (null, Unreadable);
        }
    }

    private sealed record FileStamp(long Length, DateTime Written);
}
