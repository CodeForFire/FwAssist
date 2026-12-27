namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>The hose from one pump to the next, or from the last one to the Wasserabgabe.</summary>
/// <param name="Nummer">The number of the pump it starts at; 1 stands at the Wasserentnahme.</param>
/// <param name="Von">Where that pump stands, in metres from the Wasserentnahme.</param>
/// <param name="Bis">Where the section ends.</param>
/// <param name="Hoehe">How much higher the end lies, in metres; negative downhill.</param>
/// <param name="Reibung">The pressure lost to friction, in bar.</param>
/// <param name="Enddruck">The pressure left at the end, in bar.</param>
/// <param name="NiedrigsterDruck">The lowest pressure on the way, at a hilltop or at the end.</param>
/// <param name="NiedrigsterBei">Where that is, in metres from the Wasserentnahme.</param>
/// <param name="HoechsterDruck">The highest pressure on the way while water flows: the Ausgangsdruck, or more downhill.</param>
/// <param name="Ruhedruck">
/// The highest pressure on the way while the water stands and the pump still gives its Ausgangsdruck:
/// without friction, so never less than <paramref name="HoechsterDruck"/>.
/// </param>
/// <param name="Schlaeuche">The Schläuche for all lines.</param>
public sealed record Abschnitt(
    int Nummer,
    int Von,
    int Bis,
    decimal Hoehe,
    decimal Reibung,
    decimal Enddruck,
    decimal NiedrigsterDruck,
    int NiedrigsterBei,
    decimal HoechsterDruck,
    decimal Ruhedruck,
    int Schlaeuche)
{
    public int Laenge => Bis - Von;
}
