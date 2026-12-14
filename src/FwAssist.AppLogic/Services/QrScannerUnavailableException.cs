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

    /// <summary>
    /// This scan could not run, but the next one may: the member refused the camera permission and may
    /// agree next time, or the camera was busy. The button stays.
    /// </summary>
    public QrScannerUnavailableException(string message, bool canRetry)
        : base(message)
    {
        CanRetry = canRetry;
    }

    public QrScannerUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// True when another try may work (the permission refused, the camera busy); false when this device
    /// cannot scan at all, such as one without a camera.
    /// </summary>
    public bool CanRetry { get; }
}
