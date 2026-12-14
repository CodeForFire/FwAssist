using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// Reads a WebDAV <c>multistatus</c> answer to a PROPFIND. The answer comes from a server the app
/// does not control, so the XML is read without DTDs or external resolution, and every href is
/// confined to the share: an entry that points anywhere else is dropped and counted.
/// </summary>
internal static class DavMultistatus
{
    /// <summary>The longest name a Wehr is shown under.</summary>
    internal const int MaxNameLength = 64;

    private const long MaxCharacters = 16 * 1024 * 1024;

    private const string Unreadable = "Die Antwort des Servers ist unlesbar.";

    private static readonly XNamespace Dav = "DAV:";

    /// <summary>
    /// Parses <paramref name="xml"/>. Entries whose href leaves <paramref name="davRoot"/>, or whose
    /// size is unusable, are left out and counted in <paramref name="rejected"/>.
    /// </summary>
    /// <exception cref="ShareException">The answer is not readable XML, or carries a DTD.</exception>
    public static IReadOnlyList<ShareEntry> Parse(Stream xml, Uri davRoot, out int rejected)
    {
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(davRoot);
        if (!davRoot.AbsolutePath.EndsWith('/'))
        {
            throw new ArgumentException("The share root must end in a slash.", nameof(davRoot));
        }

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxCharacters,
        };

