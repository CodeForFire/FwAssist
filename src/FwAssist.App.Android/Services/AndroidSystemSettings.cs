using System.Diagnostics.CodeAnalysis;
using Android.Content;
using Android.Provider;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Opens Android's own settings: this app's page, where a refused permission is granted, and the
/// location settings. Both are fixed pages named by the platform; needs no permission.
/// </summary>
internal sealed class AndroidSystemSettings : ISystemSettings
{
    private readonly Context _context;

    public AndroidSystemSettings(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public bool OpenAppSettings()
    {
        using var app = global::Android.Net.Uri.FromParts("package", _context.PackageName, null);
        using var intent = new Intent(Settings.ActionApplicationDetailsSettings, app);
        return Start(intent);
    }

    public bool OpenLocationSettings()
    {
        using var intent = new Intent(Settings.ActionLocationSourceSettings);
        return Start(intent);
    }

    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "A device without the settings page, or one that refuses, is an exception here; it surfaces as the helper's status through the false return.")]
    private bool Start(Intent intent)
    {
        try
        {
            // The application context has no task of its own to start the settings in.
            intent.AddFlags(ActivityFlags.NewTask);
            _context.StartActivity(intent);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
