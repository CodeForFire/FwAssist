namespace FwAssist.AppLogic.Services;

/// <summary>
/// Keeps the screen from switching itself off while something on it has to be seen without a
/// touch: the Richtungspfeil on the way to a hydrant, a running Stoppuhr. The screen stays on only
/// while at least one holder wants it and the app is in front; it needs no permission.
/// </summary>
public interface IScreenAwake
{
    /// <summary>
    /// <paramref name="holder"/> wants the screen on from now. Holding twice is holding once.
    /// </summary>
    void Hold(string holder);

    /// <summary>
    /// <paramref name="holder"/> no longer needs the screen. Releasing what is not held does nothing.
    /// </summary>
    void Release(string holder);
}
