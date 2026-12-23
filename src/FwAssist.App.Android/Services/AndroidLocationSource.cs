using Android;
using Android.Content;
using Android.Content.PM;
using Android.Locations;
using Android.Runtime;
using FwAssist.AppLogic.Services.Location;
using FwAssist.Core.Map;
using Location = Android.Locations.Location;

namespace FwAssist.App.Android.Services;

/// <summary>
/// The phone's position from the platform's <see cref="LocationManager"/>, GPS and network, only
/// while the Richtungspfeil runs and the app is in the foreground. The fixes go to the one caller
/// and nowhere else: nothing is stored, nothing is sent.
/// </summary>
internal sealed class AndroidLocationSource : Java.Lang.Object, ILocationSource, ILocationListener
{
    /// <summary>The request code MainActivity hands back in OnRequestPermissionsResult.</summary>
    public const int PermissionRequestCode = 4201;

    // How often to ask for a fix, in milliseconds; walking speed needs no more.
    private const long Interval = 1000;

    // A platform fix older than this, in milliseconds, is no use as a first position.
    private const long FreshEnough = 30_000;

    // A less accurate fix (the network's) does not replace a better one (the GPS's) younger than this.
    private static readonly TimeSpan KeepBetterFor = TimeSpan.FromSeconds(5);

    private static readonly string[] Permissions = [Manifest.Permission.AccessFineLocation, Manifest.Permission.AccessCoarseLocation];

    private readonly Context _context;
    private readonly TimeProvider _time;
    private TaskCompletionSource<bool>? _permission;
    private bool _running;
    private bool _paused;

    public AndroidLocationSource(Context context, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(time);
        _context = context;
        _time = time;
    }

    public event EventHandler<GeoFixEventArgs>? FixChanged;

    /// <summary>The activity that can show the permission dialog; MainActivity sets it on every create.</summary>
    public Activity? Activity { get; set; }

    public bool IsGranted => HasPermission();

    /// <summary>
    /// Refused once, and Android would still show its dialog: it then wants the reason said first.
    /// False before the first request and after a refusal for good.
    /// </summary>
    public bool NeedsExplanation =>
        !HasPermission() && Activity is { } activity && Permissions.Any(activity.ShouldShowRequestPermissionRationale);

    /// <summary>The user chose "ungefähr" in the permission dialog: fixes come, a kilometre or two off.</summary>
    public bool IsApproximate => HasPermission() && !HasFine();

    /// <summary>The last fix handed out, for the compass's declination; null before the first.</summary>
    public GeoFix? Last { get; private set; }

    private LocationManager? Manager => _context.GetSystemService(Context.LocationService) as LocationManager;

    public async Task<LocationAccess> StartAsync(CancellationToken cancellationToken = default)
    {
        if (!HasPermission())
        {
            if (Activity is not { } activity)
            {
                return LocationAccess.Denied;
            }

            _permission?.TrySetResult(false);
            var pending = new TaskCompletionSource<bool>();
            _permission = pending;
            activity.RequestPermissions(Permissions, PermissionRequestCode);
            using (cancellationToken.Register(() => pending.TrySetCanceled(cancellationToken)))
            {
                if (!await pending.Task)
                {
                    return LocationAccess.Denied;
                }
            }
        }

        if (Manager is not { } manager || EnabledProviders(manager).Count == 0)
        {
            return LocationAccess.SwitchedOff;
        }

        _running = true;
        if (!_paused)
        {
            Request(manager);
        }

        return LocationAccess.Granted;
    }

    public void Stop()
    {
        _running = false;
        Manager?.RemoveUpdates(this);
    }

    /// <summary>The app went to the background: the GPS stops until it comes back.</summary>
    public void Pause()
    {
        _paused = true;
        if (_running)
        {
            Manager?.RemoveUpdates(this);
        }
    }

    /// <summary>The app is in the foreground again: a running Richtungspfeil gets fixes again.</summary>
    public void Resume()
    {
        _paused = false;
        if (_running && Manager is { } manager && HasPermission())
        {
            Request(manager);
        }
    }

    /// <summary>The answer to the permission dialog, handed on by MainActivity.</summary>
    public void OnPermissionResult(int requestCode, Permission[] grantResults)
    {
        ArgumentNullException.ThrowIfNull(grantResults);
        if (requestCode != PermissionRequestCode)
        {
            return;
        }

        var pending = _permission;
        _permission = null;
        pending?.TrySetResult(grantResults.Any(r => r == Permission.Granted));
    }

    public void OnLocationChanged(Location location)
    {
        ArgumentNullException.ThrowIfNull(location);
        Deliver(location, TimeSpan.Zero, isEarlier: false);
    }

    public void OnProviderDisabled(string provider)
    {
        // Nothing to do: the other provider, if any, keeps sending fixes, and with none the
        // Richtungspfeil reports the signal lost once the last fix is old.
    }

    public void OnProviderEnabled(string provider)
    {
        // Nothing to do: RequestLocationUpdates was made for every provider enabled at the start.
    }

    public void OnStatusChanged(string? provider, [GeneratedEnum] Availability status, Bundle? extras)
    {
        // Deprecated by Android and never called from API 29 on; a fix's age says the same.
    }

    private bool HasPermission() =>
        Permissions.Any(p => _context.CheckSelfPermission(p) == Permission.Granted);

    private bool HasFine() => _context.CheckSelfPermission(Manifest.Permission.AccessFineLocation) == Permission.Granted;

    // Hands a fix on; one taken age ago counts as less accurate by the way walked since.
    private void Deliver(Location location, TimeSpan age, bool isEarlier)
    {
        if (GeoPoint.TryCreate(location.Latitude, location.Longitude) is not { } position)
        {
            return;
        }

        var accuracy = GeoFix.AccuracyAfter(location.HasAccuracy ? location.Accuracy : 50.0, age);
        var now = _time.GetUtcNow();
        if (Last is { } last && accuracy > last.AccuracyMetres && now - last.Time < KeepBetterFor)
        {
            return;
        }

        var fix = new GeoFix(position, accuracy, now, isEarlier);
        Last = fix;
        FixChanged?.Invoke(this, new GeoFixEventArgs(fix));
    }

    // Before Android 12 the GPS provider throws for an app that holds only the approximate
    // permission; from 12 on it hands out blurred fixes instead.
    private List<string> EnabledProviders(LocationManager manager) =>
        new[] { LocationManager.GpsProvider, LocationManager.NetworkProvider }
            .Where(p => manager.IsProviderEnabled(p))
            .Where(p => !string.Equals(p, LocationManager.GpsProvider, StringComparison.Ordinal) || HasFine() || OperatingSystem.IsAndroidVersionAtLeast(31))
            .ToList();

    // Asks every enabled provider for fixes on the main looper, so they arrive on the UI thread,
    // and hands out a recent last-known position at once so the arrow need not wait for the GPS.
    private void Request(LocationManager manager)
    {
        foreach (var provider in EnabledProviders(manager))
        {
            manager.RequestLocationUpdates(provider, Interval, 0f, this);
            if (manager.GetLastKnownLocation(provider) is not { } known)
            {
                continue;
            }

            var age = Java.Lang.JavaSystem.CurrentTimeMillis() - known.Time;
            if (age < FreshEnough)
            {
                // The phone may have been carried out of the building since: the circle says so,
                // and MEIN STANDORT waits for a fix taken now.
                Deliver(known, TimeSpan.FromMilliseconds(age), isEarlier: true);
            }
        }
    }
}
