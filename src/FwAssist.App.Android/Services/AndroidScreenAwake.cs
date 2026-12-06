using Android.Views;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Sets FLAG_KEEP_SCREEN_ON on the Activity's window while a helper holds the screen. The flag
/// belongs to the window, so it only acts while the app is in front, needs no permission and ends
/// with the Activity; a new Activity gets it again when it is set here.
/// </summary>
internal sealed class AndroidScreenAwake : IScreenAwake
{
    private readonly HashSet<string> _holders = new(StringComparer.Ordinal);
    private Activity? _activity;

    /// <summary>The Activity whose window is kept on; set again on every create.</summary>
    public Activity? Activity
    {
        get
        {
            return _activity;
        }

        set
        {
            _activity = value;
            Apply();
        }
    }

    public void Hold(string holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        if (_holders.Add(holder))
        {
            Apply();
        }
    }

    public void Release(string holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        if (_holders.Remove(holder))
        {
            Apply();
        }
    }

    private void Apply()
    {
        if (_activity?.Window is not { } window)
        {
            return;
        }

        if (_holders.Count > 0)
        {
            window.AddFlags(WindowManagerFlags.KeepScreenOn);
        }
        else
        {
            window.ClearFlags(WindowManagerFlags.KeepScreenOn);
        }
    }
}
