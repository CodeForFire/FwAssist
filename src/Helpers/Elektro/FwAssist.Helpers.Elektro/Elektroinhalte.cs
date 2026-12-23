using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Elektro;

/// <summary>
/// What the screen says (#245), one list of sections per tab. The wording is our own and restates
/// the sources' rules; every section names its source on screen. DIN VDE 0132 leads, the standard
/// the Feuerwehr follows at electrical systems. DGUV information sheets, the Merkblatt on
/// Solarstromspeicher, the AGBF/DFV recommendation on Lithium-Ionen-Speicher and the Bavarian
/// brandwacht (Bayernwerk) fill in.
/// <para>A number and its unit are joined by a no-break space, so a phone never wraps them apart.</para>
/// </summary>
public static class Elektroinhalte
{
    /// <summary>The no-break space between a number and its unit.</summary>
    public const string Nbsp = "\u00A0";

    public const string Vde0132 = "DIN VDE" + Nbsp + "0132";

    public const string Vde0105 = "DIN VDE" + Nbsp + "0105-100";

    public const string Vde0105Bahn = "DIN VDE" + Nbsp + "0105-103";

    public const string Dguv203 = "DGUV" + Nbsp + "203-052";

    public const string Dguv205018 = "DGUV" + Nbsp + "205-018";

    public const string Dguv205019 = "DGUV" + Nbsp + "205-019";

    public const string Speichermerkblatt = "Merkblatt Solarstromspeicher";

    public const string AgbfDfv = "AGBF/DFV" + Nbsp + "2018";

    public const string Brandwacht = "brandwacht" + Nbsp + "4/2017";

    /// <summary>Every short source name a section may cite, for the tests.</summary>
    public static IReadOnlyList<string> Kurzquellen { get; } =
        [Vde0132, Vde0105, Vde0105Bahn, Dguv203, Dguv205018, Dguv205019, Speichermerkblatt, AgbfDfv, Brandwacht];

    /// <summary>The sources in full, listed under every tab.</summary>
    public static IReadOnlyList<string> Quellen { get; } =
    [
        "DIN VDE 0132 (VDE 0132):2018-07: Brandbekämpfung und technische Hilfeleistung im Bereich elektrischer Anlagen",
        "DIN VDE 0105-100 (VDE 0105-100):2015-10: Betrieb von elektrischen Anlagen, Allgemeine Festlegungen",
        "DIN VDE 0105-103 (VDE 0105-103):2014-10: Betrieb von elektrischen Anlagen, Zusatzfestlegungen für Bahnen",
        "DGUV Information 203-052: Elektrische Gefahren an der Einsatzstelle; Poster „Aufbau Energieversorgungsnetz“, März 2012",
        "DGUV Information 205-018: Einsatz an Photovoltaikanlagen, August 2012",
        "DGUV Information 205-019: Einsatz an Photovoltaikanlagen, Vorgehensweise im Schadensfall, Juni 2012",
        "BSW-Solar, DFV, DGUV u. a.: Einsatz an stationären Lithium-Solarstromspeichern, Merkblatt für Einsatzkräfte, Dezember 2014",
        "AGBF und DFV: Risikoeinschätzung Lithium-Ionen Speichermedien (2018-01), 23.05.2018",
        "brandwacht 4/2017: Gefährlicher Einsatz, Erich Plank, Bayernwerk AG",
    ];

    public const string SourceNote =
        "In eigenen Worten zusammengefasst. Keine dieser Stellen hat diese App geprüft oder herausgegeben. Ersetzt keine Ausbildung.";

    private const string N = Nbsp;

