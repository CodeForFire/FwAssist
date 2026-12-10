using System.Diagnostics.CodeAnalysis;
using Android.Content;
using Android.Content.PM;
using Android.Runtime;
using Avalonia.Android;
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
    private static AndroidScreenReader? _screenReader;
    private static AndroidScreenAwake? _awake;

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
        _screenReader ??= new AndroidScreenReader(context);
        _screenReader.Activity = this;
        _awake ??= new AndroidScreenAwake();
        _awake.Activity = this;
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
                DocumentViewer: new AndroidDocumentViewer(context)),
            new AndroidLauncherIcons(context),
            new AndroidExternalLinks(context),
            AppVersionText.Of(typeof(MainActivity).Assembly));
        var shell = _shell;

        // Avalonia lays out in dp and knows nothing of Android's font size, so the shell is told.
        // Android recreates the Activity when the user changes it, which is why here is enough.
        shell.TextSize.SystemScale = Resources?.Configuration?.FontScale ?? 1.0;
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

    // The GPS and the compass run only while the app is in front, whatever the Richtungspfeil says.
    protected override void OnPause()
    {
        _location?.Pause();
        _compass?.Pause();
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        _location?.Resume();
        _compass?.Resume();

        // Unlike the font size, this setting does not recreate the Activity: it is read each time
        // the app comes to the front, which is also the first time.
        if (_shell is { } shell)
        {
            shell.ReduceMotion = AndroidMotion.IsRemoved(this);
        }
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        _location?.OnPermissionResult(requestCode, grantResults);
    }

    // An icon tapped while the app is already running (singleTask). Returning from the recent-apps
    // list sends no intent and keeps whatever page was open.
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Route(intent);
    }

    // A helper's own icon opens that helper, the app's icon the home screen, and a text shared to
    // the app goes to the helper that takes links.
    private void Route(Intent? intent)
    {
        if (TakeSharedText(intent))
        {
            return;
        }

        if (OpenFromLauncher(intent) is false && intent?.Action == Intent.ActionMain)
        {
            _shell?.GoHome();
        }
    }

    // A share is any app's input, so it is only read here: the helper caps it, takes a link it
    // recognises into a field and adds nothing before the user taps HINZUFÜGEN. Returns whether the
    // intent was a share. The text is read as a CharSequence, because a camera app may send a
    // spanned one, for which getString returns null. A recreated Activity has a saved state, so
    // Route never runs for it, and setIntent does not survive the process being killed. The
    // Activity's intent is replaced by a plain one to protect a relaunch from the recent-apps list,
    // which re-delivers the original intent with LaunchedFromHistory (skipped above), and any later
    // read of Intent.
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A share must never crash the app; the failure surfaces as the overview opening instead of the Dokumente.")]
    private bool TakeSharedText(Intent? intent)
    {
        if (intent?.Action != Intent.ActionSend || intent.Type != "text/plain")
        {
            return false;
        }

        var fromHistory = (intent.Flags & ActivityFlags.LaunchedFromHistory) != 0;
        Intent = new Intent(Intent.ActionMain);
        if (fromHistory || _shell is not { } shell)
        {
            return true;
        }

        try
        {
            shell.OpenWithSharedText(CompositionRoot.SharedLinkHelperId, intent.GetCharSequenceExtra(Intent.ExtraText)?.ToString());
        }
        catch (Exception)
        {
            shell.GoHome();
        }

        return true;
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
