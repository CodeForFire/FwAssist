namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>Where a recording has its heights from. One drive never mixes two. The names are stored.</summary>
public enum Hoehenquelle
{
    /// <summary>None: calculated as if all were level.</summary>
    Keine,

    /// <summary>The DGM5 of the Kartenpaket, at the position.</summary>
    Kartenpaket,

    /// <summary>The phone's barometer: differences only, which is all that counts.</summary>
    Barometer,
}
