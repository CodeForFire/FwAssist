using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.Testing;

/// <summary>
/// An <see cref="IShareShelf"/> held in memory. <see cref="Put"/> places a Wehr, <see cref="NextAdd"/>
/// and <see cref="NextSyncAll"/> script what the next add or update does, and every call is recorded.
/// </summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
internal sealed class FakeShareShelf : IShareShelf
{
    private readonly List<ShelfWehr> _wehren = [];
    private readonly List<NextcloudShareLink> _added = [];
    private readonly List<string> _removed = [];

    public FakeShareShelf() => NextAdd = (link, _, _) =>
    {
        Put(new ShelfWehr("w" + (_wehren.Count + 1), new ShareIndex(link.Text, link.Host, DefaultSync, [])));
        return Task.FromResult(new SyncReport(0, 0, []));
    };

    public event EventHandler? Changed;

    public IReadOnlyList<ShelfWehr> Wehren =>
        _wehren.OrderBy(w => w.Index.Name, StringComparer.OrdinalIgnoreCase).ThenBy(w => w.Id, StringComparer.Ordinal).ToList();

    /// <summary>What <see cref="AddAsync"/> does; by default it puts a Wehr named after the server and reports nothing done.</summary>
    public Func<NextcloudShareLink, IProgress<ShelfProgress>?, CancellationToken, Task<SyncReport>> NextAdd { get; set; }

    /// <summary>What <see cref="SyncAllAsync"/> does; by default it reports nothing done.</summary>
    public Func<IProgress<ShelfProgress>?, CancellationToken, Task<ShelfSyncReport>> NextSyncAll { get; set; } =
        (_, _) => Task.FromResult(new ShelfSyncReport(0, 0, [], []));

    /// <summary>
    /// Thrown by <see cref="Remove"/>; null throws nothing. The real shelf fails in two ways, chosen by
    /// <see cref="RemoveFailureKeepsWehr"/>: deleting the folder fails after the Wehr was unlisted, or
    /// removing the index fails before it was, and the Wehr stays listed. Both raise <see cref="Changed"/>.
    /// </summary>
    public Exception? RemoveFailure { get; set; }

    /// <summary>True: <see cref="RemoveFailure"/> leaves the Wehr listed; false (default): the Wehr is already unlisted.</summary>
    public bool RemoveFailureKeepsWehr { get; set; }

    public IReadOnlyList<NextcloudShareLink> Added => _added;

    public int SyncAllCalls { get; private set; }

    public IReadOnlyList<string> Removed => _removed;

    private static DateTimeOffset DefaultSync => new(2026, 12, 3, 14, 20, 0, TimeSpan.Zero);

    /// <summary>Places or replaces a Wehr and raises <see cref="Changed"/>.</summary>
    public void Put(ShelfWehr wehr)
    {
        ArgumentNullException.ThrowIfNull(wehr);
        _wehren.RemoveAll(w => w.Id == wehr.Id);
        _wehren.Add(wehr);
        RaiseChanged();
    }

    public async Task<SyncReport> AddAsync(NextcloudShareLink link, IProgress<ShelfProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        _added.Add(link);
        return await NextAdd(link, progress, cancellationToken);
    }

    public async Task<ShelfSyncReport> SyncAllAsync(IProgress<ShelfProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        SyncAllCalls++;
        ShelfSyncReport report = await NextSyncAll(progress, cancellationToken);
        RaiseChanged();
        return report;
    }

    public string PathOf(string id, SharedDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (_wehren.All(w => w.Id != id))
        {
            throw new InvalidOperationException("Not a Wehr of this shelf.");
        }

        return "/fake/documents/" + id + "/" + document.LocalFile;
    }

    public void Remove(string id)
    {
        _removed.Add(id);
        if (RemoveFailure is { } failure && RemoveFailureKeepsWehr)
        {
            RaiseChanged();
            throw failure;
        }

        _wehren.RemoveAll(w => w.Id == id);
        RaiseChanged();
        if (RemoveFailure is { } late)
        {
            throw late;
        }
    }

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
