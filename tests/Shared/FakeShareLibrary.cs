using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.Testing;

/// <summary>An <see cref="IShareLibrary"/> held in memory; <see cref="NextSync"/> scripts the next sync.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "Shared into several test projects; the Dokumente view model tests that construct it follow in the next change.")]
internal sealed class FakeShareLibrary : IShareLibrary
{
    private readonly List<NextcloudShareLink> _synced = [];

    public event EventHandler? Changed;

    public ShareIndex? Current { get; set; }

    /// <summary>What <see cref="SyncAsync"/> does; by default it reports nothing done.</summary>
    public Func<NextcloudShareLink, IProgress<SyncProgress>?, CancellationToken, Task<SyncReport>> NextSync { get; set; } =
        (_, _, _) => Task.FromResult(new SyncReport(0, 0, []));

    public IReadOnlyList<NextcloudShareLink> Synced => _synced;

    public int Removed { get; private set; }

    public async Task<SyncReport> SyncAsync(NextcloudShareLink link, IProgress<SyncProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        _synced.Add(link);
        SyncReport report = await NextSync(link, progress, cancellationToken);
        RaiseChanged();
        return report;
    }

    public string PathOf(SharedDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return "/fake/documents/" + document.LocalFile;
    }

    public void Remove()
    {
        Removed++;
        Current = null;
        RaiseChanged();
    }

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
