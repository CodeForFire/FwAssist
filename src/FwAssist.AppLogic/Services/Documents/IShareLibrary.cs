namespace FwAssist.AppLogic.Services.Documents;

/// <summary>Reads and keeps a copy of a Nextcloud public share.</summary>
public interface IShareLibrary
{
    /// <summary>Raised after a sync or <see cref="Remove"/> changed what <see cref="Current"/> holds.</summary>
    event EventHandler? Changed;

    /// <summary>What the phone holds, or null when nothing was synced yet.</summary>
    ShareIndex? Current { get; }

    /// <summary>
    /// Brings the phone's copy up to date. A failed or cancelled run leaves the previous copy as it was.
    /// The caller never starts two syncs at once.
    /// </summary>
    /// <exception cref="ShareException">The share cannot be read or kept.</exception>
    Task<SyncReport> SyncAsync(NextcloudShareLink link, IProgress<SyncProgress>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>The full path of a synced file.</summary>
    string PathOf(SharedDocument document);

    /// <summary>Deletes everything this library keeps on the phone.</summary>
    void Remove();
}
