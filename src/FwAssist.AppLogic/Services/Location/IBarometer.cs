namespace FwAssist.AppLogic.Services.Location;

/// <summary>The phone's air pressure sensor, only while something has started it.</summary>
public interface IBarometer
{
    /// <summary>A new reading. Raised on the UI thread.</summary>
    event EventHandler<PressureEventArgs>? PressureChanged;

    /// <summary>Starts the readings; false when the phone has no barometer.</summary>
    bool Start();

    /// <summary>Stops the readings. Stopping twice does nothing.</summary>
    void Stop();
}
