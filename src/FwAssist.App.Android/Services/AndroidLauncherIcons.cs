using System.Diagnostics.CodeAnalysis;
using Android.Content;
using Android.Content.PM;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// A helper's own launcher icon is its activity-alias, enabled or disabled through the package
/// manager. "Default" means what the manifest says, which is enabled for every alias.
/// </summary>
internal sealed class AndroidLauncherIcons : ILauncherIcons
{
    private readonly Context _context;
    private readonly string _packageName;

    public AndroidLauncherIcons(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _packageName = context.PackageName
            ?? throw new ArgumentException("The context has no package name, so no alias can be addressed.", nameof(context));
    }

    /// <summary>The Activity on screen; set again on every create.</summary>
    public Activity? Activity { get; set; }

    public bool IsEnabled(string helperId)
    {
        var state = _context.PackageManager?.GetComponentEnabledSetting(Component(helperId));
        return state is not ComponentEnabledState.Disabled and not ComponentEnabledState.DisabledUser;
    }

    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "The package manager reports a refusal as an exception; it surfaces as SettingsViewModel.Error through the false return.")]
    public bool TrySetEnabled(string helperId, bool enabled)
    {
        try
        {
            if (!enabled && Activity is { } activity && LauncherAlias.ClosesWindow(helperId, activity.ComponentName?.ClassName))
            {
                ReopenInNewTask(activity);
            }

            // DontKillApp: without it Android stops the process to apply the change, and the
            // settings screen the user is looking at disappears under their finger.
            _context.PackageManager?.SetComponentEnabledSetting(
                Component(helperId),
                enabled ? ComponentEnabledState.Enabled : ComponentEnabledState.Disabled,
                ComponentEnableOption.DontKillApp);
            return _context.PackageManager is not null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Android ties the task, not only the Activity, to the alias that started it: MainActivity put into
    // the same task (ClearTask) is finished with it. So the old task goes and MainActivity, which is
    // never disabled, gets one of its own. Without an action in the intent, MainActivity.Route leaves
    // the shell on the page it shows.
    private void ReopenInNewTask(Activity activity)
    {
        // Every further icon switched off in the same go finds the window already moved.
        Activity = null;
        activity.FinishAndRemoveTask();
        using var intent = new Intent(_context, typeof(MainActivity));
        intent.AddFlags(ActivityFlags.NewTask);
        _context.StartActivity(intent);
    }

    private ComponentName Component(string helperId) =>
        new(_packageName, LauncherAlias.For(helperId));
}
