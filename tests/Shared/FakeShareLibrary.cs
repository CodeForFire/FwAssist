using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.Testing;

/// <summary>An <see cref="IShareLibrary"/> held in memory; <see cref="NextSync"/> scripts the next sync.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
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

    /// <summary>Thrown by <see cref="Remove"/> instead of removing anything; null removes.</summary>
    public ShareException? RemoveFailure { get; set; }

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
        if (RemoveFailure is { } failure)
        {
            throw failure;
        }

        Removed++;
        Current = null;
        RaiseChanged();
    }

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
