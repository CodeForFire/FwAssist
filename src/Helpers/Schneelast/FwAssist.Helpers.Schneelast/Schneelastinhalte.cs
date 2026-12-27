using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// What the EINSATZ tab says about snow on a roof (#18), in our own words, each section with its
/// source.
/// </summary>
public static class Schneelastinhalte
{
    /// <summary>The key of the drawing: the pipe at right angles to the roof.</summary>
    public const string RohrZeichnung = "Schneerohr";

    private const string Dfv = "DFV-Fachempfehlung Nr. 2, 2011";

    private const string Merkblatt = "Landesstelle für Bautechnik Baden-Württemberg, Merkblatt Schnee, 2021";

    private const string Taschenkarte = "Landesstelle für Bautechnik Baden-Württemberg, Taschenkarte und Merkblatt Schnee, 2021";

    private const string Bayern = "Bayerisches Bauministerium, 2012";

    /// <summary>The documents behind the helper, in full, under QUELLEN.</summary>
    public static IReadOnlyList<string> Quellen { get; } =
    [
        "Deutscher Feuerwehrverband: Fachempfehlung Nr. 2, Schneelastmessung und Schneeräumung, 02.12.2011",
        "Landesstelle für Bautechnik, Regierungspräsidium Tübingen: Taschenkarte zur Schneelastermittlung für Einsatzkräfte, 29.01.2021",
        "Landesstelle für Bautechnik, Regierungspräsidium Tübingen: Merkblatt „Außergewöhnlich viel Schnee liegt auf dem Dach – was kann ich tun?“, 29.01.2021",
        "Bayerisches Bauministerium: Merkblatt „Der nächste Winter kommt bestimmt“, November 2012",
        "DIN EN 1991-1-3/NA: Nationaler Anhang, Allgemeine Einwirkungen, Schneelasten, April 2019",
        "Deutsches Institut für Bautechnik: Zuordnung der Schneelastzonen nach Verwaltungsgrenzen, Stand 07.02.2023",
    ];

    /// <summary>The note under the sources.</summary>
    public const string SourceNote = "In eigenen Worten zusammengefasst.";

    /// <summary>What the ZONE tab cannot know about the building in front of the crew.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Zone { get; } =
    [
        new(
            "WAS DAS DACH WIRKLICH TRÄGT",
            [
                ReferenzZeile.Bullet("Es zählt die Statik des Gebäudes, sie steht in den Bauunterlagen"),
                ReferenzZeile.Bullet("Ältere Gebäude sind nach der Norm ihrer Bauzeit bemessen, der Wert kann niedriger sein"),
                ReferenzZeile.Bullet("Photovoltaik, Solarthermie oder neue Dämmung belasten das Dach zusätzlich: Statiker hinzuziehen"),
                ReferenzZeile.Bullet("Ohne Bauunterlagen: Statiker, Baurechtsbehörde oder Fachberater Bau des Technischen Hilfswerks fragen"),
            ],
            [],
            $"Quelle: {Merkblatt}"),
        new(
            "NORM NACH BAUJAHR",
            [
                ReferenzZeile.Bullet("Vor 1975: DIN 1055-5 von 1936"),
                ReferenzZeile.Bullet("1975 bis 2005: DIN 1055-5 von 1975"),
                ReferenzZeile.Bullet("2005 bis 2010: DIN 1055-5 von 2005"),
                ReferenzZeile.Bullet("Nach 2010: DIN EN 1991-1-3"),
            ],
            [],
            $"Quelle: {Merkblatt}"),
    ];

    /// <summary>The EINSATZ tab.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Einsatz { get; } =
    [
        new(
            "AUFGABE DER FEUERWEHR?",
            [
                ReferenzZeile.Bullet("Nur im Ausnahmefall, zur Gefahrenabwehr"),
                ReferenzZeile.Bullet("Schneelast messen lassen: Tragwerksplaner oder Fachberater des Technischen Hilfswerks (THW)"),
                ReferenzZeile.Bullet("Danach entscheiden: keine Maßnahme, Dach räumen oder Gebäude sofort sperren"),
            ],
            [],
            $"Quelle: {Dfv}"),
        new(
            "EINSTURZGEFAHR ERKENNEN",
            [
                ReferenzZeile.Bullet("Balken oder Pfetten sichtbar durchgebogen oder gerissen"),
                ReferenzZeile.Bullet("Türen oder Fenster unter dem Dach klemmen"),
                ReferenzZeile.Bullet("Neue Risse im Putz, Putz platzt am Auflager ab"),
                ReferenzZeile.Bullet("Wiederholt lautes Knacken"),
                ReferenzZeile.Bullet("Dann: Dach nicht betreten, Gebäude räumen und absperren, auch daneben"),
            ],
            [],
            $"Quelle: {Merkblatt}"),
        new(
            "VOR DEM BETRETEN",
            [
                ReferenzZeile.Bullet("Standsicherheit bestätigen lassen: Tragwerksplaner oder Fachberater Bau des THW"),
                ReferenzZeile.Bullet("Gegen Absturz sichern, an einem geeigneten Festpunkt"),
                ReferenzZeile.Bullet("Haltegurt und Feuerwehrleine nur, wenn sie Durchbruch und Absturz sicher verhindern"),
                ReferenzZeile.Bullet("Unter dem Schnee: Lichtkuppeln, Schächte, Blitzschutzleitungen"),
                ReferenzZeile.Bullet("Freileitungen und Photovoltaik beachten"),
                ReferenzZeile.Bullet("So wenige Personen wie möglich auf das Dach"),
            ],
            [],
            $"Quelle: {Dfv}; {Taschenkarte}"),
        new(
            "SO WIRD GEMESSEN",
            [
                new("1", "3 Stellen wählen, auch Verwehungen, und in eine Skizze eintragen"),
                new("2", "Rohr ab 7 cm Durchmesser senkrecht zur Dachfläche bis zur Dachhaut einstechen"),
                new("3", "Schnee darum abgraben, Rohr unten verschließen und abheben"),
                new("4", "Eis freistechen und mitwiegen, sonst seine Dicke messen"),
                new("5", "Nur den Schnee wiegen: Kofferwaage und Plastiktüte reichen"),
            ],
            [],
            $"Quelle: {Taschenkarte}; {Bayern}",
            new(RohrZeichnung, "Zeichnung: Das Rohr steckt senkrecht zur Dachfläche im Schnee, bis auf die Dachhaut. Eis darunter mitwiegen oder seine Dicke messen. Die Last gilt je Quadratmeter Grundriss.")),
        new(
            "DACH RÄUMEN",
            [
                ReferenzZeile.Bullet("Nur nach einem Räumplan mit Baufachberater oder Statiker, Feld für Feld"),
                ReferenzZeile.Bullet("Auf beiden Dachseiten abwechselnd, nie eine Seite zuerst ganz"),
                ReferenzZeile.Bullet("Räumstreifen mit einer Person beginnen, eine zweite erst nach 2 m"),
                ReferenzZeile.Bullet("Keine schweren Geräte wie große Schneefräsen"),
                ReferenzZeile.Bullet("Schnee nicht anhäufen, auch nicht auf tieferen Dächern"),
                ReferenzZeile.Bullet("Tauwasser muss ablaufen können"),
                ReferenzZeile.Bullet("Auf Unterkühlung und Flüssigkeitsmangel der Kräfte achten"),
            ],
            [],
            $"Quelle: {Dfv}; {Bayern}"),
    ];
}
