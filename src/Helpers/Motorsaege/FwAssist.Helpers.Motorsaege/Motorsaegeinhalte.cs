using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Motorsaege;

/// <summary>
/// What the screen says (#122), one list of sections per tab. The wording is our own and restates
/// the sources' rules; every section names its source on screen. The Bavarian sources lead: KUVB,
/// the Bayerische Staatsforsten, the Waldbauernschule and the LWF. Where they say nothing, the
/// DGUV, the SVLFG and the cut sequences of FBZ Königsbronn and FAZ Mattenhof fill in, and every
/// measure stays Bavarian. A rule the maintainer set without a source says so.
/// <para>A number and its unit are joined by a no-break space, so a phone never wraps them apart.</para>
/// </summary>
public static class Motorsaegeinhalte
{
    /// <summary>The no-break space between a number and its unit.</summary>
    public const string Nbsp = "\u00A0";

    public const string Kuvb = "KUVB";

    public const string KuvbPsa = "KUVB, Information vom 07.07.2021";

    public const string BaySf = "BaySF „Holz machen, aber sicher!“";

    public const string Waldbauernschule = "Waldbauernschule, AFZ" + Nbsp + "8/2020";

    public const string Lwf53 = "LWF Merkblatt" + Nbsp + "53";

    public const string Lwf12 = "LWF Merkblatt" + Nbsp + "12";

    public const string LwfAktuell = "LWF aktuell" + Nbsp + "4/2020";

    public const string Bbv = "BBV Handlungshilfe";

    public const string Fbz = "FBZ Standardfälltechniken";

    public const string Faz = "FAZ Mattenhof, Merkblatt";

    public const string Svlfg = "SVLFG B08 Baumarbeiten";

    public const string Windwurf = "SVLFG Im Windwurf";

    public const string Dguv059 = "DGUV" + Nbsp + "214-059";

    public const string Dguv046 = "DGUV" + Nbsp + "214-046";

    public const string BayFwG = "Art." + Nbsp + "4 Abs." + Nbsp + "2 BayFwG";

    /// <summary>A rule the maintainer set for this app, where no source states it.</summary>
    public const string Vorgabe = "Vorgabe dieser App";

    /// <summary>Every short source name a section may cite, for the tests.</summary>
    public static IReadOnlyList<string> Kurzquellen { get; } =
        [Kuvb, KuvbPsa, BaySf, Waldbauernschule, Lwf53, Lwf12, LwfAktuell, Bbv, Fbz, Faz, Svlfg, Windwurf, Dguv059, Dguv046, BayFwG, Vorgabe];

    /// <summary>The sources in full, listed under every tab.</summary>
    public static IReadOnlyList<string> Quellen { get; } =
    [
        "KUVB: Motorsäge im Feuerwehrdienst; Information „Persönliche Schutzausrüstung der Feuerwehr bei Motorsägearbeiten“, 07.07.2021",
        "Bayerische Staatsforsten: Holz machen, aber sicher!, 3. Auflage, Februar 2026",
        "Bayerische Waldbauernschule: Der Meterstab, ein kleiner Helfer für die sichere Baumfällung, AFZ-DerWald 8/2020",
        "LWF Merkblatt 53: Sichere Schadholzernte, Mai 2026",
        "LWF Merkblatt 12: Der Energieinhalt von Holz, November 2024",
        "LWF aktuell 4/2020: Geschädigte Laubbäume sicher fällen",
        "Bayerischer Bauernverband: Handlungshilfe Sicherheitsfälltechnik",
        "FBZ Königsbronn und FAZ Mattenhof: Standardfälltechniken in der Holzernte, 2008",
        "FAZ Mattenhof und FBZ Königsbronn: Merkblatt Fälltechnik, Oktober 2010",
        "SVLFG: B08 Baumarbeiten; Im Windwurf mit der Motorsäge",
        "DGUV Information 214-059 (November 2018) und 214-046 „Sichere Waldarbeiten“ (Mai 2014)",
    ];

    public const string SourceNote =
        "In eigenen Worten zusammengefasst. Keine dieser Stellen hat diese App geprüft oder herausgegeben. Ersetzt keine Ausbildung.";

    private const string N = Nbsp;

