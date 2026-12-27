namespace FwAssist.AppLogic.Services.Location;

/// <summary>A new air pressure from <see cref="IBarometer.PressureChanged"/>.</summary>
public sealed class PressureEventArgs(double hectopascal) : EventArgs
{
    public double Hectopascal { get; } = hectopascal;
}
