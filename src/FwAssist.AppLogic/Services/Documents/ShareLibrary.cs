using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// Lists a Nextcloud public share over WebDAV. The server is any Feuerwehr's own and is treated as
/// hostile: every listing, the depth and the number of entries are capped.
/// </summary>
public sealed partial class ShareLibrary
{
    /// <summary>Largest PROPFIND answer that is read.</summary>
    public const long MaxListingBytes = 1_048_576;

    /// <summary>Deepest folder level that is entered; the share root is level 0.</summary>
    public const int MaxDepth = 6;

    /// <summary>Most files one share may hold.</summary>
    public const int MaxFiles = 1000;

    /// <summary>Most folders that are listed, one request each.</summary>
    public const int MaxFolders = 200;

    /// <summary>Largest single file that is downloaded.</summary>
    public const long MaxFileBytes = 104_857_600;

    /// <summary>Largest sum of all files of a share.</summary>
    public const long MaxTotalBytes = 1_073_741_824;

    /// <summary>What any failure of the phone's own storage says on screen.</summary>
    public const string DiskError = "Die Dokumente konnten nicht auf dem Telefon gespeichert werden.";

    internal const string NotFoundMessage = "Freigabe nicht gefunden – ist der Link noch gültig?";

    private const string NoConnection = "Keine Verbindung zum Server. Internetverbindung prüfen.";
    private const string TooMany = "Die Freigabe enthält zu viele Dateien.";
    private const string TooDeep = "Die Freigabe ist zu tief verschachtelt.";
    private const string RedirectedMessage = "Der Server leitet auf eine andere Adresse um. Abgebrochen.";
    private const string Invalid = "Der Server hat ungültige Einträge geliefert. Die vorhandenen Dokumente bleiben erhalten.";

    private const string PropfindBody =
        """<?xml version="1.0" encoding="utf-8"?><d:propfind xmlns:d="DAV:"><d:prop><d:displayname/><d:getetag/><d:getcontentlength/><d:getlastmodified/><d:resourcetype/></d:prop></d:propfind>""";

