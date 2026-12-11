namespace FwAssist.AppLogic.Services;

/// <summary>
/// Thrown by <see cref="IQrScanner"/> when no scan can run. <see cref="Exception.Message"/> is the German
/// text the member reads, and says to type the link by hand.
/// </summary>
public sealed class QrScannerUnavailableException : Exception
{
    public QrScannerUnavailableException()
    {
    }

    public QrScannerUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>The member refused the camera permission; they may agree on the next try, so the button stays.</summary>
    public QrScannerUnavailableException(string message, bool permissionRefused)
        : base(message)
    {
        PermissionRefused = permissionRefused;
    }

    /// <summary>True when the camera permission was refused rather than the camera being unusable.</summary>
    public bool PermissionRefused { get; }

    public QrScannerUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
