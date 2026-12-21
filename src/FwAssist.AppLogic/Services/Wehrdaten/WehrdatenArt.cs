using System.Diagnostics.CodeAnalysis;

namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>
/// One kind of Wehrdaten: a JSON file of fixed name in the folder <see cref="Folder"/> of a Wehr's
/// Dokumente share (#210). The list is closed: a file in that folder that names no kind here is
/// never downloaded. A further kind lands with the helper that reads it.
/// </summary>
public sealed class WehrdatenArt
{
    /// <summary>
    /// The reserved top-level folder of the share. The leading dot hides it in Nextcloud's web view
    /// by default, so the Wehr's members browsing the share do not trip over it.
    /// </summary>
    public const string Folder = ".fwassist";

    private WehrdatenArt(string name, string label, int maxVersion, int maxBytes, Func<ReadOnlyMemory<byte>, string?> check)
    {
        Name = name;
        Label = label;
        MaxVersion = maxVersion;
        MaxBytes = maxBytes;
        Check = check;
    }

    /// <summary>The Wehr's Kontaktliste, <c>kontakte.json</c>.</summary>
    public static WehrdatenArt Kontakte { get; } = new("kontakte", "Kontakte", KontaktlisteJson.Version, KontaktlisteJson.MaxBytes, KontaktlisteJson.Check);

    /// <summary>Every kind this build reads.</summary>
    public static IReadOnlyList<WehrdatenArt> All { get; } = [Kontakte];

    /// <summary>The kind's lower-case name, as in the file name and the <c>format</c> field.</summary>
    public string Name { get; }

    /// <summary>The German plural the screen uses: „Kontakte“.</summary>
    public string Label { get; }

    /// <summary>The highest <c>version</c> of the file this build reads.</summary>
    public int MaxVersion { get; }

    /// <summary>The largest file that is downloaded or read.</summary>
    public int MaxBytes { get; }

    /// <summary>The file's name in <see cref="Folder"/>: <c>kontakte.json</c>.</summary>
    public string FileName => Name + ".json";

    /// <summary>What the file's <c>format</c> field must say: <c>fwassist.kontakte</c>.</summary>
    public string Format => "fwassist." + Name;

    /// <summary>The file's path relative to the share root: <c>.fwassist/kontakte.json</c>.</summary>
    public string Path => Folder + "/" + FileName;

    /// <summary>
    /// Checks a file of this kind as a whole: null when it is valid, otherwise the German message
    /// that says where it is not, for the Wehr's admin.
    /// </summary>
    internal Func<ReadOnlyMemory<byte>, string?> Check { get; }

    /// <summary>Whether <paramref name="path"/> lies anywhere below <see cref="Folder"/>.</summary>
    public static bool IsInFolder(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.StartsWith(Folder + "/", StringComparison.Ordinal);
    }

    /// <summary>The kind whose file <paramref name="path"/> names exactly, as the share spells it.</summary>
    public static bool TryOfPath(string? path, [NotNullWhen(true)] out WehrdatenArt? art)
    {
        art = All.FirstOrDefault(a => string.Equals(a.Path, path, StringComparison.Ordinal));
        return art is not null;
    }
}
