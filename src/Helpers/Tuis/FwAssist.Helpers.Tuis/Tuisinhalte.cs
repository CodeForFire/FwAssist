namespace FwAssist.Helpers.Tuis;

/// <summary>
/// What the screen says. Source: Verband der Chemischen Industrie (VCI), TUIS – Transport-Unfall-
/// Informations- und Hilfeleistungssystem, Faltblatt, Stand Mai 2026 (www.tuis.org). The wording
/// is our own and states the flyer's facts in new sentences; only the names and telephone numbers
/// of the Notrufzentralen (page 7) are taken as they stand. The hint above the other Leitstellen
/// is our own guidance, not the flyer's (#205).
/// </summary>
public static class Tuisinhalte
{
    /// <summary>The flyer's date, shown with the source; the numbers are checked against a newer one.</summary>
    public const string Stand = "Mai 2026";

    public const string Einleitung =
        "Transport-Unfall-Informations- und Hilfeleistungssystem der chemisch-pharmazeutischen Industrie. Werkfeuerwehren und Fachleute an etwa 100 Standorten helfen bei Transport-, Produktions- und Lagerunfällen mit Chemikalien, bundesweit und rund um die Uhr.";

    public const string Einsatzleitung =
        "Die Einsatzleitung bleibt bei der Feuerwehr. Der Einsatzleiter entscheidet, ob TUIS gerufen wird.";

    public const string AnfordernEinleitung = "Rund um die Uhr erreichbar. ANRUFEN öffnet die Telefon-App mit der Nummer.";

    /// <summary>Why the other Leitstellen are folded away (#205). The first sentence is our own guidance.</summary>
    public const string WeitereHinweis =
        "Das National Response Center reicht in aller Regel. Jede TUIS-Leitstelle berät selbst oder vermittelt eine passende Werkfeuerwehr. Die 12 weiteren Leitstellen nur bei Bedarf, etwa wenn das National Response Center nicht durchkommt.";

    public const string WeitereZeigen = "WEITERE LEITSTELLEN ZEIGEN (12)";

    public const string WeitereAusblenden = "WEITERE LEITSTELLEN AUSBLENDEN";

    public const string UeberLeitstelleTitel = "AUCH ÜBER DIE LEITSTELLE";

    public const string UeberLeitstelle = "Die Verbindung zu TUIS kann auch über die eigene Leitstelle hergestellt werden.";

    public const string BereithaltenEinleitung =
        "Vor dem Anruf eintragen, beim Durchgeben abhaken. Bleibt nur auf diesem Gerät gespeichert.";

    public const string LoeschenFrage = "Alle Angaben und Haken löschen?";

    /// <summary>Announced once WIRKLICH LÖSCHEN has emptied the form.</summary>
    public const string Geloescht = "Alle Angaben gelöscht.";

    /// <summary>Shown and announced when ANRUFEN finds no dialer, such as on a tablet.</summary>
    public const string KeinTelefon = "Kein Telefon: Nummer bitte selbst wählen.";

    public const string Quelle = "VCI: TUIS, Transport-Unfall-Informations- und Hilfeleistungssystem, Faltblatt, Stand " + Stand;

    public const string SourceNote =
        "Zusammengefasst aus diesem Faltblatt, in eigenen Worten; Namen und Rufnummern wie dort gedruckt. Der VCI hat diese App nicht geprüft oder herausgegeben.";

    /// <summary>The three Stufen, after the flyer's pages 2 and 3.</summary>
    public static IReadOnlyList<Stufe> Stufen { get; } =
    [
        new(
            "1",
            "BERATUNG PER TELEFON",
            "TUIS-Fachleute beraten die Einsatzleitung am Telefon. Die TUIS-Leitstelle berät selbst oder gibt die Anfrage an eine passende Werkfeuerwehr weiter und entscheidet, ob Stufe 2 oder 3 folgt."),
        new(
            "2",
            "BERATUNG AM UNFALLORT",
            "Ein Fachberater kommt zur Einsatzstelle, in besonderen Fällen mit dem Such- und Rettungs\u00ADhubschrauber (SAR) der Bundeswehr."),
        new(
            "3",
            "TECHNISCHE HILFE AM UNFALLORT",
            "Chemie-Werkfeuerwehrleute bringen Spezialgerät und bedienen es, vom Universalflansch bis zur mobilen Chlorabsorptionsanlage."),
    ];

    /// <summary>
    /// BASF's Werkfeuerwehr in Ludwigshafen, Germany's National Response Center in Cefic's ICE
    /// system: always on screen, first (#205).
    /// </summary>
    public static Notrufzentrale NationalResponseCenter { get; } =
        new("BASF SE", "Ludwigshafen · National Response Center", "+49 621 6043333");

    /// <summary>The other Notrufzentralen, in the flyer's order; folded away until asked for.</summary>
    public static IReadOnlyList<Notrufzentrale> WeitereLeitstellen { get; } =
    [
        new("BASF Coatings GmbH", "Münster", "+49 2501 143227"),
        new("BASF InfraService Solutions", "Lausitz", "+49 35752 62112"),
        new("Bayer AG", "Berlin", "+49 30 46814208"),
        new("Currenta", "Leverkusen, Dormagen, Krefeld", "+49 214 260599300"),
        new("Dow Deutschland", "Stade", "+49 4141 3679"),
        new("Werkfeuerwehr Chemiepark Marl", "Marl", "+49 2365 492232"),
        new("Henkel AG & Co. KGaA", "Düsseldorf", "+49 211 7973350"),
        new("InfraLeuna GmbH", "Leuna", "+49 3461 434333"),
        new("InfraServ Gendorf", "Burgkirchen an der Alz", "+49 8679 72222"),
        new("Infraserv Höchst", "Frankfurt am Main", "+49 69 3056418"),
        new("Merck KGaA", "Darmstadt", "+49 6151 722440"),
        new("Wacker Chemie AG", "Burghausen", "+49 8677 832222"),
    ];

    /// <summary>The items of the BEREITHALTEN form, in the order they are passed on.</summary>
    public static IReadOnlyList<Angabe> Angaben { get; } = Enum.GetValues<Angabe>();

    /// <summary>The label above an item's field, and its screen reader name.</summary>
    public static string Label(Angabe angabe) => angabe switch
    {
        Angabe.UnNummer => "UN-Nummer",
        Angabe.Gefahrnummer => "Gefahrnummer",
        Angabe.Stoff => "Stoffname, wenn bekannt",
        Angabe.Menge => "Menge und Behälter",
        Angabe.Austritt => "Was tritt aus oder brennt?",
        Angabe.LageWetter => "Lage und Wetter, Windrichtung",
        Angabe.Personen => "Betroffene Personen",
        Angabe.Rueckruf => "Rückrufnummer der Einsatzleitung",
        _ => throw new ArgumentOutOfRangeException(nameof(angabe), angabe, null),
    };

    /// <summary>
    /// Whether the field opens the digit keypad. Not the Gefahrnummer: it can start with an X.
    /// </summary>
    public static bool IsZiffern(Angabe angabe) => angabe is Angabe.UnNummer or Angabe.Rueckruf;
}
