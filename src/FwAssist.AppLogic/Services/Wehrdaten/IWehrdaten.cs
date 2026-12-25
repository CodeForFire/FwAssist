namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>
/// What a helper reads of the Wehrdaten (#210): per Wehr on the shelf, the parsed data of each kind.
/// The data comes from the Wehr's Dokumente share; a helper never writes it.
/// </summary>
public interface IWehrdaten
{
    /// <summary>Raised after the data of any Wehr may have changed: a sync, an added or a removed Wehr.</summary>
    event EventHandler? Changed;

    /// <summary>The Kontaktliste of every Wehr that has one, in the shelf's order of the Wehren.</summary>
    IReadOnlyList<WehrKontakte> Kontakte { get; }

    /// <summary>
    /// What Dokumente › QUELLE says about the Wehrdaten of the Wehr <paramref name="wehrId"/>:
    /// „Wehrdaten: 42 Kontakte (Stand 01.12.2026)“, the message of a refused file, or both on two
    /// lines. Null when the Wehr has none and nothing was refused.
    /// </summary>
    string? StatusOf(string wehrId);
}
