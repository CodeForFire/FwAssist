using FwAssist.AppLogic.Services.Documents;
using FwAssist.Core;

namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>
/// The Wehrdaten the shelf holds. The sync already checked every file before it kept it; this reads
/// it again with the same parser when it is first asked for, and keeps the result until the shelf
/// changes. A file that cannot be read gives a status line on QUELLE, never an exception.
/// </summary>
public sealed class ShelfWehrdaten : IWehrdaten
{
    private const string Unreadable = "kontakte.json konnte auf dem Telefon nicht gelesen werden. AKTUALISIEREN lädt sie neu.";

    private readonly IShareShelf _shelf;

    // By local name: it carries the share, the path and the version, so a new version is a new key.
    private readonly Dictionary<string, (Kontaktliste? Liste, string? Problem)> _read = new(StringComparer.Ordinal);
    private IReadOnlyList<WehrKontakte>? _kontakte;

    public ShelfWehrdaten(IShareShelf shelf)
    {
        ArgumentNullException.ThrowIfNull(shelf);
        _shelf = shelf;
        _shelf.Changed += (_, _) =>
        {
            _kontakte = null;
            Changed?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<WehrKontakte> Kontakte => _kontakte ??= ReadAll();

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
        var kontakte = new List<WehrKontakte>();
        foreach (var wehr in wehren)
        {
            if (Read(wehr).Liste is { Eintraege.Count: > 0 } liste)
            {
                kontakte.Add(new WehrKontakte(wehr.Id, names[wehr.Id], liste));
            }
        }

        // What no index lists any more is not asked for again.
        var current = wehren.SelectMany(w => w.Index.Wehrdaten ?? []).Select(d => d.LocalFile).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in _read.Keys.Where(k => !current.Contains(k)).ToList())
        {
            _read.Remove(gone);
        }

        return kontakte;
    }

    private (Kontaktliste? Liste, string? Problem) Read(ShelfWehr wehr)
    {
        var art = WehrdatenArt.Kontakte;
        var document = (wehr.Index.Wehrdaten ?? []).FirstOrDefault(d => string.Equals(d.Path, art.Path, StringComparison.Ordinal));
        if (document is null)
        {
            return (null, null);
        }

        if (!_read.TryGetValue(document.LocalFile, out var result))
        {
            result = Parse(wehr.Id, document, art);
            _read[document.LocalFile] = result;
        }

        return result;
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
}
