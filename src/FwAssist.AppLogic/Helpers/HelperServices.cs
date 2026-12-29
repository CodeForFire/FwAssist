using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;

namespace FwAssist.AppLogic.Helpers;

/// <summary>
/// The platform services a helper may use. Wired by hand in the composition root; a helper that
/// needs something new gets a new nullable parameter here, not a container.
/// </summary>
/// <param name="Time">The clock.</param>
/// <param name="Ticker">What drives a running display.</param>
/// <param name="Settings">Small values kept across a process death; null keeps nothing.</param>
/// <param name="Maps">The Kartenpakete on this device; null where there are none to be had.</param>
/// <param name="Location">The phone's live position; null where the platform offers none.</param>
/// <param name="Compass">Which way the phone points; null where the platform offers none.</param>
/// <param name="Signal">A tone and vibration for something the user must notice; null stays quiet.</param>
/// <param name="DeviceOnlySettings">
/// Like <paramref name="Settings"/>, for values that must never leave the phone, not even into
/// Android's backup: Einsatz data such as the Hydrantenkarte's vehicle position, and that the
/// disclaimer was confirmed on this phone. Null keeps nothing.
/// </param>
/// <param name="ScreenReader">Says a change through TalkBack; null says nothing.</param>
/// <param name="SystemSettings">Android's settings pages for a permission or location; null offers no way there.</param>
/// <param name="OpenMapPacks">
/// Shows the app's own Einstellungen at the KARTENPAKETE, and system Back from there returns to the
/// helper. The shell fills it in for every helper it creates, so a helper that needs a Kartenpaket
/// can lead there (#215); null offers no way there.
/// </param>
/// <param name="Awake">Keeps the screen on while a helper needs it seen; null lets it switch off as usual.</param>
/// <param name="Documents">The copies of up to five Wehren's Nextcloud shares kept on the phone; null where there is none to be had.</param>
/// <param name="DocumentViewer">Opens a synced file in whatever app handles it; null offers no way to open one.</param>
/// <param name="QrScanner">Reads a QR code with the camera; null offers no scanning.</param>
/// <param name="Dialer">Opens the phone's dialer with a fixed number; null offers no dialling.</param>
/// <param name="ExternalLinks">
/// Opens a web page in the phone's browser. The shell fills it in for every helper it creates; null
/// offers no link.
/// </param>
/// <param name="Alarm">An alarm that sounds and vibrates until it is confirmed, on a silent phone too; null stays quiet.</param>
/// <param name="Barometer">The air pressure, for height differences where no Kartenpaket has heights; null has none.</param>
/// <param name="FileSaver">Saves a file where the user picks a place for it; null offers no saving.</param>
/// <param name="OfflineStatus">Shows whether the web app is ready without a network; null where the app is installed whole.</param>
public sealed record HelperServices(
    TimeProvider Time,
    ITicker Ticker,
    IHelperSettings? Settings = null,
    IRegionPackLibrary? Maps = null,
    ILocationSource? Location = null,
    ICompass? Compass = null,
    IAttentionSignal? Signal = null,
    IHelperSettings? DeviceOnlySettings = null,
    IScreenReader? ScreenReader = null,
    ISystemSettings? SystemSettings = null,
    Action? OpenMapPacks = null,
    IScreenAwake? Awake = null,
    IShareShelf? Documents = null,
    IDocumentViewer? DocumentViewer = null,
    IQrScanner? QrScanner = null,
    IPhoneDialer? Dialer = null,
    IExternalLinks? ExternalLinks = null,
    IAlarmSignal? Alarm = null,
    IBarometer? Barometer = null,
    IFileSaver? FileSaver = null,
    IOfflineStatus? OfflineStatus = null);
