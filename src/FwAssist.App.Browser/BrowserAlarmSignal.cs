using System.Runtime.InteropServices.JavaScript;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Browser;

/// <summary>
/// The Android app's two-tone alarm through Web Audio, over and over until it is stopped. Limits on
/// iOS Safari: there is no vibration; the volume is the one for media, not for alarms; it is asked to
/// sound on a silent phone too, which Safari can from iOS 16.4 on; in the background it is quiet, as
/// on Android, and goes on when the app comes back, at the latest with the next tap.
/// </summary>
internal sealed partial class BrowserAlarmSignal : IAlarmSignal
{
    public void Start() => SetAlarm(true);

    public void Stop() => SetAlarm(false);

    [JSImport("setAlarm", BrowserServicesModule.Name)]
    private static partial void SetAlarm(bool wanted);
}
