using FwAssist.AppLogic.Services.Location;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>An air pressure sensor a test sets by hand.</summary>
internal sealed class FakeBarometer : IBarometer
{
    public event EventHandler<PressureEventArgs>? PressureChanged;

    public bool Exists { get; set; } = true;

    public bool IsRunning { get; private set; }

    public bool Start() => IsRunning = Exists;

    public void Stop() => IsRunning = false;

    /// <summary>A steady reading: as many of the same as the smoothing needs to follow.</summary>
    public void Settle(double hectopascal)
    {
        for (var i = 0; IsRunning && i < 60; i++)
        {
            PressureChanged?.Invoke(this, new PressureEventArgs(hectopascal));
        }
    }
}
