namespace FwAssist.AppLogic.Services;

/// <summary>
/// Says something through the phone's screen reader (TalkBack) that changed without the user
/// touching it: a result, an error, a status. Avalonia's Android backend passes on neither
/// <c>AutomationProperties.LiveSetting</c> nor a live region for anything but a text box, so a view
/// cannot do this by marking a text; the view model says it here (#129).
/// </summary>
public interface IScreenReader
{
    /// <summary>
    /// Speaks <paramref name="text"/> if a screen reader is on, and does nothing otherwise. It
    /// waits a moment first, and a newer text takes the place of one still waiting: a result that
    /// changes with every digit typed is read once, when the typing stops.
    /// <paramref name="atOnce"/> skips the wait, for what is tied to a moment, such as a Zeitmarke.
    /// </summary>
    void Announce(string text, bool atOnce = false);
}
