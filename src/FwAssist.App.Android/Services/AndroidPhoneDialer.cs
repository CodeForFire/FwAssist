using Android.Content;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Opens the phone's dialer with a number filled in, through <c>ACTION_DIAL</c>: the user still
/// presses call, so it needs no permission (#199).
/// </summary>
internal sealed class AndroidPhoneDialer : IPhoneDialer
{
    private readonly Context _context;

    public AndroidPhoneDialer(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public bool TryDial(Uri telUri)
    {
        ArgumentNullException.ThrowIfNull(telUri);

        // TelUri builds what comes here; anything else never reaches an intent.
        if (!string.Equals(telUri.Scheme, "tel", StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            using var target = global::Android.Net.Uri.Parse(telUri.OriginalString);
            using var intent = new Intent(Intent.ActionDial, target);

            // The application context has no task of its own to start the dialer in.
            intent.AddFlags(ActivityFlags.NewTask);
            _context.StartActivity(intent);
            return true;
        }
        catch (ActivityNotFoundException)
        {
            // A tablet without telephony: the false return surfaces as the view model's German status.
            return false;
        }
    }
}