        XDocument document;
        try
        {
            using var reader = XmlReader.Create(xml, settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException exception)
        {
            throw new ShareException(Unreadable, exception);
        }

        // Only a multistatus is a listing; any other XML, a maintenance page say, would read as an
        // empty share and delete the copy.
        if (document.Root?.Name != Dav + "multistatus")
        {
            throw new ShareException(Unreadable);
        }

        var entries = new List<ShareEntry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        rejected = 0;
        foreach (var entry in document.Root.Elements(Dav + "response").Select(r => ReadResponse(r, davRoot)))
        {
            if (entry is null || !seen.Add(entry.Path))
            {
                rejected++;
            }
            else
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    private static ShareEntry? ReadResponse(XElement response, Uri davRoot)
    {
        var href = response.Element(Dav + "href")?.Value.Trim();
        if (string.IsNullOrEmpty(href) || !TryRelativePath(href, davRoot, out var path))
        {
            return null;
        }

        // A status of the response itself says the resource could not be listed at all (RFC 4918,
        // 14.24); a failed propstat only loses that property.
        if (response.Element(Dav + "status") is { } status && !IsSuccessStatus(status.Value))
        {
            return null;
        }

        var props = response.Elements(Dav + "propstat")
            .Where(IsSuccessful)
            .SelectMany(p => p.Elements(Dav + "prop"))
            .ToList();

        // Without a type the entry cannot be read: a folder taken for a file loses what it holds.
        // An empty resourcetype is a file.
        if (props.Select(p => p.Element(Dav + "resourcetype")).FirstOrDefault(t => t is not null) is not { } type)
        {
            return null;
        }

        var isFolder = type.Element(Dav + "collection") is not null;

        long size = 0;
        var length = props.Select(p => p.Element(Dav + "getcontentlength")?.Value).FirstOrDefault(v => v is not null);
        if (length is not null
            && !long.TryParse(length.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out size))
        {
            return null;
        }

        var modified = DateTimeOffset.MinValue;
        var lastModified = props.Select(p => p.Element(Dav + "getlastmodified")?.Value).FirstOrDefault(v => v is not null);
        if (lastModified is not null
            && !DateTimeOffset.TryParse(lastModified.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out modified))
        {
            modified = DateTimeOffset.MinValue;
        }

        var etag = props.Select(p => p.Element(Dav + "getetag")?.Value).FirstOrDefault(v => v is not null) ?? string.Empty;
        etag = BareETag(etag);

        // Only the listed folder is named by the server; every other entry keeps the name of its href.
        var name = path.Length == 0
            ? props.Select(p => p.Element(Dav + "displayname")?.Value).FirstOrDefault(v => v is not null) ?? string.Empty
            : path[(path.LastIndexOf('/') + 1)..];
        return new ShareEntry(path, name, isFolder, isFolder ? 0 : size, modified, etag);
    }

    /// <summary>
    /// An ETag without the weak mark and the quotes a server may or may not write. The listing's and
    /// a GET's ETag both go through here, so they compare as the same version.
    /// </summary>
    internal static string BareETag(string etag)
    {
        ArgumentNullException.ThrowIfNull(etag);
        var bare = etag.Trim();
        if (bare.StartsWith("W/", StringComparison.Ordinal))
        {
            bare = bare[2..];
        }

        return bare.Trim('"');
    }

    // A propstat names its status (RFC 4918, 14.22); one that does not says nothing to rely on.
    private static bool IsSuccessful(XElement propstat) =>
        propstat.Element(Dav + "status")?.Value is { } status && IsSuccessStatus(status);

    private static bool IsSuccessStatus(string status)
    {
        // "HTTP/1.1 200 OK": the second token is the code.
        var parts = status.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var code)
            && code is >= 200 and <= 299;
    }

    private static bool TryRelativePath(string href, Uri davRoot, out string path)
    {
        path = string.Empty;
        string rawPath;
        if (href.StartsWith('/'))
        {
            rawPath = href;
        }
        else
        {
            // Uri normalizes dot segments away, so the path is cut from the text, not from Uri.
            var schemeEnd = href.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0 || !Uri.TryCreate(href, UriKind.Absolute, out var absolute)
                || !string.Equals(absolute.Scheme, davRoot.Scheme, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(absolute.Host, davRoot.Host, StringComparison.OrdinalIgnoreCase)
                || absolute.Port != davRoot.Port)
            {
                return false;
            }

            var pathStart = href.IndexOf('/', schemeEnd + 3);
            if (pathStart < 0)
            {
                return false;
            }

            rawPath = href[pathStart..];
        }

        var cut = rawPath.IndexOfAny(['?', '#']);
        if (cut >= 0)
        {
            rawPath = rawPath[..cut];
        }

        // Compared segment by segment once decoded: servers escape differently (Sabre writes
        // lower-case hex and leaves "(" or "&" as they are), so the escaped texts need not match.
        // UnescapeDataString leaves a malformed escape as it is and never throws.
        var root = Segments(davRoot.AbsolutePath);
        var segments = Segments(rawPath);
        if (segments.Count < root.Count || !root.SequenceEqual(segments.Take(root.Count), StringComparer.Ordinal))
        {
            return false;
        }

        var rest = segments.Skip(root.Count).ToList();
        if (!rest.All(IsSafeSegment))
        {
            return false;
        }

        path = string.Join('/', rest);
        return true;
    }

    // The decoded segments of a path that starts with "/", without the one trailing "/" a folder
    // may carry. An empty segment stays, so "a//b" is refused; a literal dot segment stays too.
    private static List<string> Segments(string path)
    {
        var inner = path.EndsWith('/') ? path[..^1] : path;
        return inner.Length <= 1 ? [] : inner[1..].Split('/').Select(Uri.UnescapeDataString).ToList();
    }

    private static bool IsSafeSegment(string segment) =>
        segment.Length > 0
        && segment is not ("." or "..")
        && !segment.Any(c => c is '/' or '\\')
        && !HasHiddenCharacter(segment);

    // By scalar value: a format character outside the basic plane is two chars, neither of them Format.
    private static bool HasHiddenCharacter(string text) =>
        text.EnumerateRunes().Any(r => Rune.IsControl(r) || Rune.GetUnicodeCategory(r) == UnicodeCategory.Format);

    /// <summary>
    /// A server-supplied display name made fit to show: empty when any character is a control or
    /// format character (a bidi override would reorder the text around it), else trimmed and cut to
    /// <see cref="MaxNameLength"/> characters. Display text only, never a path.
    /// </summary>
    internal static string CleanDisplayName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || HasHiddenCharacter(raw))
        {
            return string.Empty;
        }

        var name = raw.Trim();
        if (name.Length > MaxNameLength)
        {
            // Never end on half of a surrogate pair.
            var length = char.IsHighSurrogate(name[MaxNameLength - 1]) ? MaxNameLength - 1 : MaxNameLength;
            name = name[..length].TrimEnd();
        }

        return name;
    }
}
