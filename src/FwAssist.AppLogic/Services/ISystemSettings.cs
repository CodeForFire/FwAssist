namespace FwAssist.AppLogic.Services;

/// <summary>
/// Android's own settings pages, for what the app cannot change itself: a permission the user
/// refused for good, or location switched off. Both open a fixed page; nothing from input reaches
/// them.
/// </summary>
public interface ISystemSettings
{
    /// <summary>
    /// Opens this app's page in Android's settings, where its permissions are.
    /// </summary>
    /// <returns>False when the page could not be opened.</returns>
    bool OpenAppSettings();

    /// <summary>
    /// Opens Android's location settings, where location is switched on.
    /// </summary>
    /// <returns>False when the page could not be opened.</returns>
    bool OpenLocationSettings();
}
