namespace FwAssist.Helpers.Tuis;

/// <summary>The Leitstelle of a TUIS member company, available around the clock.</summary>
/// <param name="Name">The company or Werkfeuerwehr.</param>
/// <param name="Ort">Where it is, as the flyer gives it.</param>
/// <param name="Nummer">Its number as printed, the area code's brackets left out so <c>TelUri</c> takes it.</param>
public sealed record Notrufzentrale(string Name, string Ort, string Nummer)
{
    /// <summary>What a screen reader hears for its ANRUFEN button.</summary>
    public string AnrufenName => Name + " anrufen, " + Nummer;
}
