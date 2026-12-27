using System.Runtime.InteropServices.JavaScript;
using Avalonia.Threading;
using FwAssist.AppLogic.Services.Location;

namespace FwAssist.App.Browser;

/// <summary>
/// The heading from the <c>deviceorientation</c> events: <c>webkitCompassHeading</c> on iOS,
/// <c>deviceorientationabsolute</c> elsewhere, turned by how the screen is rotated. Limits: it is
/// magnetic north, about 3° off true north in Germany, as the browser has no declination; iOS asks
/// for a permission that only a tap can request, so the readings may start only with the next tap,
/// and after a refusal none arrive.
/// </summary>
internal sealed partial class BrowserCompass : ICompass
{
    private readonly HeadingSmoother _smoother = new();
    private bool _running;

    public event EventHandler<HeadingEventArgs>? HeadingChanged;

    public bool Start()
    {
        _smoother.Reset();
        _running = StartReadings(OnHeading);
        return _running;
    }

    public void Stop()
    {
        _running = false;
        StopReadings();
    }

    private void OnHeading(double heading) => Dispatcher.UIThread.Post(() =>
    {
        if (_running && double.IsFinite(heading))
        {
            HeadingChanged?.Invoke(this, new HeadingEventArgs(_smoother.Add(heading)));
        }
    });

    [JSImport("startCompass", BrowserServicesModule.Name)]
    private static partial bool StartReadings([JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> onHeading);

    [JSImport("stopCompass", BrowserServicesModule.Name)]
    private static partial void StopReadings();
}
