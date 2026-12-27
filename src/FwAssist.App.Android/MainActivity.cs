using Android.Content;
using Android.Content.PM;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Avalonia.Controls;
using FwAssist.App.Android.Services;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Composition;
using FwAssist.Ui.Services;

namespace FwAssist.App.Android;

/// <summary>
/// The only Activity. Declared in AndroidManifest.xml, not by an [Activity] attribute, so the
/// launcher aliases can follow it there; [Register] gives it the Java name the manifest uses.
/// </summary>
[Register("de/codeforfire/fwassist/MainActivity")]
public class MainActivity : AvaloniaMainActivity
{
    // One client for the app's life, as HttpClient is meant to be used, for the Kartenpakete.
    private static readonly HttpClient Http = new();

    // The Dokumente come from a server the app does not know, so they get their own client that
    // follows no redirect: a 3xx reaches ShareLibrary as a status and ends the sync. It is .NET's
    // own SocketsHttpHandler, because Android's handler (HttpURLConnection) refuses WebDAV's
    // PROPFIND; its TLS is validated through Android's trust store, https is enforced by
    // NextcloudShareLink rather than by the cleartext flag, and Android's system proxy is not used.
    // A server that never answers the connection gives up after 20 s; ShareLibrary's own idle
    // timeout catches one that connects and then stalls.
    private static readonly HttpClient DocumentsHttp = new(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(20) });

    // Per process, not per Activity: Android recreates the Activity for a configuration change it
    // does not handle (locale, font scale, split screen), and a running Stoppuhr must survive that.
    private static ShellViewModel? _shell;

    // Per process like the shell, which holds them; the Activity they ask permissions and the
    // screen rotation of is set again on every create.
    private static AndroidLocationSource? _location;
    private static AndroidCompass? _compass;
    private static AndroidAttentionSignal? _signal;
    private static AndroidAlarmSignal? _alarm;
    private static AndroidBarometer? _barometer;
    private static AndroidScreenReader? _screenReader;
    private static AndroidScreenAwake? _awake;
    private static AndroidQrScanner? _qrScanner;
    private static AndroidFileSaver? _fileSaver;
    private static AndroidLauncherIcons? _launcherIcons;

    protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
    {
        var context = ApplicationContext
            ?? throw new InvalidOperationException("Android created the activity without an application context.");
        var files = context.FilesDir?.AbsolutePath
            ?? throw new InvalidOperationException("Android gave the app no files directory.");
        var time = new BootClockTimeProvider();
        _location ??= new AndroidLocationSource(context, time);
        var location = _location;
        _compass ??= new AndroidCompass(context, () => location.Last);
        _signal ??= new AndroidAttentionSignal(context);
        _alarm ??= new AndroidAlarmSignal(context);
        _barometer ??= new AndroidBarometer(context);
        _screenReader ??= new AndroidScreenReader(context);
        _screenReader.Activity = this;
        _awake ??= new AndroidScreenAwake();
        _awake.Activity = this;
        _qrScanner ??= new AndroidQrScanner();
        _qrScanner.Activity = this;
        _fileSaver ??= new AndroidFileSaver(context);
        _fileSaver.Activity = this;
        _launcherIcons ??= new AndroidLauncherIcons(context);
        _launcherIcons.Activity = this;
        _location.Activity = this;
        _compass.Activity = this;
        _shell ??= CompositionRoot.CreateShell(
            new HelperServices(
                time,
                new DispatcherTimerTicker(),
                new AndroidHelperSettings(context, AndroidHelperSettings.BackedUp),
                new RegionPackLibrary(Http, Path.Join(files, "maps")),
                _location,
                _compass,
                _signal,
                new AndroidHelperSettings(context, AndroidHelperSettings.DeviceOnly),
                _screenReader,
                new AndroidSystemSettings(context),
                Awake: _awake,
                Documents: new ShareShelf(DocumentsHttp, Path.Join(files, "documents"), time),
                DocumentViewer: new AndroidDocumentViewer(context),
                QrScanner: _qrScanner,
                Dialer: new AndroidPhoneDialer(context),
                Alarm: _alarm,
                Barometer: _barometer,
                FileSaver: _fileSaver),
            _launcherIcons,
            new AndroidExternalLinks(context),
            AppVersionText.Of(typeof(MainActivity).Assembly));
        var shell = _shell;

        // Avalonia lays out in dp and knows nothing of Android's font size, so the shell is told.
        // Android recreates the Activity when the user changes it, which is why here is enough.
        shell.TextSize.SystemScale = Resources?.Configuration?.FontScale ?? 1.0;

        // From Android 15 on the app is drawn edge to edge (its targetSdk is above 34) and
        // adjustResize no longer shrinks the window. Avalonia goes by the same version.
        shell.WindowShrinksForKeyboard = !OperatingSystem.IsAndroidVersionAtLeast(35);
        FwAssist.Ui.App.CreateShell = () => shell;
        CompositionRoot.RegisterViews(FwAssist.Ui.App.Views);

        // A launch, not a recreation: a recreated Activity keeps whatever page it had. A launch can
        // still meet a shell from earlier, because on Android 11 and older Back finishes the root
        // Activity while the process, and _shell with it, lives on.
        if (savedInstanceState is null)
        {
            Route(Intent);
        }

        base.OnCreate(savedInstanceState);
    }

    // The GPS and the sensors run only while the app is in front, whatever the Richtungspfeil or a
    // recording says, and an alarm sounds only there, where it can be confirmed.
    protected override void OnPause()
    {
        _location?.Pause();
        _compass?.Pause();
        _barometer?.Pause();
        _alarm?.Pause();
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        _location?.Resume();
        _compass?.Resume();
        _barometer?.Resume();
        _alarm?.Resume();

        // Unlike the font size, this setting does not recreate the Activity: it is read each time
        // the app comes to the front, which is also the first time.
        if (_shell is { } shell)
        {
            shell.ReduceMotion = AndroidMotion.IsRemoved(this);
            shell.CheckForMapUpdates();
        }
    }

    // Avalonia leaves its display listener registered with the system, which then holds this Activity
    // and its views until the process ends (#276). Asked for before the teardown, which drops the
    // way to it, and released after it, because the teardown may still ask for the screens.
    protected override void OnDestroy()
    {
        var screens = PlatformScreens.Of(TopLevel.GetTopLevel(Content as Visual)) as IDisposable;
        base.OnDestroy();
        Release(screens);
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        _location?.OnPermissionResult(requestCode, grantResults);
        _qrScanner?.OnPermissionResult(requestCode, grantResults);
    }

    // The answer of the QR scanner or the save dialog. After the process was killed while one was
    // open, the service here is a new one that waits for nothing: a scan is dropped, a file is not
    // written and the user told so.
    protected override void OnActivityResult(int requestCode, [GeneratedEnum] Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        _qrScanner?.OnActivityResult(requestCode, resultCode, data);
        _fileSaver?.OnActivityResult(requestCode, resultCode, data);
    }

    // An icon tapped while the app is already running (singleTask). Returning from the recent-apps
    // list sends no intent and keeps whatever page was open.
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Route(intent);
    }

    private static void Release(IDisposable? screens)
    {
        try
        {
            screens?.Dispose();
        }
        catch (ObjectDisposedException)
        {
            // An Avalonia that releases it itself got there first; there is nothing left to do.
        }
    }

    // A helper's own icon opens that helper, the app's icon the home screen.
    private static void Route(Intent? intent)
    {
        if (OpenFromLauncher(intent) is false && intent?.Action == Intent.ActionMain)
        {
            _shell?.GoHome();
        }
    }

    // Null when there is no shell yet, false when the intent named no helper.
    private static bool? OpenFromLauncher(Intent? intent)
    {
        if (_shell is null)
        {
            return null;
        }

        if (LauncherAlias.HelperIdOf(intent?.Component?.ClassName) is not { } helperId)
        {
            return false;
        }

        _shell.OpenFromLauncher(helperId);
        return true;
    }
}
