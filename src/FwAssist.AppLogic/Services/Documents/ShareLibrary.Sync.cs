using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.AppLogic.Services.Documents;

// Keeping a copy of the share on the phone. The rule of this half: nothing of the old copy is
// touched until every new file is complete on disk, and the index is the commit point.
public sealed partial class ShareLibrary
{
    private const string IndexName = "index.json";
    private const string TempSuffix = ".tmp";
    private const string TooBig = "Die Freigabe ist zu groß für das Telefon.";
    private const string Incomplete = "Nicht alle Dokumente konnten geladen werden. Die vorhandenen Dokumente bleiben erhalten.";
    private const string TooBigTogether = "Zusammen mit den anderen Wehren ist das zu viel für das Telefon (höchstens 1 GB).";

    private ShareIndex? _current;
    private bool _loaded;

    /// <summary>Raised after a sync or <see cref="Remove"/> changed what <see cref="Current"/> holds.</summary>
    public event EventHandler? Changed;

    /// <summary>What the phone holds, or null when nothing was synced yet.</summary>
    public ShareIndex? Current
    {
        get
        {
            if (!_loaded)
            {
                _current = LoadIndex();
                _loaded = true;
            }

            return _current;
        }
    }

    /// <summary>
    /// Brings the phone's copy up to date. A failed or cancelled run leaves the previous copy as it was.
    /// </summary>
    /// <exception cref="ShareException">The share cannot be read or kept.</exception>
    /// <exception cref="OperationCanceledException">The caller cancelled; the previous copy is kept.</exception>
    /// <remarks>
    /// Not safe to run twice at once: the two runs would share the same <c>.tmp</c> names. The view
    /// model starts one sync at a time and disables the button meanwhile.
    /// </remarks>
    public async Task<SyncReport> SyncAsync(NextcloudShareLink link, IProgress<SyncProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);

        SyncReport report;
        try
        {
            report = await RunSyncAsync(link, progress, cancellationToken);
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
            throw new ShareException(DiskError, e);
        }
        catch (UnauthorizedAccessException e)
        {
            throw new ShareException(DiskError, e);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return report;
    }

    /// <summary>The full path of a synced file.</summary>
    public string PathOf(SharedDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!LocalFilePattern().IsMatch(document.LocalFile))
        {
            throw new InvalidOperationException("Not a file of this library.");
        }

