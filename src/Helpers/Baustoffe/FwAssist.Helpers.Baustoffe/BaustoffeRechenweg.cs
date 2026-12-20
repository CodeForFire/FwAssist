using FwAssist.Core;

namespace FwAssist.Helpers.Baustoffe;

/// <summary>
/// How the HOLZ tab gets to its results, one German line per step, for the screen (#103). Each line
/// shows the rule. A value the user has entered takes the place of its name, and once a step has
/// all it needs, the line ends in that step's result. Every result comes from
/// <see cref="HolzRechner"/>, so the text cannot drift from the arithmetic.
/// </summary>
public static class BaustoffeRechenweg
{
    /// <summary>Which way every result is rounded.</summary>
    public const string SichereSeite =
        "Zur sicheren Seite gerechnet: Abbrand aufgerundet, was übrig bleibt, abgerundet.";

    /// <summary>What the minutes mean, which the short hint under the field leaves out.</summary>
    public const string Brenndauer =
        "Die Minuten zählen als Vollbrand an diesem Bauteil. Ab Alarm gezählt sind sie ein Mindestwert: Der Brand lief vorher schon.";

    /// <summary>Where the rates and the method come from.</summary>
    public const string Quelle = "Quelle: DIN EN 1995-1-2, Tabelle 3.1 und 4.2.2";

    private const string Aufgerundet = ", aufgerundet ";

    /// <summary>
    /// The steps. A value that is <see langword="null"/> has not been entered, or is not valid,
    /// and its name stands in its place.
    /// </summary>
    public static IReadOnlyList<string> Holz(
        Holzart holz,
        Brandseiten seiten,
        decimal? breiteCm,
        decimal? hoeheCm,
        decimal? minuten)
    {
        var rate = HolzRechner.Abbrandrate(holz);
        HolzErgebnis? ergebnis = breiteCm is { } b && hoeheCm is { } h && minuten is { } t
            ? HolzRechner.Rechne(holz, seiten, b, h, t)
            : null;
        decimal? abbrand = minuten is { } t1 ? HolzRechner.AbbrandMm(rate, t1) : null;
        decimal? wirksam = minuten is { } t2 && abbrand is { } a
            ? HolzRechner.WirksamMm(a, HolzRechner.DurchwaermtMm(t2))
            : null;

        var lines = new List<string>
        {
            $"Abbrandrate für {Name(holz)}: {Zahl(rate)} mm/min, der Wert für Brand von mehreren Seiten.",
            Abbrand(rate, minuten, abbrand),
            Durchwaermt(minuten, abbrand, wirksam),
            Breite(seiten, breiteCm, wirksam, ergebnis),
            Hoehe(seiten, hoeheCm, wirksam, ergebnis),
            Flaeche(breiteCm, hoeheCm, ergebnis),
            Biegung(seiten, breiteCm, hoeheCm, ergebnis),
            Brenndauer,
            SichereSeite,
        };
        return lines;
    }

    /// <summary>A length in cm from millimetres, as the screen shows it: "2,4 cm".</summary>
    public static string Cm(decimal mm) => $"{Formatting.Number(mm / HolzRechner.MmJeCm, 1)} cm";

    /// <summary>A number with as many decimals as it has, and no more: "14", "0,55", "4,55".</summary>
    public static string Zahl(decimal value)
    {
        // Dividing by 1.000… drops the trailing zeros a decimal keeps, so 14.0 has no decimals.
        var normal = value / 1.0000000000000000000000000000m;
        return Formatting.Number(normal, normal.Scale);
    }

    /// <summary>A width or height left, always with its one decimal: "7,8".</summary>
    public static string Rest(decimal cm) => Formatting.Number(cm, 1);

    /// <summary>How the screen names the wood.</summary>
    public static string Name(Holzart holz) => holz switch
    {
        Holzart.Vollholz => "Vollholz aus Nadelholz",
        Holzart.Brettschichtholz => "Brettschichtholz aus Nadelholz",
        Holzart.Laubholz => "Laubholz wie Eiche",
        _ => throw new ArgumentOutOfRangeException(nameof(holz), holz, "Unbekannte Holzart."),
    };

    /// <summary>How the screen names the sides in the fire.</summary>
    public static string Name(Brandseiten seiten) => seiten switch
    {
        Brandseiten.UntenUndSeiten => "Von unten und beiden Seiten, wie ein Balken unter der Decke",
        Brandseiten.AlleSeiten => "Von allen 4 Seiten, wie eine Stütze",
        Brandseiten.EineSeite => "Nur von unten, wie eine Decke oder eine Wand",
        _ => throw new ArgumentOutOfRangeException(nameof(seiten), seiten, "Unbekannte Brandseiten."),
    };

    private static string Abbrand(decimal rate, decimal? minuten, decimal? abbrandMm)
    {
        var rule = $"Abbrand: {Zahl(rate)} mm/min × {Wert(minuten, "Brenndauer", "min")}";
        if (minuten is not { } t || abbrandMm is not { } a)
        {
            return rule + ".";
        }

        var exakt = rate * t;
        return exakt == a
            ? $"{rule} = {Zahl(a)} mm = {Cm(a)}."
            : $"{rule} = {Zahl(exakt)} mm{Aufgerundet}{Zahl(a)} mm = {Cm(a)}.";
    }