    /// <summary>
    /// How long a body may stay silent before the connection counts as lost; it starts again with
    /// every chunk, so a slow server is waited for and a stalled one is not.
    /// </summary>
    internal static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);

    private static readonly HttpMethod Propfind = new("PROPFIND");

    private readonly HttpClient _http;
    private readonly string _root;
    private readonly TimeProvider _time;
    private readonly long _maxFileBytes = MaxFileBytes;
    private readonly long _maxTotalBytes = MaxTotalBytes;

    /// <summary>For tests: smaller caps than the real ones, so a cap can be hit without a gigabyte.</summary>
    internal ShareLibrary(HttpClient http, string root, TimeProvider time, long maxFileBytes, long maxTotalBytes)
        : this(http, root, time)
    {
        _maxFileBytes = maxFileBytes;
        _maxTotalBytes = maxTotalBytes;
    }

    /// <summary>
    /// What the next sync may hold in all, when this library is one of several that share the phone's
    /// cap (<see cref="ShareShelf"/>). Null keeps the library's own total cap, as for a single share.
    /// </summary>
    internal long? TotalBudget { get; set; }

    /// <summary>
    /// True when the folder holds files no readable index lists, as when a Wehr whose index broke is
    /// added again: nothing tells which of them are worth keeping, so a run that skips a file commits
    /// nothing and they wait for a run that gets every file.
    /// </summary>
    internal bool RefuseSkips { get; set; }

    public ShareLibrary(HttpClient http, string root, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(time);
        _http = http;
        _root = root;
        _time = time;
    }

    /// <summary>Which WebDAV root answers, and with what authorization. Decided once per run.</summary>
    private sealed record Endpoint(Uri Root, AuthenticationHeaderValue? Auth);

    /// <summary>
    /// Lists every file of the share, breadth first, with its path relative to the share root.
    /// </summary>
    /// <exception cref="ShareException">The share cannot be read, or outgrows a cap.</exception>
    internal async Task<IReadOnlyList<ShareEntry>> ListAsync(NextcloudShareLink link, CancellationToken cancellationToken) =>
        (await ListWithEndpointAsync(link, cancellationToken)).Files;

    private async Task<(IReadOnlyList<ShareEntry> Files, Endpoint Endpoint, string Name)> ListWithEndpointAsync(NextcloudShareLink link, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(link);

        var endpoint = new Endpoint(link.DavRoot, null);
        var rootListing = await ListFolderAsync(endpoint, string.Empty, cancellationToken);
        if (rootListing is null)
        {
            // A 401 here means the token is unknown to the old endpoint too, not a password: the new
            // endpoint already said the share does not exist.
            endpoint = LegacyEndpoint(link);
            rootListing = await ListFolderAsync(endpoint, string.Empty, cancellationToken, unauthorizedIsMissing: true);
        }

        if (rootListing is not var (rootEntries, rootName))
        {
            throw NotFound();
        }

        // Folders wait as paths and are listed in their turn, so a share that is already over a cap
        // stops listing there. A folder below the deepest level fails the listing: leaving it out
        // would commit the share without its documents.
        var files = new List<ShareEntry>();
        var folders = 0;
        var pending = new Queue<(string Path, int Depth)>();
        var entries = rootEntries;
        var depth = 0;
        while (true)
        {
            foreach (var entry in entries)
            {
                if (entry.IsFolder)
                {
                    // Wehrdaten lie in the reserved folder itself; nothing below it is ever read,
                    // so it is not listed either.
                    if (WehrdatenArt.IsInFolder(entry.Path))
                    {
                        continue;
                    }

                    if (depth >= MaxDepth)
                    {
                        throw new ShareException(TooDeep);
                    }

                    if (++folders > MaxFolders)
                    {
                        throw new ShareException("Die Freigabe enthält zu viele Ordner.");
                    }

                    pending.Enqueue((entry.Path, depth + 1));
                }
                else
                {
                    files.Add(entry);
                    if (files.Count > MaxFiles)
                    {
                        throw new ShareException(TooMany);
                    }
                }
            }

            if (!pending.TryDequeue(out var next))
            {
                break;
            }

            (entries, _) = await ListFolderAsync(endpoint, next.Path, cancellationToken) ?? throw NotFound();
            depth = next.Depth;
        }

        return (files, endpoint, DavMultistatus.CleanDisplayName(rootName) is { Length: > 0 } name ? name : link.Host);
    }

    private static Endpoint LegacyEndpoint(NextcloudShareLink link)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(link.Token + ":"));
        return new Endpoint(link.LegacyDavRoot, new AuthenticationHeaderValue("Basic", credentials));
    }

    // Defence in depth: the head's client follows no redirect, so a 3xx arrives as a status. A
    // client that does follow one shows it here, as a final address on another origin.
    private static bool SameOrigin(Uri a, Uri b) =>
        a.Scheme == b.Scheme && string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase) && a.Port == b.Port;

    private static ShareException NotFound() => new(NotFoundMessage);

    private static ShareException Redirected() => new(RedirectedMessage);

    // Lists one folder. Returns null when the server answers 404 (or 401, if unauthorizedIsMissing),
    // so the caller can try the other endpoint. Paths of the result are relative to the share root;
    // DisplayName is the raw displayname of the listed folder itself, empty when it has none.
    // A listing with any entry that had to be dropped fails: a shortened listing would be committed
    // as the share and delete the documents it left out.
    private async Task<(IReadOnlyList<ShareEntry> Entries, string DisplayName)?> ListFolderAsync(Endpoint endpoint, string folderPath, CancellationToken cancellationToken, bool unauthorizedIsMissing = false)
    {
        var folderRoot = folderPath.Length == 0
            ? endpoint.Root
            : new Uri(endpoint.Root, string.Join('/', folderPath.Split('/').Select(Uri.EscapeDataString)) + "/");

        using var request = new HttpRequestMessage(Propfind, folderRoot)
        {
            Content = new StringContent(PropfindBody, Encoding.UTF8, "application/xml"),
        };
        request.Headers.Add("Depth", "1");

        // Nextcloud refuses a public PROPFIND without it when federated sharing is off.
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        request.Headers.Authorization = endpoint.Auth;

        using var buffer = new MemoryStream();
        try
        {
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.RequestMessage?.RequestUri is { } final && !SameOrigin(final, folderRoot))
            {
                throw Redirected();
            }

            switch ((int)response.StatusCode)
            {
                case 404:
                case 401 when unauthorizedIsMissing:
                    return null;
                case 401:
                    throw new ShareException("Die Freigabe ist passwortgeschützt. Das wird noch nicht unterstützt.");
                case >= 300 and < 400:
                    throw Redirected();
                case < 200 or >= 400:
                    throw new ShareException($"Der Server antwortet mit einem Fehler (HTTP {(int)response.StatusCode}).");
            }

            if (response.Content.Headers.ContentLength > MaxListingBytes)
            {
                throw TooLarge();
            }

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var idle = new CancellationTokenSource(IdleTimeout, _time);
            using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, idle.Token);
            var chunk = new byte[81920];
            long read = 0;
            int n;
            while ((n = await ReadBodyAsync(body, chunk, idle, reading.Token, cancellationToken)) > 0)
            {
                read += n;
                if (read > MaxListingBytes)
                {
                    throw TooLarge();
                }

                await buffer.WriteAsync(chunk.AsMemory(0, n), cancellationToken);
            }
        }
        catch (HttpRequestException e)
        {
            throw new ShareException(NoConnection, e);
        }
        catch (WebException e)
        {
            // Defence only: a handler other than SocketsHttpHandler, e.g. Android's own, reports a
            // refused request this way rather than as HttpRequestException.
            throw new ShareException(NoConnection, e);
        }
        catch (TaskCanceledException e) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient reports its own timeout as a cancellation nobody asked for.
            throw new ShareException(NoConnection, e);
        }
        catch (IOException e)
        {
            // The body is read into memory, so a failing read is the connection, not the disk.
            throw new ShareException(NoConnection, e);
        }

        buffer.Position = 0;
        var entries = DavMultistatus.Parse(buffer, folderRoot, out var rejected);

        // The listed folder names itself, even when empty. Without it the answer says nothing about
        // the folder, and taking it as empty would delete every document of it. A Depth: 1 answer
        // holds the folder and its children only; a grandchild would be listed a second time.
        if (rejected > 0 || !entries.Any(e => e.Path.Length == 0 && e.IsFolder) || entries.Any(e => e.Path.Contains('/', StringComparison.Ordinal)))
        {
            throw new ShareException(Invalid);
        }

        var prefix = folderPath.Length == 0 ? string.Empty : folderPath + "/";
        return (
            entries
                .Where(e => e.Path.Length > 0)
                .Select(e => e with { Path = prefix + e.Path })
                .ToList(),
            entries.FirstOrDefault(e => e.Path.Length == 0)?.Name ?? string.Empty);
    }

    private static ShareException TooLarge() => new("Die Antwort des Servers ist zu groß.");

    private static string Escape(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    [GeneratedRegex("^[0-9a-f]{64}(\\.[a-z0-9]{1,8})?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LocalFilePattern();

    [GeneratedRegex("^[A-Za-z0-9]{1,8}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ExtensionPattern();
}
