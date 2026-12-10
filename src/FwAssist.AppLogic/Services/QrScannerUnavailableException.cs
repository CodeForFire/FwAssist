namespace FwAssist.AppLogic.Services;

/// <summary>Thrown by <see cref="IQrScanner"/> when no scanner can run here, e.g. without Google Play services.</summary>
public sealed class QrScannerUnavailableException : Exception
{
    public QrScannerUnavailableException()
    {
    }

    public QrScannerUnavailableException(string message)
        : base(message)
    {
    }

    public QrScannerUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
