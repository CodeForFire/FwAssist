namespace FwAssist.AppLogic.Services;

/// <summary>
/// Small values a helper keeps across a process death, as text. Android kills a background app
/// without warning, so what the user would miss cannot live only in a view model. Keys start with
/// the helper's id, so two helpers cannot collide.
/// </summary>
public interface IHelperSettings
{
    /// <summary>The stored value, or <see langword="null"/> when there is none yet.</summary>
    string? Get(string key);

    void Set(string key, string value);

    /// <summary>
    /// Sets every key in one write, so a process killed in between finds all of them or none: a
    /// Rechner's ZURÜCKSETZEN must not come back half done (#230).
    /// </summary>
    void Set(IReadOnlyList<KeyValuePair<string, string>> values);

    /// <summary>
    /// Sets every key in one write, as <see cref="Set(IReadOnlyList{KeyValuePair{string, string}})"/>
    /// does, and waits until it is stored. <see langword="false"/> when it could not be. This holds
    /// up the calling thread, so it is for a one-time move that must not lose a value (#237) or a
    /// single tap the crew acts on at once (#304), never for what is typed.
    /// </summary>
    bool TrySetNow(IReadOnlyList<KeyValuePair<string, string>> values);
}