        return ResolveInRoot(document.LocalFile);
    }

    /// <summary>Deletes everything this library keeps on the phone.</summary>
    public void Remove()
    {
        try
        {
            if (Directory.Exists(_root))
            {
                // The index goes first: a crash half way leaves files nobody lists, never an index
                // that lists files which are gone.
                File.Delete(ResolveInRoot(IndexName));
                Forget();
                foreach (var path in Directory.EnumerateFiles(_root).Where(p => IsOwned(Path.GetFileName(p))))
                {
                    File.Delete(path);
                }
            }
        }
        catch (IOException e)
        {
            throw new ShareException(DiskError, e);
        }
        catch (UnauthorizedAccessException e)
        {
            throw new ShareException(DiskError, e);
        }

        Forget();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Once the index is gone the library holds nothing, even if deleting the files fails after it.
    private void Forget()
    {
        _current = null;
        _loaded = true;
    }

    private async Task<SyncReport> RunSyncAsync(NextcloudShareLink link, IProgress<SyncProgress>? progress, CancellationToken cancellationToken)
    {
        var (entries, endpoint, name) = await ListWithEndpointAsync(link, cancellationToken);

        var old = Current;

        // The old copy counts only when it is of this share; a copy of another share keeps nothing.
        var previous = old is not null && NextcloudShareLink.TryParse(old.Link, out var oldLink) && oldLink.IsSameShare(link) ? old : null;
        var data = new WehrdatenRun(previous?.Wehrdaten, StillReads);
        var skipped = new List<string>();
        var wanted = new List<ShareEntry>();
        var ignored = 0;
        foreach (var entry in entries)
        {
            if (WehrdatenArt.IsInFolder(entry.Path))
            {
                data.Offer(entry);
            }
            else if (!DocumentTypes.IsAllowed(entry.Name))
            {
                // Never fetched and never kept: a copy from before the allowlist leaves the index here.
                ignored++;
            }
            else if (entry.Size > _maxFileBytes)
            {
                skipped.Add(entry.Path);
            }
            else
            {
                wanted.Add(entry);
            }
        }

        var maxTotal = TotalBudget ?? _maxTotalBytes;
        if (wanted.Sum(e => e.Size) is var size && size > maxTotal)
        {
            throw TooLargeFor(size);
        }

        Directory.CreateDirectory(_root);
        var started = _time.GetUtcNow();
        var live = old?.Documents.Select(d => d.LocalFile).ToHashSet(StringComparer.Ordinal) ?? [];

        // The old index's Wehrdaten files. One fetched anew under the same name replaces a copy that no
        // longer reads, but a failed run must not delete it: the old index still points at it.
        var liveData = old?.Wehrdaten?.Select(d => d.LocalFile).ToHashSet(StringComparer.Ordinal) ?? [];
        var kept = new Dictionary<string, SharedDocument>(StringComparer.Ordinal);
        if (previous is not null)
        {
            foreach (var document in previous.Documents)
            {
                kept.TryAdd(document.Path, document);
            }
        }

        var result = new Dictionary<string, SharedDocument>(StringComparer.Ordinal);

        // A file that could not be fetched this time keeps the version the phone has, if it has
        // one: an update never leaves fewer documents than before.
        void KeepOld(string path)
        {
            if (kept.TryGetValue(path, out var existing) && File.Exists(ResolveInRoot(existing.LocalFile)))
            {
                result[path] = existing;
            }
        }

        foreach (var path in skipped)
        {
            KeepOld(path);
        }

        var downloads = new List<(ShareEntry Entry, string Local)>();
        foreach (var entry in wanted)
        {
            var local = LocalName(link, entry, started);
            if (kept.TryGetValue(entry.Path, out var existing) && IsUpToDate(existing, entry, local))
            {
                result[entry.Path] = ToDocument(entry, local);
            }
            else
            {
                downloads.Add((entry, local));
            }
        }

        var dataDownloads = new List<(ShareEntry Entry, WehrdatenArt Art, string Local)>();
        foreach (var (entry, art) in data.Wanted)
        {
            var local = LocalName(link, entry, started);

            // Old is only a copy that still reads; one that no longer does is fetched anew.
            if (data.Old(art) is { } existing && IsUpToDate(existing, entry, local))
            {
                data.Accept(ToDocument(entry, local));
            }
            else
            {
                dataDownloads.Add((entry, art, local));
            }
        }

        // Every download lands in a .tmp next to its final name. Until the index is written the
        // final names, and so the old copy, are untouched; a failure deletes the .tmp files again,
        // and every final name this run created that the old index does not list.
        var temps = new List<string>();
        var created = new List<string>();
        long received = 0;
        var committed = false;
        try
        {
            progress?.Report(new SyncProgress(0, downloads.Count));
            var dataDone = await DownloadWehrdatenAsync(endpoint, dataDownloads, data, temps, cancellationToken);
            var done = new List<(ShareEntry Entry, string Local, string Temp)>();
            var finished = 0;
            foreach (var (entry, local) in downloads)
            {
                var temp = ResolveInRoot(local + TempSuffix);
                temps.Add(temp);
                var (complete, bytes) = await DownloadAsync(endpoint, entry, temp, cancellationToken);
                received += bytes;
                if (received > maxTotal)
                {
                    throw TooLargeFor(received);
                }

                if (complete)
                {
                    done.Add((entry, local, temp));
                }
                else
                {
                    skipped.Add(entry.Path);
                    File.Delete(temp);
                    KeepOld(entry.Path);
                }

                progress?.Report(new SyncProgress(++finished, downloads.Count));
            }

            // A cancel during the last report still keeps the old copy; past here the run commits.
            cancellationToken.ThrowIfCancellationRequested();
            if (RefuseSkips && skipped.Count > 0)
            {
                throw new ShareException(Incomplete);
            }

            // The same for the Wehrdaten: without a readable index a refused file has no previous copy
            // to keep, and the commit would delete the one that is still in the folder.
            if (RefuseSkips && data.Errors.Count > 0 && HoldsWehrdaten())
            {
                throw new ShareException($"{data.Errors[0].Message} Die vorhandenen Daten bleiben erhalten.");
            }

            foreach (var (entry, local, _) in done)
            {
                result[entry.Path] = ToDocument(entry, local);
            }

            // Old versions kept for files that could not be fetched count too.
            var documents = entries.Where(e => result.ContainsKey(e.Path)).Select(e => result[e.Path]).ToList();
            if (documents.Sum(d => d.Size) is var total && total > maxTotal)
            {
                throw TooLargeFor(total);
            }

            foreach (var (entry, local, _) in dataDone)
            {
                data.Accept(ToDocument(entry, local));
            }

            foreach (var (_, local, temp) in done.Concat(dataDone))
            {
                // Names carry the share, path, ETag (or the sync's start time) and size, so a live
                // name on disk already holds this version: it is used as it is, never overwritten,
                // and the .tmp goes with the leftovers. A live name whose file is gone protects nothing.
                if (!live.Contains(local) || !File.Exists(ResolveInRoot(local)))
                {
                    File.Move(temp, ResolveInRoot(local), overwrite: true);
                    if (!live.Contains(local) && !liveData.Contains(local))
                    {
                        created.Add(ResolveInRoot(local));
                    }
                }
            }

            var wehrdaten = data.Accepted();
            var index = new ShareIndex(link.Text, name, started, documents, wehrdaten, data.Errors);
            new JsonFileStore<ShareIndex>(ResolveInRoot(IndexName)).Write(index);
            committed = true;
            _current = index;
            _loaded = true;

            var referenced = documents.Concat(wehrdaten).Select(d => d.LocalFile).ToHashSet(StringComparer.Ordinal);
            var paths = documents.Select(d => d.Path).ToHashSet(StringComparer.Ordinal);
            var removed = old?.Documents.Count(d => !paths.Contains(d.Path)) ?? 0;
            DeleteLeftovers(referenced);
            return new SyncReport(done.Count, removed, skipped, ignored, data.Errors.Select(e => e.Message).ToList());
        }
        finally
        {
            if (!committed)
            {
                foreach (var path in temps.Concat(created))
                {
                    TryDelete(path);
                }
            }
        }
    }

    // Downloads each Wehrdaten file to its .tmp and checks it whole there, before anything commits. A
    // file that fails, or arrives incomplete, is refused and its kind keeps the phone's copy; one that
    // passes waits with its .tmp for the commit, like a document.
    private async Task<List<(ShareEntry Entry, string Local, string Temp)>> DownloadWehrdatenAsync(
        Endpoint endpoint, List<(ShareEntry Entry, WehrdatenArt Art, string Local)> downloads, WehrdatenRun data, List<string> temps, CancellationToken cancellationToken)
    {
        var done = new List<(ShareEntry Entry, string Local, string Temp)>();
        foreach (var (entry, art, local) in downloads)
        {
            var temp = ResolveInRoot(local + TempSuffix);
            temps.Add(temp);
            string? problem;
            try
            {
                var (complete, _) = await DownloadAsync(endpoint, entry, temp, cancellationToken);
                problem = complete
                    ? art.Check(await File.ReadAllBytesAsync(temp, cancellationToken))
                    : $"{art.FileName} kam nicht vollständig an.";
            }
            catch (ShareException e) when (!string.Equals(e.Message, RedirectedMessage, StringComparison.Ordinal))
            {
                // A server may refuse a hidden file alone; the documents still update. A redirect
                // still ends the sync, as it does for a document.
                problem = NotLoaded(art, e.Message);
            }
            catch (HttpRequestException)
            {
                // The connection failed for this file; if it is gone altogether, the documents say so.
                problem = NotLoaded(art, NoConnection);
            }
            catch (WebException)
            {
                problem = NotLoaded(art, NoConnection);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // HttpClient's own timeout, as in SyncAsync.
                problem = NotLoaded(art, NoConnection);
            }

            if (problem is null)
            {
                done.Add((entry, local, temp));
            }
            else
            {
                // Its .tmp goes with the leftovers after the commit, or with the rollback.
                data.Refuse(art, problem);
            }
        }

        return done;
    }

    private static string NotLoaded(WehrdatenArt art, string why) => $"{art.FileName} konnte nicht geladen werden: {why}";

    // Whether the folder holds a Wehrdaten file, for when no index says so. A document is never .json.
    private bool HoldsWehrdaten() =>
        Directory.EnumerateFiles(_root, "*.json").Any(p => LocalFilePattern().IsMatch(Path.GetFileName(p)));

    // Whether the phone's copy of a Wehrdaten file is there and still passes its kind's check. A copy
    // that cannot be read is no copy: false, and the sync fetches it again rather than keep it.
    private bool StillReads(WehrdatenArt art, string local)
    {
        try
        {
            var path = ResolveInRoot(local);
            return File.Exists(path) && art.Check(File.ReadAllBytes(path)) is null;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Over the budget the shelf gave: the other Wehren are to blame when this share alone would fit.
    private ShareException TooLargeFor(long bytes) =>
        new(TotalBudget is { } budget && budget < _maxTotalBytes && bytes <= _maxTotalBytes ? TooBigTogether : TooBig);

    private bool IsUpToDate(SharedDocument existing, ShareEntry entry, string local) =>
        entry.ETag.Length > 0 &&
        string.Equals(existing.ETag, entry.ETag, StringComparison.Ordinal) &&
        existing.Size == entry.Size &&
        string.Equals(existing.LocalFile, local, StringComparison.Ordinal) &&
        File.Exists(ResolveInRoot(local));

    private static SharedDocument ToDocument(ShareEntry entry, string local) =>
        new(entry.Path, entry.Name, entry.Size, entry.Modified, entry.ETag, local);

    // complete is false when the body does not match the listing: announced or streamed longer or
    // shorter than the listed size. Bytes counts what was received, for the running total.
    private async Task<(bool Complete, long Bytes)> DownloadAsync(Endpoint endpoint, ShareEntry entry, string tempPath, CancellationToken cancellationToken)
    {
        var uri = new Uri(endpoint.Root, Escape(entry.Path));
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = endpoint.Auth;
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.RequestMessage?.RequestUri is { } final && !SameOrigin(final, uri))
        {
            throw Redirected();
        }

        if ((int)response.StatusCode is >= 300 and < 400)
        {
            throw Redirected();
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ShareException($"Der Server antwortet mit einem Fehler (HTTP {(int)response.StatusCode}).");
        }

        if (response.Content.Headers.ContentLength is { } announced && announced != entry.Size)
        {
            return (false, 0);
        }

        // Another ETag than the listing's is another version, whatever its length. Compared only
        // when both have one, both read by the same rule.
        if (entry.ETag.Length > 0 && response.Headers.TryGetValues("ETag", out var etags) &&
            etags.FirstOrDefault() is { } etag && !string.Equals(DavMultistatus.BareETag(etag), entry.ETag, StringComparison.Ordinal))
        {
            return (false, 0);
        }

        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var file = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        using var idle = new CancellationTokenSource(IdleTimeout, _time);
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, idle.Token);
        var chunk = new byte[81920];
        long read = 0;
        int n;
        while ((n = await ReadBodyAsync(body, chunk, idle, reading.Token, cancellationToken)) > 0)
        {
            read += n;
            if (read > entry.Size)
            {
                return (false, read);
            }

            // A failing write is the phone's disk; SyncAsync reports it as such.
            await file.WriteAsync(chunk.AsMemory(0, n), cancellationToken);
        }

        return (read == entry.Size, read);
    }

    // One read of a listing's or a file's body. A failing read is the connection dropping mid-body,
    // whatever exception type the handler uses; a body silent for IdleTimeout is a connection lost
    // too, so a stalled server cannot hold up the Wehren after it. Every chunk restarts the wait.
    // reading is the caller's token linked with idle's.
    private static async Task<int> ReadBodyAsync(Stream body, byte[] chunk, CancellationTokenSource idle, CancellationToken reading, CancellationToken cancellationToken)
    {
        try
        {
            var n = await body.ReadAsync(chunk, reading);
            idle.CancelAfter(IdleTimeout);
            return n;
        }
        catch (OperationCanceledException e) when (idle.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new ShareException(NoConnection, e);
        }
        catch (IOException e)
        {
            throw new ShareException(NoConnection, e);
        }
    }

    // Without an ETag nothing tells versions apart, so the name is unique per sync instead; such
    // files are downloaded on every sync anyway.
    private static string Version(ShareEntry entry, DateTimeOffset started) =>
        entry.ETag.Length > 0 ? entry.ETag : "sync:" + started.UtcTicks.ToString(CultureInfo.InvariantCulture);

    // The name is a hash of the share (server, token and folder), path, ETag and size: an unchanged
    // file keeps its name, a changed file or another share gets a new one, so a move never
    // overwrites what the current index uses.
    [SuppressMessage("Globalization", "CA1308", Justification = "A file extension is kept lower-case to match the local name pattern; it is not a security comparison.")]
    private static string LocalName(NextcloudShareLink link, ShareEntry entry, DateTimeOffset started)
    {
        var identity = string.Join('\n', link.Base.AbsoluteUri, link.Token, link.RootPath, entry.Path, Version(entry, started), entry.Size.ToString(CultureInfo.InvariantCulture));
        var name = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        var extension = Path.GetExtension(entry.Name).TrimStart('.');

        return ExtensionPattern().IsMatch(extension) ? name + "." + extension.ToLowerInvariant() : name;
    }

    // Every path the library touches is built from a name it made itself, and still checked.
    private string ResolveInRoot(string fileName)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_root));
        var full = Path.GetFullPath(Path.Join(root, fileName));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Not a file of this library.");
        }

        return full;
    }

    private static bool IsOwned(string name)
    {
        if (name.EndsWith(TempSuffix, StringComparison.Ordinal))
        {
            var stem = name[..^TempSuffix.Length];
            return stem == IndexName || LocalFilePattern().IsMatch(stem);
        }

        return name == IndexName || LocalFilePattern().IsMatch(name);
    }

    // After the index is written the old copy is garbage. Failing to delete it costs disk space,
    // never documents, and the next sync tries again.
    private void DeleteLeftovers(HashSet<string> referenced)
    {
        try
        {
            foreach (var path in Directory.EnumerateFiles(_root))
            {
                var name = Path.GetFileName(path);
                if (IsOwned(name) && name != IndexName && !referenced.Contains(name))
                {
                    TryDelete(path);
                }
            }
        }
        catch (IOException)
        {
            // The index is written; what is left over only costs space and the next sync retries.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Left behind; the next sync's cleanup removes it.
        }
        catch (UnauthorizedAccessException)
        {
            // Left behind; the next sync's cleanup removes it.
        }
    }

    private static string HostOf(string link) =>
        NextcloudShareLink.TryParse(link, out var parsed) ? parsed.Host : link;

    private static bool IsValidEntry(SharedDocument? d) =>
        d is not null && !string.IsNullOrEmpty(d.Path) && !string.IsNullOrEmpty(d.Name) && d.LocalFile is not null && LocalFilePattern().IsMatch(d.LocalFile);

    private ShareIndex? LoadIndex()
    {
        try
        {
            if (new JsonFileStore<ShareIndex>(ResolveInRoot(IndexName)).TryRead(out var index) &&
                index.Documents is not null && index.Link is not null &&
                index.Documents.All(IsValidEntry) &&
                (index.Wehrdaten ?? []).All(d => IsValidEntry(d) && WehrdatenArt.TryOfPath(d.Path, out _)) &&
                (index.WehrdatenFehler ?? []).All(f => f is not null && f.Art is not null && f.Message is not null))
            {
                // An index from before names existed reads as named by its server.
                return string.IsNullOrEmpty(index.Name) ? index with { Name = HostOf(index.Link) } : index;
            }
        }
        catch (IOException)
        {
            // An unreadable index reads as "nothing synced"; the next sync writes a new one.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }

        return null;
    }
}