    public static IReadOnlyList<ReferenzAbschnitt> Regeln { get; } =
    [
        new(
            "FÜNF SICHERHEITSREGELN",
            [
                new("1", "Freischalten"),
                new("2", "Gegen Wiedereinschalten sichern"),
                new("3", "Spannungsfreiheit feststellen"),
                new("4", "Erden und kurzschließen"),
                new("5", "Benachbarte, unter Spannung stehende Teile abdecken oder abschranken"),
            ],
            ["In dieser Reihenfolge, durch eine Elektrofachkraft."],
            "Quelle: " + Vde0105 + ", 6.2"),
        new(
            "WER DARF SCHALTEN",
            [
                new("Feuerwehr", "Die in der Hausinstallation üblichen Schaltgeräte: Hauptschalter, Leitungsschutzschalter, Sicherungen"),
                new("Fachkraft", "Alle anderen Schalthandlungen. An einer PV-Anlage am besten eine Elektrofachkraft mit PV-Kenntnissen"),
                new("Betreiber", "Hochspannungsanlagen in abgeschlossenen Betriebsstätten nur mit der verantwortlichen Person des Betreibers betreten"),
            ],
            [],
            "Quelle: " + Dguv205018 + "; " + Vde0132 + ", 5.3.1"),
        new(
            "SO WENIG WIE MÖGLICH ABSCHALTEN",
            [
                ReferenzZeile.Bullet("Nur abschalten, was betroffen oder unmittelbar bedroht ist"),
                ReferenzZeile.Bullet("Sonst fallen Wasserversorgung, Aufzüge, elektrische Tore, die Straßenbeleuchtung oder die Versorgung von Patienten aus"),
                ReferenzZeile.Bullet("Rauchabzug und Sprinkler nicht ohne zwingenden Grund außer Betrieb setzen"),
                ReferenzZeile.Bullet("Aufzüge nicht benutzen, außer Feuerwehraufzügen: der Strom kann ausfallen"),
            ],
            ["Einen Lichtbogen unterbricht im Allgemeinen nur das Ausschalten."],
            "Quelle: " + Vde0132 + ", 5.1.4"),
        new(
            "STROMUNFALL",
            [
                new("NS", "Zuerst spannungsfrei schalten. Geht das nicht: von einem gut isolierten Standort (trockenes Holz, trockene Kleider) wegziehen, nie mit bloßen Händen an die Haut, sondern mit trockenen Decken, Kleidern oder Holzlatten"),
                new("HS", "Nur Elektrofachkräfte und elektrotechnisch unterwiesene Personen greifen ein. Schon die Annäherung an den Verunglückten ist gefährlich"),
                new("Arzt", "Jeder Betroffene muss in ärztliche Behandlung. Herzkammerflimmern kann erst nach mehreren Stunden eintreten"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 8; " + Brandwacht),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Abstand { get; } =
    [
        new(
            "ANNÄHERUNG",
            [
                new("NS", "Bis AC" + N + "1" + N + "000" + N + "V oder DC" + N + "1" + N + "500" + N + "V: 1" + N + "m"),
                new("110" + N + "kV", "Über 1 bis 110" + N + "kV: 3" + N + "m"),
                new("220" + N + "kV", "Über 110 bis 220" + N + "kV: 4" + N + "m"),
                new("380" + N + "kV", "Über 220 bis 380" + N + "kV: 5" + N + "m"),
                new("?", "Spannung unbekannt: 5" + N + "m"),
            ],
            [
                "Dieselben Abstände für Wechsel- und Gleichspannung.",
                "Offensichtlich unbeschädigte Lichtschalter und Steckdosen in frei zugänglichen Räumen brauchen keinen Abstand.",
            ],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "2 und" + N + "3; " + Brandwacht),
        new(
            "GLEICHSPANNUNG",
            [
                ReferenzZeile.Bullet("Gleichspannung führen zum Beispiel PV-Module, Speicher und das Hochvoltsystem eines Elektrofahrzeugs"),
                ReferenzZeile.Bullet("Bis DC" + N + "1" + N + "500" + N + "V gilt sie als Niederspannung: 1" + N + "m"),
            ],
            [],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "1 und" + N + "2"),
        new(
            "BAHN",
            [ReferenzZeile.Bullet("Bei Rettungsarbeiten an der Oberleitung einer Bahn bis 25" + N + "kV: Annäherung bis 1,5" + N + "m")],
            [],
            "Quelle: " + Vde0132 + ", 5.3.4; " + Vde0105Bahn + ", 6.4.302"),
        new(
            "HERABGEFALLENE LEITUNG",
            [
                ReferenzZeile.Bullet("Um eine herabgefallene Leitung steht der Boden unter Spannung: Schrittspannung"),
                ReferenzZeile.Bullet("Lebensgefährlicher Spannungstrichter mit mindestens 20" + N + "m Radius. Mit kleinen Schritten verlassen"),
                ReferenzZeile.Bullet("Werkzeug wie Leiter oder Motorsäge am Ort lassen"),
                ReferenzZeile.Bullet("Absperren, wenn das gefahrlos geht, und den Netzbetreiber sofort verständigen"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 5.3.5; " + Brandwacht,
            new("Spannungstrichter", "Herabgefallene Leitung: Spannungstrichter mit mindestens 20 m Radius, mit kleinen Schritten verlassen")),
        new(
            "DUNKEL HEISST NICHT AUS",
            [
                ReferenzZeile.Bullet("Berührt ein Baum oder ein Gerät die Leitung, ist das ein Erdschluss. Die Leitung wird dabei nicht zwangsläufig abgeschaltet"),
                ReferenzZeile.Bullet("Nach einem Stromausfall schaltet der Netzbetreiber die Leitung abschnittsweise wieder zu, um die Störung zu finden: Versuchsschaltung"),
                ReferenzZeile.Bullet("Gummistiefel, Holz- oder Kunststoffleitern und isoliertes Werkzeug schützen nicht, auch nicht zusammen"),
            ],
            [],
            "Quelle: " + Brandwacht),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Loeschen { get; } =
    [
        new(
            "CM-STRAHLROHR: RICHTWERTE",
            [
                new("N", "Niederspannung: Sprühstrahl 1" + N + "m, Vollstrahl 5" + N + "m"),
                new("H", "Hochspannung: Sprühstrahl 5" + N + "m, Vollstrahl 10" + N + "m"),
            ],
            ["Kurz: N-1-5, H-5-10."],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "4"),
        new(
            "WASSER, CM-STRAHLROHR",
            [
                new("NS", "Sprühstrahl 1" + N + "m, Vollstrahl 5" + N + "m"),
                new("30" + N + "kV", "Sprühstrahl 3" + N + "m, Vollstrahl 5" + N + "m"),
                new("110" + N + "kV", "Sprühstrahl 3" + N + "m, Vollstrahl 6" + N + "m"),
                new("220" + N + "kV", "Sprühstrahl 4" + N + "m, Vollstrahl 7" + N + "m"),
                new("380" + N + "kV", "Sprühstrahl 5" + N + "m, Vollstrahl 8" + N + "m"),
            ],
            [
                "Bei 5" + N + "bar Fließdruck. Möglichst mit Sprühstrahl löschen.",
                "Bis 30" + N + "kV unter Aufsicht einer Elektrofachkraft: Sprühstrahl 2" + N + "m.",
            ],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "5",
            new("Strahlrohrabstand", "Strahlrohrabstände mit CM-Strahlrohr: Niederspannung Sprühstrahl 1 m, Vollstrahl 5 m; Hochspannung 5 m und 10 m")),
        new(
            "ZUSCHLÄGE",
            [
                new("Über 5" + N + "bar", "In Hochspannungsanlagen 2" + N + "m mehr"),
                new("BM", "Nur nach Absprache mit dem Betreiber: mit Mundstück 5" + N + "m mehr, ohne 10" + N + "m mehr"),
                new("Netzmittel", "Nur, wo die Abstände vorher für diese Anlage ermittelt wurden"),
                new("Seewasser", "Dieselben Abstände, aber leitfähige Beläge auf Isolatoren möglich"),
            ],
            [],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "5"),
        new(
            "HOHLSTRAHLROHR",
            [
                ReferenzZeile.Bullet("Nach DIN EN" + N + "15182-2, bis 235" + N + "l/min mit C-Kupplung: in Niederspannung Sprühstrahl 1" + N + "m, Vollstrahl 5" + N + "m"),
                ReferenzZeile.Bullet("In Hochspannung erst nach einer Gefährdungsbeurteilung, ob eine elektrische Prüfung nötig ist"),
            ],
            [],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "5"),
        new(
            "FEUERLÖSCHER",
            [
                new("Wasser", "Geprüft nach DIN EN" + N + "3-7, Abschnitt" + N + "9: Niederspannung 1" + N + "m. Sonst nur spannungsfrei"),
                new("Pulver", "Niederspannung 1" + N + "m. Hochspannung 3 bis 5" + N + "m. Nur mit Zustimmung des Betreibers"),
                new("CO₂", "Niederspannung 1" + N + "m. Hochspannung 3 bis 5" + N + "m"),
            ],
            [
                "Pulver nur in trockenen Anlagen: feuchte Beläge leiten.",
                "CO₂ ab 5" + N + "% gesundheitsgefährdend, ab 8" + N + "% lebensbedrohlich.",
            ],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "5, 7 und" + N + "8"),
        new(
            "SCHAUM",
            [
                new("NS", "Nur in spannungsfreien Anlagenteilen. Druckluftschaum aus dem C-Strahlrohr: Vollstrahl 5" + N + "m"),
                new("HS", "Nur in spannungsfreien Anlagenteilen. Schaum überbrückt die Isolation: Kurzschluss, explosionsartige Zerstörung"),
            ],
            ["Ein Schaumteppich, der ein spannungsführendes Teil berührt, trägt die Spannung bis zur Einsatzkraft."],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "6, Bild" + N + "2",
            new("Schaumteppich", "Schaumteppich trägt die Spannung vom spannungsführenden Teil bis zur Einsatzkraft")),
        new(
            "NACH DEM BRAND",
            [
                ReferenzZeile.Bullet("Metallteile können unter Spannung stehen: Rohrleitungen, Dachrinnen, Drahtzäune"),
                ReferenzZeile.Bullet("Den Brandraum lüften, bevor jemand ohne Atemschutz hineingeht"),
                ReferenzZeile.Bullet("Hochspannungsanlagen gibt nur der Anlagenverantwortliche wieder frei"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 7"),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Freileitung { get; } =
    [
        new(
            "SPANNUNG ABSCHÄTZEN",
            [
                new("NS", "Bis 1" + N + "kV: Mast etwa 8–12" + N + "m, Isolator etwa 0,10" + N + "m"),
                new("MS", "Bis 30" + N + "kV: Mast etwa 10–16" + N + "m, Isolator etwa 0,25" + N + "m"),
                new("110" + N + "kV", "Mast etwa 25–30" + N + "m, Isolator etwa 1,10" + N + "m"),
                new("220" + N + "kV", "Mast etwa 35–75" + N + "m, Isolator etwa 2,30" + N + "m"),
                new("380" + N + "kV", "Mast etwa 35–75" + N + "m, Isolator etwa 3,50" + N + "m"),
            ],
            ["Die Isolatorlänge sagt mehr als die Masthöhe. Beides ist nur ein Anhalt."],
            "Quelle: " + Dguv203 + ", Poster März" + N + "2012",
            new("Freileitungen", "Freileitungen von Niederspannung bis 380 kV: Masthöhe und Isolatorlänge im Vergleich")),
        new(
            "IM ZWEIFEL",
            [
                ReferenzZeile.Bullet("Die Spannung gilt als unbekannt: 5" + N + "m Abstand"),
                ReferenzZeile.Bullet("Sicher weiß es nur der Netzbetreiber. Ihn sofort verständigen"),
            ],
            [],
            "Quelle: " + Brandwacht),
        new(
            "ARBEITEN IN DER NÄHE",
            [
                ReferenzZeile.Bullet("Nahe Freileitungen und Versorgungsanlagen erst arbeiten, wenn der Netzbetreiber schriftlich freigegeben hat"),
                ReferenzZeile.Bullet("Freileitungen und Fahrleitungen können bei einem Einsatz beschädigt werden und herabfallen"),
            ],
            [],
            "Quelle: " + Brandwacht + "; " + Vde0132 + ", 5.3.5"),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> PvSpeicher { get; } =
    [
        new(
            "PV ERKENNEN",
            [
                ReferenzZeile.Bullet("Module auf dem Dach. Auf Flachdächern oft erst von weiter weg zu sehen"),
                ReferenzZeile.Bullet("Hinweisschild am Hausanschlusskasten oder an der Hauptverteilung. Nicht jede Anlage hat eins"),
                ReferenzZeile.Bullet("Ein Übersichtsplan für Einsatzkräfte liegt, wenn es ihn gibt, in der Hausverteilung oder am Einspeisepunkt"),
            ],
            [],
            "Quelle: " + Dguv205018),
        new(
            "PV: WAS UNTER SPANNUNG BLEIBT",
            [
                ReferenzZeile.Bullet("Bei Tageslicht stehen Module und Leitungen bis zum DC-Freischalter unter Spannung, auch nach dem Freischalten"),
                ReferenzZeile.Bullet("Annehmen: bis 1" + N + "000" + N + "V Gleichspannung"),
                ReferenzZeile.Bullet("Seit 07/2006 errichtete Anlagen haben in der Regel einen DC-Freischalter am oder im Wechselrichter"),
                ReferenzZeile.Bullet("Mondlicht oder Scheinwerfer erzeugen keine gefährliche Spannung"),
            ],
            [],
            "Quelle: " + Dguv205018 + "; " + Vde0132 + ", Tabelle" + N + "1",
            new("PvAnlage", "PV-Anlage: von den Modulen bis zum DC-Freischalter bei Tageslicht unter Spannung")),
        new(
            "PV: ABSTAND UND LÖSCHEN",
            [
                new("Abstand", "1" + N + "m zu spannungsführenden Teilen"),
                new("Wasser", "Sprühstrahl 1" + N + "m, Vollstrahl 5" + N + "m"),
                new("Schaum", "Nur in spannungsfreien Anlagenteilen"),
            ],
            [],
            "Quelle: " + Dguv205019 + "; " + Vde0132 + ", Tabelle" + N + "5"),
        new(
            "PV: NIE",
            [
                ReferenzZeile.Bullet("Module betreten"),
                ReferenzZeile.Bullet("Steckverbindungen trennen: im Gleichstromkreis entsteht ein Lichtbogen"),
                ReferenzZeile.Bullet("Module abdecken oder beschäumen, um sie spannungsfrei zu machen. Das gelingt nur durch Freischalten des Gleichstromkreises"),
            ],
            ["Herabfallende Teile: den Trümmerschatten absperren."],
            "Quelle: " + Dguv205018 + "; " + Dguv205019),
        new(
            "SPEICHER: GEFAHREN",
            [
                new("Elektrisch", "Rückspannung in die Hausinstallation, auch wenn sie vom Netz getrennt ist"),
                new("Thermisch", "Extreme Brandausbreitung"),
                new("Chemisch", "Flusssäure und andere giftige Zersetzungsprodukte"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 5.1.5"),
        new(
            "SPEICHER: LÖSCHEN",
            [
                ReferenzZeile.Bullet("Mit Wasser löschen und kühlen. Löschmittelzusätze sind möglich"),
                ReferenzZeile.Bullet("Lange kühlen, mehrere Stunden. Große oder sehr heiße Speicher bis 24" + N + "h"),
                ReferenzZeile.Bullet("Mit der Wärmebildkamera überwachen. Die Wärme im Inneren eines Moduls sieht sie nicht sicher"),
            ],
            [],
            "Quelle: " + Speichermerkblatt + "; " + AgbfDfv),
        new(
            "SPEICHER: SCHUTZ",
            [
                ReferenzZeile.Bullet("Umluftunabhängiger Atemschutz und geschlossene Schutzkleidung"),
                ReferenzZeile.Bullet("Gase mit Sprühwasser niederschlagen, den Raum möglichst schnell ins Freie lüften"),
                ReferenzZeile.Bullet("Kein Hautkontakt mit Elektrolyt oder Zellbestandteilen. Danach mit viel Wasser abspülen, bei Flusssäure Calciumgluconat"),
            ],
            [],
            "Quelle: " + Speichermerkblatt + "; " + Vde0132 + ", 5.1.5"),
        new(
            "ÜBERGABE",
            [
                ReferenzZeile.Bullet("Eine Fachfirma setzt PV-Anlage und Speicher in einen sicheren Zustand"),
                ReferenzZeile.Bullet("Die Einsatzstelle mit Hinweisen zu den verbliebenen Gefahren an den Betreiber übergeben"),
                ReferenzZeile.Bullet("Beschädigte Lithium-Speicher werden nach Gefahrgutrecht (ADR), Sondervorschrift" + N + "661 befördert"),
            ],
            [],
            "Quelle: " + Dguv205019 + "; " + Speichermerkblatt),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> EFahrzeug { get; } =
    [
        new(
            "ERKENNEN",
            [
                ReferenzZeile.Bullet("Hochvoltkabel sind orange"),
                ReferenzZeile.Bullet("Hochvoltbauteile tragen das Warnzeichen für gefährliche elektrische Spannung (IEC" + N + "60417-5036)"),
            ],
            [],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "1",
            new("EFahrzeug", "Elektrofahrzeug: orange Hochvoltkabel, Hochvoltbatterie, 12-Volt-Batterie und Wartungsstecker")),
        new(
            "HOCHVOLTSYSTEM ABSCHALTEN",
            [
                new("1", "12-V- oder 24-V-Batterie abklemmen, oder"),
                new("2", "den Wartungsstecker (Service Disconnect) ziehen, oder"),
                new("3", "die Trennvorrichtung des Herstellers betätigen"),
            ],
            ["Muss jemand aus dem Fahrzeug befreit werden, ist davon auszugehen, dass der Airbag ausgelöst und das Hochvoltsystem abgeschaltet hat. Trotzdem prüfen."],
            "Quelle: " + Vde0132 + ", Tabelle" + N + "1"),
        new(
            "RESTGEFAHR",
            [
                ReferenzZeile.Bullet("Die Hochvoltbatterie selbst bleibt unter Spannung"),
                ReferenzZeile.Bullet("Eine beschädigte Batterie kann noch Stunden später durchgehen"),
                ReferenzZeile.Bullet("Leitungen durchtrennen oder kurzschließen nur zur Rettung von Menschenleben und nur durch eine Elektrofachkraft"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 5.1.5"),
        new(
            "LÖSCHEN",
            [
                ReferenzZeile.Bullet("Mit Wasser. Löschmittelzusätze sind möglich"),
                ReferenzZeile.Bullet("Danach den Bereich der Batterie engmaschig mit der Wärmebildkamera überwachen"),
                ReferenzZeile.Bullet("Steigt die Temperatur, droht eine Rückzündung. Sinkt sie, ist eine Rückzündung trotzdem nicht ausgeschlossen"),
                ReferenzZeile.Bullet("Die Batterie bis zur Übergabe an den Abschleppdienst kühlen und ihm sagen, dass es ein Elektrofahrzeug ist"),
                ReferenzZeile.Bullet("In Garage oder Tiefgarage: ist eine Rückzündung nicht auszuschließen, das Fahrzeug möglichst ins Freie bringen"),
            ],
            [],
            "Quelle: " + AgbfDfv + "; " + Vde0132 + ", Tabelle" + N + "1"),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Einsatz { get; } =
    [
        new(
            "ERKUNDEN",
            [
                ReferenzZeile.Bullet("Welche Spannung? Wechsel- oder Gleichspannung?"),
                ReferenzZeile.Bullet("PV-Anlage oder Speicher am Gebäude? Ein Elektrofahrzeug beteiligt?"),
                ReferenzZeile.Bullet("Leitungen beschädigt oder herabgefallen?"),
            ],
            [],
            "Quelle: " + Dguv205018 + "; " + Vde0132),
        new(
            "BETREIBER HOLEN",
            [
                ReferenzZeile.Bullet("Den Netz- oder Anlagenbetreiber verständigen. Seine Beauftragten müssen sich auf Anforderung der Feuerwehr zur Verfügung stellen"),
                ReferenzZeile.Bullet("Abgeschlossene elektrische Betriebsstätten wie Umspannwerke nur mit der verantwortlichen Person der Anlage betreten"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 5.1.2 und" + N + "5.3.1; " + Brandwacht),
        new(
            "ÜBERFLUTUNG",
            [
                ReferenzZeile.Bullet("Bereiche, in die Wasser kommt, rechtzeitig an sicherer Stelle abschalten"),
                ReferenzZeile.Bullet("Überflutete Anlagen erst betreten, wenn die Spannungsfreiheit festgestellt ist. Den Netzbetreiber verständigen"),
                ReferenzZeile.Bullet("Nur eigene Pumpen, vorrangig aus eigenen Stromerzeugern. Ein anderer Anschluss nur über einen tragbaren Fehlerstrom\u00ADschutz\u00ADschalter mit geschaltetem Schutzleiter (SPE-PRCD) nahe an der Entnahmestelle"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 5.1.3"),
        new(
            "ÜBERGABE",
            [
                ReferenzZeile.Bullet("Sagen, was noch unter Spannung steht"),
                ReferenzZeile.Bullet("PV-Anlage und Speicher an eine Fachfirma, Hochspannungsanlagen an den Anlagenverantwortlichen"),
            ],
            [],
            "Quelle: " + Vde0132 + ", 7.7; " + Dguv205019),
    ];

    /// <summary>The sections of a tab.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Of(ElektroSeite seite) => seite switch
    {
        ElektroSeite.Abstand => Abstand,
        ElektroSeite.Loeschen => Loeschen,
        ElektroSeite.Freileitung => Freileitung,
        ElektroSeite.PvSpeicher => PvSpeicher,
        ElektroSeite.EFahrzeug => EFahrzeug,
        ElektroSeite.Einsatz => Einsatz,
        _ => Regeln,
    };
}
