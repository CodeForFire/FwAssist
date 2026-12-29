using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Composition;
using FwAssist.Helpers.Hydranten.Tests;
using FwAssist.Helpers.Stoppuhr.Tests;
using FwAssist.Helpers.Wasserfoerderung.Tests;
using FwAssist.Testing;
using FwAssist.Ui.Views;

namespace FwAssist.Acceptance.Tests;

/// <summary>
/// The whole app in a phone-sized window, the way MainActivity builds it. RENDER_OUT, RENDER_WIDTH
/// and RENDER_HEIGHT turn every <see cref="Capture"/> into a PNG for a pull request or the Play
/// listing (`make phone-screenshots`, `make play-screenshots`). RENDER_TEXTSIZE (Klein, Mittel,
/// Gross) renders every page at that SCHRIFTGRÖSSE, and RENDER_FONTSCALE (1.3, 2) at that Android
/// font size on top of it, to check none of them clips.
/// </summary>
internal sealed class PhoneRender
{
    private static string InstallMaps(bool roads)
    {
        var root = Path.Join(Directory.CreateTempSubdirectory("fwassist-phone-").FullName, "maps");
        FictionalRegionPack.Install(root, roads);
        return root;
    }

    // Medium_Phone_API_35: 1080 px at 420 dpi is 411 dp wide.
    private const int DefaultWidth = 412;
    private const int DefaultHeight = 915;

    // The made-up Fürstenfeldbruck pack, installed once per test run, with its road graph and
    // without. Every phone shares one of them and the catalogue below: nothing here ever reaches
    // the network.
    private static readonly Lazy<string> MapRoot = new(() => InstallMaps(roads: true));

    private static readonly Lazy<string> MapRootWithoutRoads = new(() => InstallMaps(roads: false));

    private static readonly HttpClient Http = new(new FictionalCatalogue());

    private static readonly HttpClient HttpWithUpdate = new(new FictionalCatalogue(hasUpdate: true));

    /// <param name="roads">Whether the pack's road graph is on the phone, as after STRASSENNETZ LADEN.</param>
    /// <param name="mapUpdate">Whether the catalogue offers a newer edition of the installed pack.</param>
    /// <param name="firstStart">Whether the app stays at the disclaimer of the first start (#279).</param>
    /// <param name="web">Whether the platform is a browser: no icons of the helpers' own, a STATUS page, and a tone only while the app is in front.</param>
    public PhoneRender(bool roads = true, bool mapUpdate = false, bool firstStart = false, bool web = false)
    {
        Signal = new FakeAttentionSignal { OnlyInFront = web };
        Maps = new RegionPackLibrary(mapUpdate ? HttpWithUpdate : Http, roads ? MapRoot.Value : MapRootWithoutRoads.Value);
        Shell = CompositionRoot.CreateShell(
            new HelperServices(Time, Ticker, Maps: Maps, Location: Location, Compass: Compass, Signal: Signal, ScreenReader: ScreenReader, SystemSettings: SystemSettings, Awake: Awake, Documents: Documents, DocumentViewer: DocumentViewer, QrScanner: QrScanner, Dialer: Dialer, Alarm: Alarm, FileSaver: web ? null : FileSaver, OfflineStatus: web ? OfflineStatus : null),
            web ? null : Icons,
            new FakeExternalLinks(),
            "0.1.0");
        if (!firstStart)
        {
            Shell.PastDisclaimer();
        }

        if (Enum.TryParse<TextSize>(Environment.GetEnvironmentVariable("RENDER_TEXTSIZE"), out var textSize) && Enum.IsDefined(textSize))
        {
            Shell.TextSize.Selected = textSize;
        }

        // Dark unless asked otherwise: what the headless platform reports as the system's theme
        // must not decide what a test sees.
        Shell.Theme.Selected = Enum.TryParse<AppTheme>(Environment.GetEnvironmentVariable("RENDER_THEME"), out var theme) && Enum.IsDefined(theme)
            ? theme
            : AppTheme.Dunkel;

        if (double.TryParse(Environment.GetEnvironmentVariable("RENDER_FONTSCALE"), NumberStyles.Float, CultureInfo.InvariantCulture, out var fontScale))
        {
            Shell.TextSize.SystemScale = fontScale;
        }

        Window = new Window
        {
            Content = new ShellView { DataContext = Shell },
            Width = Size("RENDER_WIDTH", DefaultWidth),
            Height = Size("RENDER_HEIGHT", DefaultHeight),
        };
        Window.Show();
        Settle();
    }

    public FakeTimeProvider Time { get; } = new();

    public FakeShareShelf Documents { get; } = new();

    public FakeDocumentViewer DocumentViewer { get; } = new();

    public FakeQrScanner QrScanner { get; } = new();

    public FakePhoneDialer Dialer { get; } = new();

    public FakeFileSaver FileSaver { get; } = new();

    public ManualTicker Ticker { get; } = new();

    public FakeLauncherIcons Icons { get; } = new();

    public RegionPackLibrary Maps { get; }

    public FakeLocationSource Location { get; } = new();

    public FakeCompass Compass { get; } = new();

    public FakeSystemSettings SystemSettings { get; } = new();

    public FakeScreenAwake Awake { get; } = new();

    public FakeAttentionSignal Signal { get; }

    public FakeOfflineStatus OfflineStatus { get; } = new();

    public FakeAlarmSignal Alarm { get; } = new();

    public FakeScreenReader ScreenReader { get; } = new();

    public ShellViewModel Shell { get; }

    public Window Window { get; }

    public static void Settle() => Dispatcher.UIThread.RunJobs();

    /// <summary>
    /// Runs the UI thread's jobs until <paramref name="done"/> holds, for work that finishes on a
    /// thread-pool thread, such as a pack's water points being read. Fails after five seconds.
    /// </summary>
    public static void SettleUntil(Func<bool> done)
    {
        ArgumentNullException.ThrowIfNull(done);
        var deadline = DateTime.UtcNow.AddSeconds(5);
        Settle();
        while (!done())
        {
            Assert.True(DateTime.UtcNow < deadline, "The UI did not settle within five seconds.");
            Thread.Sleep(10);
            Settle();
        }
    }

    public void Capture(string name)
    {
        var dir = Environment.GetEnvironmentVariable("RENDER_OUT");
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }

        // Button and TextBox brushes fade over 150 ms of wall-clock time; a frame captured straight
        // after a change shows them half-way (lagebuch #623). Only screenshots wait for that: no
        // assertion depends on it.
        Settle();
        Thread.Sleep(200);
        Settle();
        Directory.CreateDirectory(dir);
        using var frame = Window.CaptureRenderedFrame();
        frame?.SavePng(Path.Join(dir, name));
    }

    private static int Size(string variable, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(variable), System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0
            ? v
            : fallback;
}
