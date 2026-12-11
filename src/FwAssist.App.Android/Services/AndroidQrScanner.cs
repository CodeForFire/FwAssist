using Android;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.Content;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Reads a Wehr's QR code with FwAssist's own scanner screen, <see cref="ScanActivity"/>. Asks for the
/// camera the first time, starts the screen for a result and hands its text back. One per process,
/// like the shell; MainActivity sets <see cref="Activity"/> on every create and passes the permission
/// answer and the screen's result on.
/// </summary>
internal sealed class AndroidQrScanner : IQrScanner
{
    /// <summary>The request code MainActivity hands back in OnRequestPermissionsResult.</summary>
    public const int PermissionRequestCode = 4202;

    /// <summary>The request code MainActivity hands back in OnActivityResult.</summary>
    public const int ScanRequestCode = 4203;

    private const string Refused = "Ohne Kamera-Freigabe kein Scannen. Den Link bitte von Hand eintragen.";
    private const string NoCamera = "Der QR-Scanner kann die Kamera nicht öffnen. Den Link bitte von Hand eintragen.";

    private TaskCompletionSource<bool?>? _permission;
    private TaskCompletionSource<string?>? _scan;

    /// <summary>The activity that asks for the camera and starts the scanner; set on every create.</summary>
    public Activity? Activity { get; set; }

    public async Task<string?> ScanAsync(CancellationToken cancellationToken = default)
    {
        // One scanner at a time: a second tap while the first is open counts as backed out.
        if (_permission is not null || _scan is not null || Activity is not { } activity)
        {
            return null;
        }

        if (activity.PackageManager?.HasSystemFeature(PackageManager.FeatureCameraAny) is not true)
        {
            throw new QrScannerUnavailableException(NoCamera, canRetry: false);
        }

        if (ContextCompat.CheckSelfPermission(activity, Manifest.Permission.Camera) != Permission.Granted)
        {
            var asked = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _permission = asked;
            bool? granted;
            try
            {
                activity.RequestPermissions([Manifest.Permission.Camera], PermissionRequestCode);
                using (cancellationToken.Register(() => asked.TrySetCanceled(cancellationToken)))
                {
                    granted = await asked.Task;
                }
            }
            finally
            {
                if (ReferenceEquals(_permission, asked))
                {
                    _permission = null;
                }
            }

            switch (granted)
            {
                case null:
                    // The dialog was dismissed without an answer: backed out, not refused.
                    return null;
                case false:
                    throw new QrScannerUnavailableException(Refused, canRetry: true);
            }

            // The activity may have been recreated while the dialog was open.
            if (Activity is not { } current)
            {
                return null;
            }

            activity = current;
        }

        var scan = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _scan = scan;
        try
        {
            using var intent = new Intent(activity, typeof(ScanActivity));
            activity.StartActivityForResult(intent, ScanRequestCode);
            using (cancellationToken.Register(() =>
            {
                if (scan.TrySetCanceled(cancellationToken))
                {
                    Activity?.FinishActivity(ScanRequestCode);
                }
            }))
            {
                return await scan.Task;
            }
        }
        finally
        {
            if (ReferenceEquals(_scan, scan))
            {
                _scan = null;
            }
        }
    }

    /// <summary>The answer to the camera dialog, handed on by MainActivity.</summary>
    public void OnPermissionResult(int requestCode, Permission[] grantResults)
    {
        ArgumentNullException.ThrowIfNull(grantResults);
        if (requestCode != PermissionRequestCode)
        {
            return;
        }

        var pending = _permission;
        _permission = null;
        pending?.TrySetResult(grantResults.Length == 0 ? null : grantResults.Any(r => r == Permission.Granted));
    }

    /// <summary>
    /// The scanner's result, handed on by MainActivity. After the process was killed and recreated
    /// nothing waits for it any more: it is dropped, and the scan counts as backed out.
    /// </summary>
    public void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != ScanRequestCode)
        {
            return;
        }

        var pending = _scan;
        _scan = null;
        if (pending is null)
        {
            return;
        }

        if (resultCode == ScanActivity.ResultNoCamera)
        {
            pending.TrySetException(new QrScannerUnavailableException(NoCamera, canRetry: false));
            return;
        }

        // The camera is there but would not open this time, typically held by another app.
        if (resultCode == ScanActivity.ResultCameraFailed)
        {
            pending.TrySetException(new QrScannerUnavailableException(NoCamera, canRetry: true));
            return;
        }

        pending.TrySetResult(resultCode == Result.Ok ? data?.GetStringExtra(ScanActivity.ExtraText) : null);
    }
}