    private static string Durchwaermt(decimal? minuten, decimal? abbrandMm, decimal? wirksamMm)
    {
        var d0 = Zahl(HolzRechner.DurchwaermteSchichtMm);
        var ab = Zahl(HolzRechner.VolleSchichtAbMinuten);
        if (minuten is not { } t || abbrandMm is not { } a || wirksamMm is not { } w)
        {
            return $"Dazu {d0} mm für die durchwärmte Schicht, die nicht mehr trägt, unter {ab} min anteilig.";
        }

        var schicht = HolzRechner.DurchwaermtMm(t);
        var anteil = t >= HolzRechner.VolleSchichtAbMinuten
            ? $"Dazu {d0} mm für die durchwärmte Schicht, die nicht mehr trägt: "
            : $"Dazu die durchwärmte Schicht, die nicht mehr trägt, unter {ab} min anteilig: {d0} mm × {Zahl(t)}/{ab} = {Zahl(schicht)} mm. ";
        var summe = a + schicht;
        return summe == w
            ? $"{anteil}{Zahl(a)} mm + {Zahl(schicht)} mm = {Zahl(w)} mm = {Cm(w)}."
            : $"{anteil}{Zahl(a)} mm + {Zahl(schicht)} mm = {Zahl(summe)} mm{Aufgerundet}{Zahl(w)} mm = {Cm(w)}.";
    }

    private static string Breite(Brandseiten seiten, decimal? breiteCm, decimal? wirksamMm, HolzErgebnis? ergebnis)
    {
        var breite = Wert(breiteCm, "Breite", "cm");
        return HolzRechner.SeitenInDerBreite(seiten) == 0
            ? $"Breite, kein Brand von der Seite: {breite}{Ende(ergebnis?.RestBreiteCm, ergebnis?.IstDurchgebrannt == true)}"
            : $"Breite, Brand von beiden Seiten: {breite} − 2 × {Tiefe(wirksamMm)}{Ende(ergebnis?.RestBreiteCm, ergebnis?.IstDurchgebrannt == true)}";
    }

    private static string Hoehe(Brandseiten seiten, decimal? hoeheCm, decimal? wirksamMm, HolzErgebnis? ergebnis)
    {
        var hoehe = Wert(hoeheCm, "Höhe", "cm");
        return HolzRechner.SeitenInDerHoehe(seiten) == 2
            ? $"Höhe, Brand von oben und unten: {hoehe} − 2 × {Tiefe(wirksamMm)}{Ende(ergebnis?.RestHoeheCm, ergebnis?.IstDurchgebrannt == true)}"
            : $"Höhe, Brand nur von unten: {hoehe} − {Tiefe(wirksamMm)}{Ende(ergebnis?.RestHoeheCm, ergebnis?.IstDurchgebrannt == true)}";
    }

    private static string Flaeche(decimal? breiteCm, decimal? hoeheCm, HolzErgebnis? ergebnis)
    {
        if (ergebnis is null)
        {
            return $"Restfläche: Rest der Breite × Rest der Höhe, im Verhältnis zu {Wert(breiteCm, "Breite", "cm")} × {Wert(hoeheCm, "Höhe", "cm")}.";
        }

        var ausgang = $"{Zahl(ergebnis.AusgangsflaecheQcm)} cm²";
        return ergebnis.IstDurchgebrannt
            ? $"Restfläche: 0 cm², von {ausgang} sind das 0 %."
            : $"Restfläche: {Rest(ergebnis.RestBreiteCm)} cm × {Rest(ergebnis.RestHoeheCm)} cm = {Zahl(ergebnis.RestflaecheQcm)} cm², "
                + $"von {ausgang} sind das {Zahl(ergebnis.RestflaecheProzent)} %.";
    }

    private static string Biegung(Brandseiten seiten, decimal? breiteCm, decimal? hoeheCm, HolzErgebnis? ergebnis)
    {
        if (!HolzRechner.HatBiegewiderstand(seiten))
        {
            return "Rest-Biegewiderstand: für eine Stütze kein Wert. Ihre Knicklast sinkt schneller als ihre Fläche und hängt von ihrer Länge ab.";
        }

        if (breiteCm is not { } b || hoeheCm is not { } h || ergebnis?.Biegung is not { } biegung)
        {
            return $"Rest-Biegewiderstand, Breite × Höhe²: Rest der Breite × Rest der Höhe², im Verhältnis zu {Wert(breiteCm, "Breite", null)} × {Wert(hoeheCm, "Höhe", null)}².";
        }

        var ausgang = Zahl(biegung.Ausgang);
        return ergebnis.IstDurchgebrannt
            ? $"Rest-Biegewiderstand: 0, von {ausgang} sind das 0 %."
            : $"Rest-Biegewiderstand, Breite × Höhe²: {Rest(ergebnis.RestBreiteCm)} × {Rest(ergebnis.RestHoeheCm)}² = {Zahl(biegung.Rest)}, "
                + $"von {Zahl(b)} × {Zahl(h)}² = {ausgang} sind das {Zahl(biegung.Prozent)} %.";
    }

    private static string Tiefe(decimal? wirksamMm) => wirksamMm is { } w ? Cm(w) : "Tiefe";

    private static string Ende(decimal? restCm, bool durchgebrannt) => restCm switch
    {
        null => ".",
        _ when durchgebrannt => ": Es bleibt kein tragendes Holz.",
        { } rest => $" = {Rest(rest)} cm.",
    };

    private static string Wert(decimal? value, string name, string? unit) => value switch
    {
        { } v when unit is null => Zahl(v),
        { } v => $"{Zahl(v)} {unit}",
        _ => name,
    };
}
