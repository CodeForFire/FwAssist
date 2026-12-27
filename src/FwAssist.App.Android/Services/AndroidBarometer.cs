using Android.Content;
using Android.Hardware;
using Android.Runtime;
using FwAssist.AppLogic.Services.Location;

namespace FwAssist.App.Android.Services;

/// <summary>
/// The air pressure sensor, which many phones have. It needs no permission. Runs only while a
/// Schlauchstrecke is recorded without heights from a Kartenpaket and the app is in the foreground.
/// </summary>
internal sealed class AndroidBarometer : Java.Lang.Object, IBarometer, ISensorEventListener
{
    private readonly Context _context;
    private bool _running;
    private bool _paused;

    public AndroidBarometer(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public event EventHandler<PressureEventArgs>? PressureChanged;

    private SensorManager? Manager => _context.GetSystemService(Context.SensorService) as SensorManager;

    public bool Start()
    {
        if (Manager?.GetDefaultSensor(SensorType.Pressure) is null)
        {
            return false;
        }

        _running = true;
        if (!_paused)
        {
            Register();
        }

        return true;
    }

    public void Stop()
    {
        _running = false;
        Manager?.UnregisterListener(this);
    }

    /// <summary>The app went to the background: the sensor stops until it comes back.</summary>
    public void Pause()
    {
        _paused = true;
        if (_running)
        {
            Manager?.UnregisterListener(this);
        }
    }

    /// <summary>The app is in the foreground again.</summary>
    public void Resume()
    {
        _paused = false;
        if (_running)
        {
            Register();
        }
    }

    public void OnSensorChanged(SensorEvent? e)
    {
        if (e?.Values is { Count: > 0 } values && values[0] > 0)
        {
            PressureChanged?.Invoke(this, new PressureEventArgs(values[0]));
        }
    }

    public void OnAccuracyChanged(Sensor? sensor, [GeneratedEnum] SensorStatus accuracy)
    {
        // Only differences within one drive are used, so an uncalibrated sensor serves as well.
    }

    private void Register()
    {
        if (Manager is { } manager && manager.GetDefaultSensor(SensorType.Pressure) is { } sensor)
        {
            manager.UnregisterListener(this);
            manager.RegisterListener(this, sensor, SensorDelay.Normal);
        }
    }
}
