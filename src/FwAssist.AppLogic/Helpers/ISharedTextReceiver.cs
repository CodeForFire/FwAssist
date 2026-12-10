namespace FwAssist.AppLogic.Helpers;

/// <summary>
/// A helper's view model that takes text another app shared with FwAssist. The text is hostile
/// input: the receiver decides whether it is usable, shows the outcome as its own status and never
/// throws. An empty text means the shell refused it: it was blank or too long.
/// </summary>
public interface ISharedTextReceiver
{
    /// <summary>Takes the shared <paramref name="text"/>; it never acts on it without the user's tap.</summary>
    void ReceiveSharedText(string text);
}
