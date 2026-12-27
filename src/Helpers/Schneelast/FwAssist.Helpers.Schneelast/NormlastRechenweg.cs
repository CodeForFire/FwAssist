using FwAssist.Core;

namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// How the ZONE tab gets to its result, one German line per step (#103). Every figure comes from
/// <see cref="Normlast"/> and <see cref="Schneelastzone"/>.
/// </summary>
public static class NormlastRechenweg
{
    /// <summary>Which way the result is rounded, and what it leaves out.</summary>
    public const string SichereSeite =
        "Zur sicheren Seite abgerundet. Nicht eingerechnet: Schneefanggitter, Verwehungen, Norddeutsches Tiefland und Orte mit eigenen Werten. Dort verlangt die Norm mehr.";

    /// <summary>Where the zones, the formula and the Formbeiwert come from.</summary>
    public const string Quelle =
        "Quelle: DIN EN 1991-1-3/NA, April 2019; Zonen der Gemeinden: DIBt, Stand 07.02.2023";

    /// <summary>Stands in for the load on a roof the norm counts no snow on.</summary>
    public const string OhneSchaetzung = "Auf dem Dach: ab 60° rechnet die Norm ohne Schnee, darum keine Schätzung.";

    /// <summary>The steps, with what is entered so far.</summary>
    public static IReadOnlyList<string> Schritte(Schneelastzone? zone, decimal? hoehe, decimal? neigung)
    {
        var last = zone is not null && hoehe is { } h && neigung is { } n ? Normlast.Rechne(zone, h, n) : null;
        return
        [
            Boden(zone, hoehe),
            Beiwert(neigung),
            neigung >= Normlast.SteilAb ? OhneSchaetzung : Dach(last),
            SichereSeite,
        ];
    }

    private static string Boden(Schneelastzone? zone, decimal? hoehe)
    {
        if (zone is null)
        {
            return "Auf dem Boden, in kN/m²: aus Zone und Höhe über dem Meer, je Zone mit einem Mindestwert.";
        }

        var ort = hoehe is { } h ? Zahl(h) : "Höhe";
        var kern = $"{Zwei(zone.Grundwert)} + {Zwei(zone.Faktor)} × (({ort} + {Zahl(Normlast.HoehenZuschlag)}) / {Zahl(Normlast.HoehenTeiler)})²";
        var formel = zone.Erhoehung > 1m ? $"{Zwei(zone.Erhoehung)} × ({kern})" : kern;
        var rule = $"Auf dem Boden, Zone {zone.Name}: {formel}";
        var mindest = $"mindestens {SchneelastRechenweg.KilonewtonJeQm(zone.Mindestwert)}";
        if (hoehe is not { } hoch)
        {
            return $"{rule}, {mindest}.";
        }

        var wert = Normlast.Formel(zone, hoch);
        var ergebnis = $"{rule} = {SchneelastRechenweg.KilonewtonJeQm(wert)}";
        return wert < zone.Mindestwert ? $"{ergebnis}, aber {mindest}." : $"{ergebnis}.";
    }

    private static string Dach(Normlast? last) => last is null
        ? "Auf dem Dach: Last auf dem Boden × Formbeiwert."
        : $"Auf dem Dach: {Zwei(last.Boden)} × {Zwei(last.Formbeiwert)} = {SchneelastRechenweg.KilonewtonJeQm(last.Dach)} = {SchneelastRechenweg.KgJeQm(last.Kg)}.";

    private static string Beiwert(decimal? neigung)
    {
        var flach = $"Formbeiwert bis {Zahl(Normlast.FlachBis)}° Dachneigung: {Zwei(Normlast.FlachBeiwert)}";
        var steil = $"{Zwei(Normlast.FlachBeiwert)} × ({Zahl(Normlast.SteilAb)} − ";
        var spanne = Zahl(Normlast.SteilAb - Normlast.FlachBis);
        return neigung switch
        {
            null => $"{flach}, darüber {steil}Dachneigung) / {spanne}.",
            <= Normlast.FlachBis => flach + ".",
            { } n => $"Formbeiwert über {Zahl(Normlast.FlachBis)}° Dachneigung: {steil}{Zahl(n)}) / {spanne} = {Zwei(Normlast.Beiwert(n))}.",
        };
    }

    private static string Zahl(decimal value) => SchneelastRechenweg.Zahl(value);

    private static string Zwei(decimal value) => Formatting.Number(value, 2);
}
