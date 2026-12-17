namespace FwAssist.AppLogic.Services;

/// <summary>
/// Opens the phone's dialer with a number filled in; the user still presses call, so it needs no
/// permission (#199). Only <see cref="TelUri"/> builds what it is given.
/// </summary>
public interface IPhoneDialer
{
    /// <summary>
    /// Opens the dialer at <paramref name="telUri"/>, a <c>tel:</c> URI. Returns
    /// <see langword="false"/> when the device has none, such as a tablet without telephony.
    /// </summary>
    bool TryDial(Uri telUri);
}
