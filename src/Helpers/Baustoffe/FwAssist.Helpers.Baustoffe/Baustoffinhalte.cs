namespace FwAssist.Helpers.Baustoffe;

/// <summary>
/// What the tabs say about each building material in a fire (#16), in our own words, each
/// section with its source. Only timber is calculated: steel and concrete fail with their
/// temperature, which nobody can measure on site, so for them the crew gets the values and the
/// signs to look for.
/// </summary>
public static class Baustoffinhalte
{
    /// <summary>The fire-service handout every section here is taken from.</summary>
    public const string Cgdis = "Quelle: CGDIS, Baukunde FIS III.1";

    /// <summary>The documents behind the helper, in full, under QUELLEN.</summary>
    public static IReadOnlyList<string> Quellen { get; } =
    [
        "DIN EN 1995-1-2:2010-12, Eurocode 5, Tragwerksbemessung für den Brandfall: Tabelle 3.1 (Abbrandraten) und 4.2.2 (ideeller Restquerschnitt)",
        "CGDIS (Corps grand-ducal d'incendie et de secours, Luxemburg): Baukunde, FIS III.1, Version 2.0, 2021",
    ];

    /// <summary>The note under the sources.</summary>
    public const string SourceNote = "In eigenen Worten zusammengefasst. Alle Werte sind Richtwerte.";

    /// <summary>What the HOLZ tab shows under its Rechner.</summary>
    public static IReadOnlyList<Abschnitt> Holz { get; } =
    [
        new(
            "VERHALTEN IM BRAND",
            [
                Zeile.Bullet("Brennbar, leitet die Wärme aber kaum und dehnt sich kaum aus"),
                Zeile.Bullet("Verliert keine Festigkeit durch die Hitze, sondern weil der Querschnitt abbrennt"),
                Zeile.Bullet("Holztreppen taugen im Brand eventuell nicht mehr als Angriffsweg"),
            ],
            [],
            Cgdis),
        new(
            "ANZEICHEN",
            [
                Zeile.Bullet("Querschnitt kleiner geworden"),
                Zeile.Bullet("Verformungen"),
                Zeile.Bullet("Bauteil nicht mehr im Lot"),
                Zeile.Bullet("Risse"),
                Zeile.Bullet("Zerstörung an Knotenpunkten"),
                Zeile.Bullet("Knarren, Knacken"),
            ],
            ["Knotenpunkte und Verbindungsmittel eigens ansehen."],
            Cgdis),
    ];

    /// <summary>The STAHL tab.</summary>
    public static IReadOnlyList<Abschnitt> Stahl { get; } =
    [
        new(
            "FESTIGKEIT BEI HITZE",
            [
                new("AB 470 °C", "Die Festigkeit beginnt zu sinken"),
                new("500 °C", "Nur noch etwa die Hälfte der Festigkeit"),
                new("700 °C", "Nur noch etwa 30 % der Festigkeit"),
            ],
            ["Andere Quellen nennen bei 500 °C mehr. Hier stehen die vorsichtigeren Werte."],
            Cgdis),
        new(
            "VERHALTEN IM BRAND",
            [
                Zeile.Bullet("Nicht brennbar, leitet die Wärme aber gut"),
                Zeile.Bullet("Dehnt sich stark aus: etwa 6 mm je Meter bei 500 °C. Ein Träger von 10 m wird 6 cm länger."),
                Zeile.Bullet("Verliert Tragfähigkeit durch Erwärmung und Ausdehnung: erhebliche Einsturzgefahr"),
            ],
            [],
            Cgdis),
        new(
            "ANZEICHEN",
            [
                Zeile.Bullet("Verformungen"),
                Zeile.Bullet("Längenänderungen"),
                Zeile.Bullet("Bauteile nicht mehr im Lot"),
                Zeile.Bullet("Risse"),
                Zeile.Bullet("Sichtbare Zeichen der Hitze am Stahl"),
            ],
            [],
            Cgdis),
    ];

    /// <summary>The BETON tab.</summary>
    public static IReadOnlyList<Abschnitt> Beton { get; } =
    [
        new(
            "STAHLBETON",
            [
                Zeile.Bullet("Nicht brennbar. Der Beton trägt Druck, der Stahl darin Zug und Biegung."),
                Zeile.Bullet("Ab etwa 600 °C ist mit Zerstörung zu rechnen"),
                Zeile.Bullet("Der Beton platzt ab, der Stahl verliert Festigkeit: So geht die Tragfähigkeit verloren."),
            ],
            [],
            Cgdis),
        new(
            "ANZEICHEN",
            [
                Zeile.Bullet("Abplatzungen"),
                Zeile.Bullet("Risse"),
            ],
            ["Beton zeigt seine Temperatur nicht. Hier gibt es nichts zu rechnen, nur Anzeichen."],
            Cgdis),
    ];

    /// <summary>The MAUERWERK tab.</summary>
    public static IReadOnlyList<Abschnitt> Mauerwerk { get; } =
    [
        new(
            "STEINE",
            [
                Zeile.Bullet("Natursteine: Granit, Basalt, Sandstein, Schiefer"),
                Zeile.Bullet("Gebrannte Steine: Ziegel, Klinker"),
                Zeile.Bullet("Ungebrannte Steine: Kalksandstein, Betonstein"),
            ],
            [],
            Cgdis),
        new(
            "VERHALTEN IM BRAND",
            [
                Zeile.Bullet("Nicht brennbar, leitet die Wärme kaum und dehnt sich kaum aus"),
                Zeile.Bullet("Natursteine verhalten sich schlecht: Beim Erhitzen entstehen Spannungen im Stein."),
                Zeile.Bullet("Abplatzungen können die Tragfähigkeit mindern"),
                Zeile.Bullet("Eine Wand, die nur von einer Seite im Feuer stand, ist einsturzgefährdet"),
            ],
            [],
            Cgdis),
        new(
            "ANZEICHEN",
            [
                Zeile.Bullet("Risse"),
                Zeile.Bullet("Schiefstellung"),
            ],
            ["Fachwerk: Die Balken sind Holz, für sie gilt HOLZ."],
            Cgdis),
    ];

    /// <summary>The sections of one tab.</summary>
    public static IReadOnlyList<Abschnitt> Of(BaustoffeSeite seite) => seite switch
    {
        BaustoffeSeite.Holz => Holz,
        BaustoffeSeite.Stahl => Stahl,
        BaustoffeSeite.Beton => Beton,
        BaustoffeSeite.Mauerwerk => Mauerwerk,
        _ => throw new ArgumentOutOfRangeException(nameof(seite), seite, "Unbekannte Seite."),
    };
}
