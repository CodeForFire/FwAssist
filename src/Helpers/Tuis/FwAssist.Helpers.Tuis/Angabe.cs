namespace FwAssist.Helpers.Tuis;

/// <summary>
/// One item of the BEREITHALTEN form. The names are part of the stored keys, so a value is never
/// renamed: that would lose what a user typed during an Einsatz.
/// </summary>
public enum Angabe
{
    UnNummer,
    Gefahrnummer,
    Stoff,
    Menge,
    Austritt,
    LageWetter,
    Personen,
    Rueckruf,
}
