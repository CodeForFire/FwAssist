namespace FwAssist.Helpers.Stoppuhr;

/// <summary>
/// The Höchstzeiten of the Bavarian Leistungsprüfungen (#99), from the Richtlinien of the Staatliche
/// Feuerwehrschulen Bayern:
/// <list type="bullet">
/// <item>LÖ: Leistungsprüfung „Die Gruppe im Löscheinsatz“, Richtlinie Bayern 03-001, Stand 2010
/// mit redaktionellen Änderungen 2013. Höchstzeit 190 s (Variante I, 13), 240 s (Variante II, 14),
/// 300 s (Variante III, 15). The Zeitnehmer starts with the word „…fertig!“ of the Einsatzbefehl.</item>
/// <item>THL: Leistungsprüfung „Die Gruppe im Hilfeleistungseinsatz“, Richtlinie Bayern 03-002,
/// Ausgabe 2010. Höchstzeit 300 s (Aufbau A, 12.3), 240 s (Aufbau B, 13.3). The Zeitnehmer starts
/// with the word „Absitzen!“.</item>
/// </list>
/// In both, the Zeitnehmer makes a Zeitansage at every full minute up to the Höchstzeit, and a group
/// over the Höchstzeit has not passed, however well it worked (2.3). Those Zeitansagen are the marks.
/// The Richtlinien add or take off seconds for some set-ups, such as 10 s for every further B-Länge;
/// a user enters such a time under EIGENE.
/// </summary>
public static class Leistungspruefung
{
    public const string Zeitansage = "Zeitansage";

    public const string Abweichungen =
        "Weicht die Höchstzeit nach der Richtlinie ab, z. B. 10 s mehr je weitere B-Länge: unter EIGENE eintragen.";

    private const string Loescheinsatz =
        "Richtlinie Bayern „Leistungsprüfung Die Gruppe im Löscheinsatz“ (03-001), Stand 2010 mit redaktionellen Änderungen 2013";

    private const string Hilfeleistung =
        "Richtlinie Bayern „Leistungsprüfung Die Gruppe im Hilfeleistungseinsatz“ (03-002), Ausgabe 2010";

    private const string StartLoescheinsatz = "Uhr starten beim Wort „…fertig!“ von „Zum Einsatz fertig!“";

    private const string StartHilfeleistung = "Uhr starten beim Kommando „Absitzen!“";

    public static IReadOnlyList<Zeitvorgabe> Vorgaben { get; } =
    [
        Vorgabe("lp-brand-1", "BRAND I", "LP Brand, Variante I: Außenangriff, Wasser aus Hydranten", 190, StartLoescheinsatz, Loescheinsatz + ", Abschnitt 13"),
        Vorgabe("lp-brand-2", "BRAND II", "LP Brand, Variante II: Außenangriff, Wasser mit Saugleitung", 240, StartLoescheinsatz, Loescheinsatz + ", Abschnitt 14"),
        Vorgabe("lp-brand-3", "BRAND III", "LP Brand, Variante III: Innenangriff, Wasser aus Hydranten", 300, StartLoescheinsatz, Loescheinsatz + ", Abschnitt 15"),
        Vorgabe("lp-thl-a", "THL A", "LP THL, Aufbau A: Fahrzeuge nach früherer Norm, z. B. LF 16 mit RW", 300, StartHilfeleistung, Hilfeleistung + ", Abschnitt 12.3"),
        Vorgabe("lp-thl-b", "THL B", "LP THL, Aufbau B: Fahrzeuge nach aktueller Norm, z. B. HLF 20", 240, StartHilfeleistung, Hilfeleistung + ", Abschnitt 13.3"),
    ];

    // A Zeitansage at every full minute up to and including the Höchstzeit: 60, 120 and 180 s for 190 s.
    private static Zeitvorgabe Vorgabe(string id, string label, string title, int hoechstzeitSeconds, string start, string source)
    {
        // Stryker disable once Arithmetic,Boolean : runs only in the static initializer of Vorgaben, before a mutant is switched on; LeistungspruefungTests pins every Vorgabe's marks, and that they read in seconds.
        var marken = Enumerable.Range(1, hoechstzeitSeconds / 60)
            .Select(minute => new Zeitmarke(TimeSpan.FromMinutes(minute), Zeitansage, InSekunden: true))
            .ToList();
        return new Zeitvorgabe(id, label, title, TimeSpan.FromSeconds(hoechstzeitSeconds), marken, start, source);
    }
}
