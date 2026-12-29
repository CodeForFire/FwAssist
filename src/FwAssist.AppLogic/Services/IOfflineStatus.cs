namespace FwAssist.AppLogic.Services;

/// <summary>
/// A page of the platform's own that says whether app and Kartenpakete are whole on this phone, and
/// what to do when they are not. Only the web app has one: a browser may lose or evict what an
/// installed app keeps.
/// </summary>
public interface IOfflineStatus
{
    /// <summary>Opens the page over the app and returns at once.</summary>
    void Show();
}
