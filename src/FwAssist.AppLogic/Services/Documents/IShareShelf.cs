namespace FwAssist.AppLogic.Services.Documents;

/// <summary>Keeps a copy of several Nextcloud public shares, one Wehr each, side by side.</summary>
public interface IShareShelf
{
    /// <summary>
    /// Raised after any add, sync or remove changed what <see cref="Wehren"/> holds; during
    /// <see cref="SyncAllAsync"/> right after each Wehr that was updated, and once more at the end.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>The Wehren the phone holds, sorted by name (ordinal, ignoring case), then id.</summary>
    IReadOnlyList<ShelfWehr> Wehren { get; }

    /// <summary>Adds a Wehr and downloads it. A failed or cancelled add leaves nothing of it on the phone.</summary>
    /// <exception cref="ShareException">„Diese Wehr ist schon eingetragen.“ / „Mehr als 5 Wehren werden nicht unterstützt.“ / any sync failure</exception>
    Task<SyncReport> AddAsync(NextcloudShareLink link, IProgress<ShelfProgress>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates every Wehr in <see cref="Wehren"/> order. A Wehr that fails is listed in Failed and keeps
    /// its copy; cancellation stops after the current Wehr's own rollback and throws
    /// <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<ShelfSyncReport> SyncAllAsync(IProgress<ShelfProgress>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>The full path of a synced file of the Wehr <paramref name="id"/>: a document, or a file of its Wehrdaten.</summary>
    /// <exception cref="InvalidOperationException">The Wehr's current index does not list the document, or its file is gone.</exception>
    string PathOf(string id, SharedDocument document);

    /// <summary>Deletes a Wehr and its files; an id that is no Wehr is ignored.</summary>
    /// <exception cref="ShareException">The folder could not be deleted.</exception>
    void Remove(string id);
}
