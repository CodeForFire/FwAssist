namespace FwAssist.AppLogic.Services.Location;

/// <summary>
/// The phone's live position, only while something has started it. Nothing leaves the
/// device: a fix goes to the view model that asked for it and nowhere else, and is stored only where
/// the user asks for that, as with the Hydrantenkarte's STANDORT ÜBERNEHMEN.
/// </summary>
public interface ILocationSource
{
    /// <summary>A new fix. Raised on the UI thread.</summary>
    event EventHandler<GeoFixEventArgs>? FixChanged;

    /// <summary>
    /// The location permission is granted, so <see cref="StartAsync"/> shows no dialog. A caller
    /// that starts on its own, without the user asking, checks this first.
    /// </summary>
    bool IsGranted { get; }

    /// <summary>
    /// The user refused the permission once and can still be asked. Android wants the app to say
    /// what the position is for before it asks again; a caller shows that first.
    /// </summary>
    bool NeedsExplanation { get; }

    /// <summary>
    /// Only the approximate position is granted. Fixes arrive, but they can lie a kilometre or two
    /// off, which a caller has to tell the user.
    /// </summary>
    bool IsApproximate { get; }

    /// <summary>
    /// Asks for the location permission if it is not granted yet, then starts the fixes. A caller
    /// that is told anything but <see cref="LocationAccess.Granted"/> gets no fixes.
    /// </summary>
    Task<LocationAccess> StartAsync(CancellationToken cancellationToken = default);

    /// <summary>Stops the fixes, so the GPS does not drain the battery. Stopping twice does nothing.</summary>
    void Stop();
}