    public static IReadOnlyList<ReferenzAbschnitt> ModulA { get; } =
    [
        new(
            "MODUL A",
            [ReferenzZeile.Bullet("Grundlagen. Liegendes Holz und Schwachholz bis 20" + N + "cm Brusthöhen\u00ADdurchmesser (BHD)")],
            ["Ersetzt keine Ausbildung."],
            "Quelle: " + Dguv059 + ", Modul" + N + "A"),
        new(
            "BEVOR DIE SÄGE LÄUFT",
            [
                ReferenzZeile.Bullet("Nie allein: immer in Ruf- oder Sichtweite von jemandem, der Hilfe holen kann"),
                ReferenzZeile.Bullet("Niemand im Schwenkbereich, 2" + N + "m um die Säge"),
                ReferenzZeile.Bullet("Nie über Schulterhöhe sägen"),
                ReferenzZeile.Bullet("Beide Hände an der Säge, sicher stehen, nicht von der Leiter"),
                ReferenzZeile.Bullet("Nicht mit der Schienenspitze schneiden: Rückschlag"),
            ],
            [],
            "Quelle: " + BaySf + ", S." + N + "9 und" + N + "19"),
        new(
            "FÄLLHEBERSCHNITT",
            [
                new("1", "Fallkerb, dann die Fällrichtung prüfen"),
                new("2", "Fällschnitt etwa 2/3" + N + "Ø mit der Schienenoberseite, auslaufende Kette"),
                new("3", "Fällheber in diesen Schnitt, auf der Seite gegen die Fällrichtung. Dann den Rest mit einlaufender Kette, schräg unter dem ersten Schnitt"),
                new("4", "Mit dem Fällheber umdrücken oder umkeilen"),
                new("5", "Rechtzeitig in die Rückweiche"),
            ],
            ["Für Bäume bis etwa 20" + N + "cm BHD."],
            "Quelle: " + BaySf + ", S." + N + "24–25",
            new("Faellheberschnitt", "Fällheberschnitt: Fallkerb, Fällschnitt 2/3 Ø, Fällheber, Rest des Fällschnitts")),
        new(
            "SCHRÄGSCHNITT",
            [
                ReferenzZeile.Bullet("Sehr dünne Stämme bis etwa 12" + N + "cm BHD: ein Schnitt mit 20° bis 45°"),
                ReferenzZeile.Bullet("Der Stamm rutscht von der Schiene ab. Dann zur Seite treten"),
            ],
            [],
            "Quelle: " + Dguv046 + ", 6.2.5.5; " + Dguv059,
            new("Schraegschnitt", "Schrägschnitt im Schwachholz: ein Schnitt mit 20° bis 45°")),
        new(
            "SCHNITTTECHNIKEN",
            [
                new("Fächerschnitt", "Der Krallenanschlag bleibt als Drehpunkt im Holz, die Schiene schwenkt darum"),
                new("Stechschnitt", "Mit Vollgas in einem Zug einstechen. Beim Einstechen droht Rückschlag"),
            ],
            ["Mit ihnen fällen lehrt Modul" + N + "B."],
            "Quelle: " + Dguv059 + ", A" + N + "4.3; " + Fbz),
        new(
            "DRUCKSEITE UND ZUGSEITE",
            [
                ReferenzZeile.Bullet("Spannung ist gespeicherte Kraft. Schon ein kleiner Schnitt lässt den Stamm schnellen, reißen oder rollen"),
                ReferenzZeile.Bullet("Auch liegendes Holz kann unter Spannung stehen"),
                ReferenzZeile.Bullet("Immer zuerst die Druckseite, dann vorsichtig die Zugseite"),
                ReferenzZeile.Bullet("Spannung zur Seite: nie auf der Zugseite stehen, nie dort, wo Stamm oder Ast ausschlagen kann"),
                ReferenzZeile.Bullet("Am Hang den letzten Schnitt von oben"),
            ],
            ["Auf der Druckseite klemmt die Schiene."],
            "Quelle: " + BaySf + ", S." + N + "33–35; " + Dguv046 + ", 6.4.2 und 11.5",
            new("Spannung", "Druckseite und Zugseite: zuerst die Druckseite, dann vorsichtig die Zugseite")),
        new(
            "HÄNGENGEBLIEBENER BAUM",
            [
                ReferenzZeile.Bullet("Vor jeder anderen Arbeit zu Boden bringen"),
                ReferenzZeile.Bullet("Erst beurteilen, dann die Bruchleiste durchtrennen"),
                ReferenzZeile.Bullet("Den Stammfuß mit Hebebäumen über das Hindernis heben, mit dem großen Fällheber abdrehen oder mit Seilzug oder Seilwinde abziehen"),
                ReferenzZeile.Bullet("Gelingt es nicht: mit Band absperren und übergeben"),
            ],
            ["Nie darunter stehen, nie hinaufsteigen, nie den haltenden Baum fällen, keinen Baum darauf werfen, nicht stückweise absägen, nicht abstützen."],
            "Quelle: " + BaySf + ", S." + N + "29; " + Dguv046 + ", 6.3; " + Dguv059),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> ModulB { get; } =
    [
        new(
            "MODUL B",
            [ReferenzZeile.Bullet("Fällen über 20" + N + "cm Brusthöhen\u00ADdurchmesser (BHD). Setzt Modul" + N + "A voraus")],
            [],
            "Quelle: " + Dguv059 + ", Modul" + N + "B"),
        new(
            "BAUMBEURTEILUNG",
            [
                new("Höhe", "Wo ist der Gefahrenbereich, wo schlägt der Baum auf? Wege oder Straßen sperren? Gebäude, Fahrzeuge oder Leitungen in Gefahr?"),
                new("Krone", "Gewichtsverteilung, Zwiesel, dürre Äste, Äste der Nachbarbäume"),
                new("Stamm", "Gerade oder hängend, Schäden, Fäule. Die Technik passt zum Durchmesser"),
                new("Vorher", "Muss der Baum gefällt werden? Schaffe ich das mit dem, was ich habe?"),
            ],
            [],
            "Quelle: " + BaySf + ", S." + N + "23; " + Lwf53),
        new(
            "MUSTERSTOCK",
            [
                new("Fallkerb", "1/5 bis 1/3" + N + "Ø tief, Dach 45° bis 60° zur Sohle. Sohle und Dach treffen sich genau in der Fallkerbsehne"),
                new("Fällrichtung", "Rechtwinklig zur Fallkerbsehne"),
                new("Bruchleiste", "Mindestens 1/10" + N + "Ø, durchgehend. Das Scharnier, das den Baum lenkt"),
                new("Bruchstufe", "1/10" + N + "Ø über der Fallkerbsohle"),
            ],
            [
                "Umdrücken oder umkeilen, nie umsägen.",
                "Fällt der Baum: in die Rückweiche, die Krone beobachten und warten, bis sie ruht.",
            ],
            "Quelle: " + BaySf + ", S." + N + "26–27; " + Waldbauernschule,
            new("Musterstock", "Musterstock: Fallkerb 1/5 bis 1/3 Ø tief mit Dach 45° bis 60°, Bruchleiste mindestens 1/10 Ø, Bruchstufe 1/10 Ø")),
        new(
            "STANDARDFÄLLTECHNIK: STÜTZBAND",
            [
                new("1", "Fallkerb"),
                new("2", "Warnruf, dann der Stechschnitt. Die Bruchleiste bleibt stehen"),
                new("3", "Keil setzen, vorkeilen"),
                new("4", "Warnruf, dann das Stützband mit auslaufender Kette durchtrennen, neben dem Baum stehend"),
            ],
            ["Für den Normalbaum und den einfachen Rückhänger, keilbar. In Bayern ist der Fällschnitt in der Regel ein Stechschnitt."],
            "Quelle: " + Bbv + ", Fall" + N + "1; " + Waldbauernschule,
            new("Stuetzband", "Stützbandtechnik, Stock von oben: Fallkerb, Stechschnitt hinter der Bruchleiste, Keil, zuletzt das Stützband")),
        new(
            "VORHÄNGERFÄLLTECHNIK: HALTEBAND",
            [
                new("1", "Fallkerb, 1/5 bis 1/3" + N + "Ø, Dach 45° bis 60°"),
                new("2", "Stechschnitt. Erst die Bruchleiste ausformen, dann das Halteband. Es bleibt stark genug"),
                new("3", "Warnruf, dann das Halteband schräg von oben mit Vollgas durchtrennen, mit gestreckten Armen, neben dem Baum stehend"),
            ],
            ["Der Baum fällt sofort: auf kürzestem Weg in die Rückweiche."],
            "Quelle: " + Bbv + ", Fall" + N + "2; " + Faz,
            new("Halteband", "Haltebandtechnik beim Vorhänger, Stock von oben: Fallkerb, Stechschnitt, zuletzt das Halteband schräg von oben")),
        new(
            "WELCHE TECHNIK",
            [
                ReferenzZeile.Bullet("Normalbaum bis etwa 20" + N + "cm BHD: Fällheberschnitt, nie beim Rückhänger"),
                ReferenzZeile.Bullet("Stock schmaler als eine Schienenlänge: einfacher Fächerschnitt"),
                ReferenzZeile.Bullet("Eine bis zwei Schienenlängen: Fächerschnitt oder Stechschnitt, jeweils mit Kontrollschnitt"),
                ReferenzZeile.Bullet("Zwei bis drei Schienenlängen: Herzstechschnitt"),
                ReferenzZeile.Bullet("Vorhänger: Halteband"),
                ReferenzZeile.Bullet("Hang zur Seite: Seithänger"),
                ReferenzZeile.Bullet("Rückhänger: dünner Stock zwei Schnitte und Keil, dickerer Stock fächern und aufkeilen"),
                ReferenzZeile.Bullet("Gewichtsverteilung unklar, vor allem Laubholz: Fällung mit Stützleiste"),
            ],
            ["Schienenlänge: die Schiene, die auf der Säge ist. Der Stechschnitt mit Kontrollschnitt ist anspruchsvoll, nur für Geübte."],
            "Quelle: " + Fbz + "; " + BaySf),
        new(
            "FÄCHERSCHNITT",
            [
                ReferenzZeile.Bullet("Der Krallenanschlag bleibt als Drehpunkt im Holz, die Schiene schwenkt hinter die Bruchleiste"),
                ReferenzZeile.Bullet("Ein kleiner Fallkerb, etwa 1/5" + N + "Ø, lässt Platz für den Keil"),
                ReferenzZeile.Bullet("Über einer Schienenlänge trifft ein Kontrollschnitt von der anderen Seite den Fächer, damit in der Mitte kein Holz stehen bleibt"),
                ReferenzZeile.Bullet("Den Keil vor dem letzten Teil des Schnitts setzen, wenn nötig einen zweiten"),
            ],
            [],
            "Quelle: " + Fbz + ", Technik" + N + "2 und" + N + "3",
            new("Faecherschnitt", "Fächerschnitt mit Kontrollschnitt, Stock von oben")),
        new(
            "STECHSCHNITT MIT KONTROLLSCHNITT",
            [
                ReferenzZeile.Bullet("Deutlich hinter der Bruchleiste einstechen, mit Vollgas, in einem Zug"),
                ReferenzZeile.Bullet("Die Säge genau waagerecht halten, sonst wird die Bruchleiste abgestochen"),
                ReferenzZeile.Bullet("Dann Kontrollschnitt, Keil und der Rest"),
            ],
            ["Beim Einstechen droht Rückschlag."],
            "Quelle: " + Fbz + ", Technik" + N + "4"),
        new(
            "HERZSTECHSCHNITT",
            [
                new("1", "Fallkerb 1/3" + N + "Ø tief, Dach 45° bis 60°"),
                new("2", "Das Herz: in der Mitte hinter der Bruchleiste einstechen"),
                new("3", "Vom Herz aus eine Seite nach außen und zurück schneiden, Keil setzen"),
                new("4", "Zweiten Keil setzen, dann die andere Seite. Wenn nötig ein dritter Keil"),
            ],
            ["Für einen Stock von zwei bis drei Schienenlängen. Hilft auch bei Holz, das beim Fällen reißt, etwa Buche und Esche."],
            "Quelle: " + Fbz + ", Technik" + N + "5",
            new("Herzstechschnitt", "Herzstechschnitt, Stock von oben: das Herz, dann eine Seite, Keile, dann die andere Seite")),
        new(
            "SEITHÄNGER",
            [
                ReferenzZeile.Bullet("Den Fällschnitt immer auf der Druckseite beginnen, der Seite, zu der er hängt: dort ist die Gefahr"),
                ReferenzZeile.Bullet("Auf der Zugseite die Bruchleiste breiter lassen, höchstens doppelt so breit, und die Wurzelanläufe nicht beischneiden"),
                ReferenzZeile.Bullet("Keine Splintschnitte"),
                ReferenzZeile.Bullet("Keile auf der Druckseite, einen zweiten Keil, dann die Zugseite"),
                ReferenzZeile.Bullet("Den Schnitt auf der Zugseite beenden, abseits der Kronenneigung. Die Rückweiche gegen die Neigung"),
            ],
            ["Bis etwa 2,5" + N + "m seitlicher Neigung der Krone. Zur anderen Seite spiegelbildlich."],
            "Quelle: " + Fbz + ", Technik" + N + "7 und" + N + "8; " + Faz,
            new("Seithaenger", "Seithänger nach rechts, Stock von oben: Fällschnitt von der Druckseite, Bruchleiste auf der Zugseite breiter")),
        new(
            "RÜCKHÄNGER",
            [
                ReferenzZeile.Bullet("Fallkerb oben im Bereich, 60°: das Aufkeilen schließt ihn"),
                ReferenzZeile.Bullet("Die Bruchleiste zuerst doppelt so breit lassen und beim Aufkeilen Schritt für Schritt auf ihr Maß bringen"),
                ReferenzZeile.Bullet("Keile kräftig und abwechselnd eintreiben. Den Fällschnitt erst beenden, wenn die Keile den Baum aufgerichtet haben"),
                ReferenzZeile.Bullet("Dünne Stämme: ein Keilschacht lässt den Keil seine volle Höhe heben, ohne die Bruchleiste zu treffen"),
            ],
            [
                "Mehr als 1,5" + N + "m Rückhang: mit Seilwinde.",
                "Kurzfaseriges Holz wie Eiche oder Buche: die Bruchleiste kann abreißen.",
            ],
            "Quelle: " + Fbz + ", Technik" + N + "9; " + Faz),
        new(
            "FÄLLUNG MIT STÜTZLEISTE",
            [
                ReferenzZeile.Bullet("Wie beim Vorhänger, aber das haltende Holz sitzt seitlich, nicht hinten. So passen die Keile besser"),
                ReferenzZeile.Bullet("Die Stützleiste leicht von oben oder aus dem Schnitt heraus durchtrennen"),
            ],
            ["Für Bäume mit unklarer Gewichtsverteilung, meist Laubholz."],
            "Quelle: " + Fbz + ", Technik" + N + "10"),
        new(
            "DÜRRE ODER GESCHÄDIGTE BÄUME",
            [
                ReferenzZeile.Bullet("Nicht mit Schlagkeilen umkeilen. Die Schläge lösen die Krone, und schon ein dünner fallender Ast tötet"),
                ReferenzZeile.Bullet("Dürre Kronen und faule Wurzeln: der Baum kann zerbrechen oder unkontrolliert fallen, Teile auch gegen die Fällrichtung"),
                ReferenzZeile.Bullet("Am sichersten: Harvester, dann Seilwinde mit hoch angeschlagenem Seil, dann ferngesteuerter Fällkeil"),
            ],
            ["Beim geringsten Zweifel an Profis übergeben."],
            "Quelle: " + Lwf53 + "; " + LwfAktuell),
        new(
            "SEILUNTERSTÜTZTE FÄLLUNG",
            [
                ReferenzZeile.Bullet("Wie die Sicherheitsfälltechnik, aber mit negativer Bruchstufe: der Fällschnitt liegt unter der Fallkerbsohle"),
                ReferenzZeile.Bullet("Sicherungskeile vorsichtig setzen, dann das Sicherheitsband versetzt unter dem Fällschnitt durchtrennen"),
                ReferenzZeile.Bullet("Vor dem Zug in die Rückweiche. Die Winde reißt die letzten Fasern, wenn alle den Gefahrenbereich verlassen haben"),
                ReferenzZeile.Bullet("Hält die Winde den Baum, schrumpft der Gefahrenbereich auf einen Halbkreis"),
            ],
            ["Im Innenwinkel eines umgelenkten Seils bleibt es gefährlich, auch über die doppelte Baumlänge hinaus."],
            "Quelle: " + Lwf53,
            new("Seilunterstuetzt", "Seilunterstützte Fällung: Fällschnitt unter der Fallkerbsohle, die negative Bruchstufe")),
        new(
            "SPANNUNGEN BESEITIGEN",
            [ReferenzZeile.Bullet("Auch im starken Holz und an geworfenen Bäumen: zuerst die Druckseite, dann vorsichtig die Zugseite")],
            [],
            "Quelle: " + Dguv059 + ", Modul" + N + "B; " + BaySf + ", S." + N + "33–35"),
        new(
            "GEWORFENE UND GEBROCHENE BÄUME",
            [
                ReferenzZeile.Bullet("Maschine vor Säge: kann es ein Harvester, Bagger oder Schlepper mit Seilwinde, macht er es. Sicherheit vor Holzverlust"),
                ReferenzZeile.Bullet("Erst die Gefahr von oben beseitigen: gebrochene, gebogene und hängengebliebene Bäume. Dann liegende Bäume vom Wurzelteller trennen"),
                ReferenzZeile.Bullet("Auf der Druckseite stehen, am Hang von oben arbeiten. Mit gestreckten Armen, einer starken Säge und langer Schiene"),
                ReferenzZeile.Bullet("Spannung zur Seite: immer auf der Druckseite stehen. Die Zugseite ist tödlich, der Stamm schlägt seitlich aus"),
                ReferenzZeile.Bullet("Stamm, der stark nach oben schnellt: Druckseite schneiden, von der unsicheren Seite verjüngen, von der sicheren Seite eine Bohle ausformen und sie zuletzt von der Zugseite trennen"),
                ReferenzZeile.Bullet("Vorhänger und hängengebliebene Bäume nur mit Sicherheitsfälltechnik und Halteband, seitlich von oben. Mit der Seilwinde abgezogen: negative Bruchstufe"),
                ReferenzZeile.Bullet("Gebrochen in Brusthöhe: schneiden und dabei die Seite des Stamms wechseln"),
                ReferenzZeile.Bullet("Gebrochen über Brusthöhe: die Krone mit Seil oder Kran abziehen, dann den Stumpf mit Stützband und Herzschnitt fällen"),
            ],
            ["Ein einzelner geworfener Baum ist Modul" + N + "B, ein ganzer Windwurf nicht."],
            "Quelle: " + Windwurf + "; " + Dguv059),
        new(
            "VOR JEDEM TRENNSCHNITT",
            [
                new("1", "Wo ist die Druckseite, wo die Zugseite?"),
                new("2", "Gibt es Spannung zur Seite?"),
                new("3", "Wie reagieren Stamm, Wurzelteller und Säge?"),
                new("4", "Kann sich ringsum etwas bewegen?"),
                new("5", "Wo stehe ich am sichersten?"),
                new("6", "Ist die Reihenfolge der Schnitte klar?"),
            ],
            [],
            "Quelle: " + Windwurf),
        new(
            "WURZELTELLER",
            [
                ReferenzZeile.Bullet("Nie hinter einem ungesicherten Wurzelteller arbeiten"),
                ReferenzZeile.Bullet("Mit gespanntem Seil sichern oder ein Sicherungsstück stehen lassen, mindestens so lang wie der Wurzelteller hoch ist. Länger, wenn der Baum hangabwärts geworfen wurde"),
                ReferenzZeile.Bullet("Kippt er zurück: Druckseite schneiden, dann um den Wurzelteller herum auf die andere Seite gehen, nie über den Stamm, und fertig schneiden"),
                ReferenzZeile.Bullet("Kippt er zum Stamm: zuerst mit einer Maschine sichern"),
                ReferenzZeile.Bullet("Zapfenschnitt: ein haltender Zapfen als Sollbruchstelle, so ist die Säge aus dem Gefahrenbereich, bevor Stamm und Wurzelteller sich bewegen. Nicht bei Fäule oder starker Spannung"),
            ],
            ["Nach dem Trennschnitt auf Restspannung achten: der Wurzelteller kann zurückkippen."],
            "Quelle: " + Windwurf + "; " + Dguv046 + ", 9",
            new("Wurzelteller", "Wurzelteller: das Sicherungsstück mindestens so lang wie der Wurzelteller hoch ist")),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> ModulC { get; } =
    [
        new(
            "MODUL C",
            [ReferenzZeile.Bullet("Arbeitskorb, ohne stückweises Abtragen. Setzt Modul" + N + "A und die Befähigung für die Hubarbeitsbühne voraus")],
            ["Seilklettertechnik mit der Säge lehrt kein Modul."],
            "Quelle: " + Dguv059 + ", Modul" + N + "C"),
        new(
            "EIN EINZELNER AST",
            [ReferenzZeile.Bullet("Gelegentlich einen einzelnen, gut erreichbaren Ast aus dem Drehleiterkorb absägen: Modul" + N + "A und" + N + "B genügen")],
            ["Beispiel: ein Ast droht auf einen Gehweg zu fallen."],
            "Quelle: " + Kuvb + ", IMS ID2-2212.022-1"),
        new(
            "GEFAHRENBEREICH",
            [
                ReferenzZeile.Bullet("Doppelte Astlänge, mindestens 6" + N + "m, rund um die Stelle senkrecht unter dem Schnitt"),
                ReferenzZeile.Bullet("Darin nur, wer sägt. Die Mannschaft am Boden bleibt draußen"),
            ],
            [],
            "Quelle: " + Svlfg),
        new(
            "STUFENSCHNITT",
            [
                new("1", "Von unten anschneiden"),
                new("2", "Von oben durchtrennen, an derselben Stelle oder etwas näher am Stamm. Das Stück fällt gerade, ohne zu kippen"),
                new("3", "Den Stummel am Astring entfernen"),
            ],
            [
                "Für einen waagerechten Ast, der nicht kopflastig ist.",
                "Schnitt" + N + "2 nie weiter außen ansetzen und überlappen: der Ast kann die Säge mitreißen.",
            ],
            "Quelle: " + Svlfg,
            new("Stufenschnitt", "Stufenschnitt: von unten anschneiden, von oben trennen, Stummel am Astring entfernen")),
        new(
            "KERBSCHNITT",
            [
                new("1", "Fallkerb auf der Seite, zu der er kippen soll, das Dach zuerst. Der Winkel folgt dem Ast, die Tiefe seinem Gewicht"),
                new("2", "Trennschnitt, eine Bruchleiste bleibt stehen. Sie führt das Stück, bis der Kerb sich schließt"),
                new("3", "Den Stummel am Astring entfernen"),
            ],
            [
                "Für einen kopflastigen Ast: er kippt geführt ab, wie bei einer kleinen Fällung.",
                "Eine Bruchstufe nur an fast senkrechten Ästen. Zur Seite kippen: Kerb und Bruchleiste höchstens 15° drehen.",
            ],
            "Quelle: " + Svlfg,
            new("Kerbschnitt", "Kerbschnitt am kopflastigen Ast: Fallkerb, Trennschnitt mit Bruchleiste, Stummel entfernen")),
        new(
            "GEGENSCHNITT",
            [
                new("1", "Schnitt auf der Seite des Asts, die vom Sägenführer abgewandt ist"),
                new("2", "Schnitt auf der nahen Seite, versetzt und überlappend. Beide quer zur Richtung, in die der Ast hängt. Tiefe und Abstand bestimmen, wie viel Holz noch hält"),
                new("3", "Das Stück abbrechen, dorthin werfen, wo es landen soll, dann den Stummel am Astring entfernen"),
            ],
            ["Niemand muss den Ast halten: eine Person, beide Hände an der Säge."],
            "Quelle: " + Svlfg,
            new("Gegenschnitt", "Gegenschnitt: zwei Schnitte gegeneinander versetzt, dann das Stück abbrechen und werfen")),
        new(
            "ABSEILEN",
            [
                ReferenzZeile.Bullet("Darf ein Stück nicht frei fallen oder lässt sich keins werfen: am Seil ablassen"),
                ReferenzZeile.Bullet("Dafür Führungsseil, Ablassseil, Umlenkrolle, Knoten und Seilbremse"),
                ReferenzZeile.Bullet("Ein erfahrenes Team mit abgesprochenen Kommandos, am besten über Funk"),
            ],
            ["Modul" + N + "C lehrt nur einfaches Ablassen."],
            "Quelle: " + Svlfg + "; " + Dguv059),
        new(
            "DER KORB",
            [
                ReferenzZeile.Bullet("Tür verriegelt"),
                ReferenzZeile.Bullet("Den Korb nie zum Schwingen bringen, nie gegen Äste oder Stämme stoßen. Verhakt er in der Fahrt, kann das Gerät kippen"),
                ReferenzZeile.Bullet("Nie auf das Geländer steigen, keine Leiter im Korb"),
                ReferenzZeile.Bullet("Nicht mit abgesägtem Holz überladen"),
                ReferenzZeile.Bullet("Das Notablassen regelmäßig üben. Meist hat es keine Überlastabschaltung"),
            ],
            ["Bei der Drehleiter gelten zuerst die Regeln der Feuerwehr für die Drehleiter."],
            "Quelle: " + Svlfg),
        new(
            "IM KORB",
            [
                ReferenzZeile.Bullet("Nur eine Person im Korb"),
                ReferenzZeile.Bullet("Eine zweite Person trägt eine Schnittschutzjacke und Stulpenhandschuhe mit Schnittschutz, am besten auch Schnittschutzstulpen"),
                ReferenzZeile.Bullet("Ein Trenngitter ersetzt diese Schutzausrüstung nicht"),
            ],
            ["In anderen Bundesländern kann ein Trenngitter vorgeschrieben sein."],
            "Quelle: " + KuvbPsa),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> ModulD { get; } =
    [
        new(
            "MODUL D",
            [ReferenzZeile.Bullet("Arbeitskorb, mit stückweisem Abtragen. Setzt Modul" + N + "B und die Befähigung für die Hubarbeitsbühne voraus")],
            [],
            "Quelle: " + Dguv059 + ", Modul" + N + "D"),
        new(
            "WANN MODUL D",
            [
                ReferenzZeile.Bullet("Anspruchsvolle Arbeiten, etwa einen großen sturmgeschädigten Baum stückweise abtragen: Modul" + N + "C oder" + N + "D oder entsprechende berufliche Erfahrung"),
                ReferenzZeile.Bullet("Der Einsatzleiter entscheidet erst nach sorgfältiger Erkundung, und nur wenn Absperren nicht reicht"),
            ],
            [],
            "Quelle: " + Kuvb),
        new(
            "WAS MODUL D LEHRT",
            [
                ReferenzZeile.Bullet("Die Schnitte aus Modul" + N + "C, auch an Starkästen und Stammteilen"),
                ReferenzZeile.Bullet("Starkäste und Stammteile stückweise absetzen"),
                ReferenzZeile.Bullet("Stückweise Fällung, mit besonderen Fäll- und Trennschnitten am Stamm"),
                ReferenzZeile.Bullet("Abseilen, was nicht frei fallen darf: mit Führungsseil, Ablassseil und Umlenkrolle"),
                ReferenzZeile.Bullet("Den Fallbereich von Ästen und Baumteilen"),
            ],
            ["Die stückweise Fällung beschreibt keine der Quellen Schritt für Schritt. Es gelten die Schnitte aus Modul" + N + "C."],
            "Quelle: " + Dguv059 + ", Modul" + N + "D; " + Svlfg),
        new(
            "IM KORB",
            [
                ReferenzZeile.Bullet("Nur eine Person im Korb"),
                ReferenzZeile.Bullet("Eine zweite Person trägt eine Schnittschutzjacke und Stulpenhandschuhe mit Schnittschutz"),
                ReferenzZeile.Bullet("Ein Trenngitter ersetzt diese Schutzausrüstung nicht"),
                ReferenzZeile.Bullet("Nie über Schulterhöhe sägen"),
            ],
            ["In anderen Bundesländern kann ein Trenngitter vorgeschrieben sein."],
            "Quelle: " + KuvbPsa + "; " + Dguv059 + ", Modul" + N + "D"),
        new(
            "EINFACHES RIGGING",
            [
                new("1", "Umlenkpunkt über dem Stück: Bandschlinge um den Stamm, Karabiner, Umlenkrolle"),
                new("2", "Ablassseil am Stück anschlagen, straff: mit Bandschlinge und Karabiner, oder mit dem Seil selbst"),
                new("3", "Bremse am Stammfuß: Bandschlinge und HMS-Karabiner mit Halbmastwurf, oder das Seil mehrfach um den Stamm als Poller"),
                new("4", "Schnitt erst auf Kommando, dann kontrolliert ablassen"),
            ],
            [
                "Der Bremser steht außerhalb des Fallbereichs. Karabiner verschlossen, das Seil nie um Hand oder Körper.",
                "Nur geprüftes Material innerhalb seiner Tragfähigkeit. Rigging braucht ein erfahrenes Team.",
            ],
            "Quelle: " + Vorgabe + ", nach " + Svlfg,
            new("Rigging", "Einfaches Rigging: Umlenkpunkt über dem Stück, Ablassseil, Bremse am Stammfuß mit Halbmastwurf")),
        new(
            "KEIN NEGATIVES RIGGING",
            [
                ReferenzZeile.Bullet("Der Umlenkpunkt liegt immer über dem Stück"),
                ReferenzZeile.Bullet("Hängt das Stück über dem Umlenkpunkt, fällt es ins Seil. Die dynamischen Kräfte erreichen das 3- bis 10-fache seines Gewichts"),
            ],
            [],
            "Quelle: " + Vorgabe),
        new(
            "GEWICHT ABSCHÄTZEN",
            [
                ReferenzZeile.Bullet("Gewicht in t ≈ 0,8" + N + "×" + N + "Ø²" + N + "×" + N + "Länge" + N + "×" + N + "Frischgewicht, Ø und Länge in" + N + "m"),
                new("Pappel", "0,7" + N + "t/m³"),
                new("Fichte, Tanne", "0,8" + N + "t/m³"),
                new("Kiefer", "0,9" + N + "t/m³"),
                new("Buche, Eiche", "1,1" + N + "t/m³"),
            ],
            [
                "Beispiel: Buche, Ø" + N + "40" + N + "cm, 2" + N + "m lang: 0,8" + N + "×" + N + "0,4" + N + "×" + N + "0,4" + N + "×" + N + "2 ≈ 0,26" + N + "m³, mal 1,1 ≈ 0,29" + N + "t. Fällt es ins Seil: 0,9 bis 2,9" + N + "t.",
                "Frisch geschlagenes Holz wiegt eher mehr.",
            ],
            "Quelle: " + Lwf12 + ", bei 50" + N + "% Wassergehalt"),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Sicherheit { get; } =
    [
        new(
            "GEFAHRENBEREICH",
            [
                ReferenzZeile.Bullet("Ein Kreis um den Baum mit doppelter Baumlänge. Darin nur, wer fällt"),
                ReferenzZeile.Bullet("Wege und Straßen sperren"),
                ReferenzZeile.Bullet("Warnruf „Achtung, Baum fällt!“. Dabei Säge aus, Visier und Gehörschutz auf"),
                ReferenzZeile.Bullet("Ein erster Warnruf mit Rundumblick, bevor der Fällschnitt beginnt, ein zweiter, bevor er fertig ist"),
                ReferenzZeile.Bullet("Einen Weg sperren: ein Schild mitten auf dem Weg, ein Band über die ganze Breite in etwa 1" + N + "m Höhe"),
                ReferenzZeile.Bullet("Warnposten, wenn ein Weg in Baumlänge nicht einsehbar ist und der Baum zu ihm hin fällt"),
            ],
            [],
            "Quelle: " + BaySf + ", S." + N + "20–21; " + Bbv + "; " + Fbz,
            new("Fallbereich", "Gefahrenbereich mit doppelter Baumlänge, Rückweichen schräg nach hinten")),
        new(
            "RÜCKWEICHE",
            [
                ReferenzZeile.Bullet("Für jeden Beteiligten eine"),
                ReferenzZeile.Bullet("Schräg nach hinten, mindestens bis aus der Kronenprojektion, frei geräumt, damit man sicher gehen kann"),
                ReferenzZeile.Bullet("Werkzeug griffbereit, auf der Seite gegen die Fällrichtung"),
            ],
            [],
            "Quelle: " + BaySf + ", S." + N + "21"),
        new(
            "BAUMHÖHE MIT DEM METERSTAB",
            [
                new("1", "Den Meterstab mit gestrecktem Arm senkrecht halten, so weit aufgeklappt, wie der Arm lang ist"),
                new("2", "Zurückgehen, bis seine Spitze den Wipfel deckt"),
                new("3", "Höhe ≈ Abstand zum Baum plus die eigene Größe. Das Doppelte ist der Gefahrenbereich"),
            ],
            [],
            "Quelle: " + Waldbauernschule,
            new("Baumhoehe", "Baumhöhe mit dem Meterstab schätzen")),
        new(
            "PRÜFEN MIT DEM METERSTAB",
            [
                ReferenzZeile.Bullet("Etwa 80" + N + "cm davon als Lot zeigen die Neigung"),
                ReferenzZeile.Bullet("Bei 1" + N + "m geknickt und an beide Enden der Fallkerbsehne gehalten, zeigt die Spitze die Fällrichtung"),
                ReferenzZeile.Bullet("Zusammengeklappt ist er etwa 3,5" + N + "cm breit: die Bruchleiste eines Stamms mit 35" + N + "cm"),
            ],
            [],
            "Quelle: " + Waldbauernschule),
        new(
            "PSA DER FEUERWEHR",
            [
                new("Kopf", "Mindestens Feuerwehrhelm mit Gesichtsschutz und Gehörschutzstöpseln. Besser ein Forsthelm mit Kapselgehörschutz und Gesichtsschutz aus Gitter, der nicht beschlägt"),
                new("Beine", "Schnittschutzhose Form" + N + "C, rundum geschützt, mindestens Klasse" + N + "1, oder gleichwertige Beinlinge. Auf das Motorsägen-Piktogramm und das KWF-Zeichen achten"),
                new("Füße", "Feuerwehrstiefel mit Zehenkappe nur für kurze, unvorhergesehene Arbeiten. Besser Stiefel mit Schnittschutzeinlage, oder fest sitzende Schnittschutzgamaschen"),
            ],
            [],
            "Quelle: " + KuvbPsa),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Einsatz { get; } =
    [
        new(
            "NUR WENN NÖTIG",
            [
                ReferenzZeile.Bullet("Sägen nur zur Personenrettung, zur Schadensbekämpfung oder gegen unmittelbar drohende Gefahren"),
                ReferenzZeile.Bullet("Absichern, Abräumen und Säubern nur so weit"),
                ReferenzZeile.Bullet("Zuerst prüfen: reicht Absperren?"),
            ],
            [],
            "Quelle: " + BayFwG + "; " + Kuvb),
        new(
            "FACHFIRMA",
            [
                ReferenzZeile.Bullet("Keine Gefahr im Verzug: immer eine Fachfirma beauftragen"),
                ReferenzZeile.Bullet("Bis die Fachfirma übernimmt, veranlasst die Feuerwehr Absperrungen, um den Gefahrenbereich zu sichern"),
                ReferenzZeile.Bullet("Die Fachfirma hebt die Absperrung danach auf"),
            ],
            ["Die Entscheidung trifft der Einsatzleiter."],
            "Quelle: " + Vorgabe + ", nach " + BayFwG),
        new(
            "DUNKELHEIT ODER STURM",
            [ReferenzZeile.Bullet("Der Einsatzleiter entscheidet, ob zunächst nur abgesperrt wird. Die Arbeiten können dann am Folgetag oder nach Abflauen des Sturms erfolgen")],
            ["Dunkelheit und Sturm erhöhen die Gefahr für die Einsatzkräfte erheblich."],
            "Quelle: " + Vorgabe + ", nach " + BaySf + ", S." + N + "9"),
        new(
            "GRENZEN",
            [
                ReferenzZeile.Bullet("Die eigene Ausbildung, das Wissen und Können kennen. Wer Spannung im Holz erkennt, verhindert schwere Unfälle"),
                ReferenzZeile.Bullet("Dürre oder geschädigte Bäume: keine Schlagkeile. Absperren und an Forst oder Fachfirma mit Harvester oder Seilwinde übergeben"),
                ReferenzZeile.Bullet("Sturmholz über einen einzelnen geworfenen Baum hinaus: außerhalb der Module"),
                ReferenzZeile.Bullet("Nur Motorsägenführer mit dem passenden Modul, nie allein, eine Rückweiche je Person"),
                ReferenzZeile.Bullet("Aus dem Korb ein einzelner Ast mit Modul" + N + "A und" + N + "B, mehr nur mit Modul" + N + "C oder" + N + "D"),
            ],
            [],
            "Quelle: " + Kuvb + "; " + Lwf53 + "; " + Dguv059),
    ];

    /// <summary>The sections of a tab.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Of(MotorsaegeSeite seite) => seite switch
    {
        MotorsaegeSeite.ModulB => ModulB,
        MotorsaegeSeite.ModulC => ModulC,
        MotorsaegeSeite.ModulD => ModulD,
        MotorsaegeSeite.Sicherheit => Sicherheit,
        MotorsaegeSeite.Einsatz => Einsatz,
        _ => ModulA,
    };
}
