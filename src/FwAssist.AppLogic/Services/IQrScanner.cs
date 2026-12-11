namespace FwAssist.AppLogic.Services;

/// <summary>Reads one QR code with the phone's camera.</summary>
public interface IQrScanner
{
    /// <summary>
    /// Shows the scanner and returns the text of the code it read, or null when the member backed out.
    /// </summary>
    /// <exception cref="QrScannerUnavailableException">No scanner can run on this device.</exception>
    Task<string?> ScanAsync(CancellationToken cancellationToken = default);
}
