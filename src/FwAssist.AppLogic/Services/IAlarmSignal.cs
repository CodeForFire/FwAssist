namespace FwAssist.AppLogic.Services;

/// <summary>
/// An alarm that sounds and vibrates until it is stopped, for something the user must not miss while
/// driving, such as the place of a Verstärkerpumpe (#14). Unlike <see cref="IAttentionSignal"/> it
/// uses the phone's alarm volume, so it is heard on a phone set to silent too.
/// </summary>
public interface IAlarmSignal
{
    /// <summary>Starts the alarm and returns at once. Starting one that runs changes nothing.</summary>
    void Start();

    /// <summary>Ends the alarm. Stopping twice does nothing.</summary>
    void Stop();
}
