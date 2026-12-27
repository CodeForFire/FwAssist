using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Browser;
using Avalonia.Media;
using Avalonia.Threading;
using FwAssist.App.Browser;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services.Map;
using FwAssist.Composition;
using FwAssist.Helpers.Dokumente;
using FwAssist.Ui.Services;

[assembly: SupportedOSPlatform("browser")]

// main.js passes the page's address, and has copied what was stored on the device into /data
// before this runs. The Kartenpakete come from the same site as the app: GitHub Releases, where
// the Android app fetches them, send no CORS header.
var page = new Uri(args.Length > 0 ? args[0] : "https://localhost/");
var catalog = new Uri(page, "packs/packs.json");

await BrowserServicesModule.ImportAsync();
BrowserKeyboard.Register();

// The Dokumente are not in the web app yet: a Wehr's Nextcloud answers a page of another address
// only when its administrator allows it, and a sync has to fit into the page's memory.
var modules = CompositionRoot.Modules.Where(m => m is not DokumenteModule).ToList();

// No SystemSettings and no Barometer below: a page can neither open the system's settings nor
// read the air pressure.
// One of each for the page's life, like the shell that holds them.
var location = new BrowserLocationSource(TimeProvider.System);

FwAssist.Ui.App.CreateShell = () =>
{
    var shell = CompositionRoot.CreateShell(
        new HelperServices(
            TimeProvider.System,
            new DispatcherTimerTicker(),
            new LocalStorageSettings("fwassist.settings"),
            new RegionPackLibrary(new HttpClient(), "/data/maps", catalog, BrowserServicesModule.Sha256Async),
            Location: location,
            Compass: new BrowserCompass(),
            Signal: new BrowserAttentionSignal(),
            DeviceOnlySettings: new LocalStorageSettings("fwassist.device-only"),
            ScreenReader: new BrowserScreenReader(),
            Awake: new BrowserScreenAwake(),
            Dialer: new BrowserPhoneDialer(),
            Alarm: new BrowserAlarmSignal(),
            OfflineStatus: new BrowserOfflineStatus()),
        launcherIcons: null,
        new BrowserExternalLinks(),
        BuildInfo.Version,
        modules);
    BrowserServicesModule.OnFront(() => Dispatcher.UIThread.Post(shell.CheckForMapUpdates));
    return shell;
};
CompositionRoot.RegisterViews(FwAssist.Ui.App.Views);

// A browser hands the app no system fonts, so a character the font of a text lacks would be drawn
// as an empty box: Oswald and Barlow have no ✕, → or ₂. JetBrains Mono, which the app brings along
// anyway, has them all and stands in; FontCoverageTests holds every character of the UI to that.
var fonts = new FontManagerOptions
{
    FontFallbacks = [new FontFallback { FontFamily = new FontFamily("avares://FwAssist.Ui/Assets/Fonts#JetBrains Mono") }],
};

await AppBuilder.Configure<FwAssist.Ui.App>().WithInterFont().With(fonts).StartBrowserAppAsync("out");
