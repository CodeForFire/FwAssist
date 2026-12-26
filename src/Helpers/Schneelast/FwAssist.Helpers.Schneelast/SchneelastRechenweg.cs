using FwAssist.Core;

namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// How the WIEGEN tab gets to its results, one German line per step, for the screen (#103). Each
/// line shows the rule; a value the user has entered takes the place of its name. Every figure
/// comes from <see cref="SchneelastRechner"/>, so the text cannot drift from the arithmetic.
/// </summary>
public static class SchneelastRechenweg
{
    /// <summary>Which way every result is rounded.</summary>
    public const string SichereSeite =
        "Zur sicheren Seite gerechnet: die Öffnung des Rohrs abgerundet, alles danach aufgerundet.";

    /// <summary>Where the formula, the correction for the pitch and the weight of ice come from.</summary>
    public const string Quelle = "Quelle: Bayerisches Bauministerium, Merkblatt „Der nächste Winter kommt bestimmt“, 2012";

    /// <summary>The steps, with what is entered so far.</summary>
    /// <param name="eingabe">What is entered on WIEGEN.</param>
    /// <param name="norm">What the ZONE tab estimates, when it is shown beside the result.</param>
    public static IReadOnlyList<string> Schritte(SchneelastEingabe eingabe, Normlast? norm = null)
    {
        ArgumentNullException.ThrowIfNull(eingabe);
        var ergebnis = eingabe.Rechne();
        var lines = new List<string> { Oeffnung(eingabe.DurchmesserCm) };
        if (eingabe.ProbenKg.Count != 1)
        {
            lines.Add(Mittel(eingabe.ProbenKg));
        }

        lines.Add(Dachflaeche(ergebnis));
        lines.Add(Eis(eingabe.EisCm, ergebnis));
        lines.Add(Grundriss(eingabe.NeigungGrad, ergebnis));
        lines.Add(Kilonewton(ergebnis));
        if (ergebnis is not null && eingabe.ProbenKg.Count > 1)
        {
            lines.Add(Schwerste(ergebnis));
        }

        lines.Add(GanzesDach(eingabe.GrundflaecheQm, ergebnis));
        lines.Add(Anteil(eingabe, ergebnis));
        if (norm is not null)
        {
            lines.Add($"Norm heute, geschätzt: {KgJeQm(norm.Kg)} = {KilonewtonJeQm(norm.Dach)}, gerechnet unter ZONE.");
        }

        lines.Add(SichereSeite);
        return lines;
    }

    /// <summary>A number with as many decimals as it has, and no more: "10", "0,71", "0,00785".</summary>
    public static string Zahl(decimal value)
    {
        // Dividing by 1.000… drops the trailing zeros a decimal keeps, so 10.0 has no decimals.
        var normal = value / 1.0000000000000000000000000000m;
        return Formatting.Number(normal, normal.Scale);
    }

    /// <summary>A load in kg/m², always whole: "107 kg/m²".</summary>
    public static string KgJeQm(decimal kg) => $"{Formatting.Number(kg, 0)} kg/m²";

    /// <summary>A load in kN/m², always with two decimals, as the Statik gives it: "1,20 kN/m²".</summary>
    public static string KilonewtonJeQm(decimal kilonewton) => $"{Formatting.Number(kilonewton, 2)} kN/m²";

    /// <summary>The whole roof, always with one decimal: "25,7 t".</summary>
    public static string Tonnen(decimal kg) => $"{Formatting.Number(SchneelastRechner.Tonnen(kg), 1)} t";

    /// <summary>A share in whole per cent: "72 %".</summary>
    public static string Prozent(decimal prozent) => $"{Formatting.Number(prozent, 0)} %";

    private static string Oeffnung(decimal? durchmesserCm)
    {
        if (durchmesserCm is not { } d)
        {
            return "Öffnung des Rohrs: π × Durchmesser² / 4.";
        }

        var qcm = SchneelastRechner.OeffnungQcm(d);
        return $"Öffnung des Rohrs: π × ({Zahl(d)} cm)² / 4 = {Zahl(qcm)} cm² = {Qm(qcm)}.";
    }

    private static string Mittel(IReadOnlyList<decimal> proben) => proben.Count == 0
        ? "Mittel: Gewicht aller Proben / Zahl der Proben."
        : $"Mittel: ({string.Join(" + ", proben.Select(p => $"{Zahl(p)} kg"))}) / {Formatting.Number(proben.Count)} = {Zahl(SchneelastRechner.MittelKg(proben))} kg.";

    private static string Dachflaeche(SchneelastErgebnis? ergebnis) => ergebnis is null
        ? "Schnee je m² Dachfläche: Gewicht / Öffnung."
        : $"Schnee je m² Dachfläche: {Zahl(ergebnis.Mittel.ProbeKg)} kg / {Qm(ergebnis.OeffnungQcm)} = {KgJeQm(ergebnis.Mittel.JeDachflaeche)}.";

    private static string Eis(decimal? eisCm, SchneelastErgebnis? ergebnis)
    {
        var rule = $"Dazu Eis, das nicht mitgewogen ist, {Zahl(SchneelastRechner.EisJeCm)} kg/m² je cm";
        if (eisCm is not { } eis)
        {
            return rule + ".";
        }

        var last = $"{rule}: {Zahl(eis)} cm × {Zahl(SchneelastRechner.EisJeCm)} = {KgJeQm(SchneelastRechner.EisLast(eis))}.";
        return ergebnis is null ? last : $"{last} Zusammen {KgJeQm(ergebnis.Mittel.MitEis)}.";
    }

    private static string Grundriss(decimal? neigungGrad, SchneelastErgebnis? ergebnis)
    {
        if (neigungGrad is not { } neigung)
        {
            return "Auf den Grundriss: Last je m² Dachfläche × 1 / cos(Dachneigung).";
        }

        var rule = $"Auf den Grundriss, bei {Zahl(neigung)}° Dachneigung × {Zahl(SchneelastRechner.Neigungsfaktor(neigung))} (1 / cos {Zahl(neigung)}°)";
        return ergebnis is null
            ? rule + "."
            : $"{rule}: {Zahl(ergebnis.Mittel.MitEis)} × {Zahl(ergebnis.Faktor)} = {KgJeQm(ergebnis.Mittel.JeGrundriss)}.";
    }

    private static string Kilonewton(SchneelastErgebnis? ergebnis)
    {
        var rule = $"{KgJeQm(SchneelastRechner.KgJeKilonewton)} zählen als 1 kN/m²";
        return ergebnis is null ? rule + "." : $"{rule}: {KilonewtonJeQm(ergebnis.Mittel.Kilonewton)}.";
    }

    private static string Schwerste(SchneelastErgebnis ergebnis)
    {
        var last = ergebnis.Schwerste;
        return $"Schwerste Probe, genauso: {Zahl(last.ProbeKg)} kg / {Qm(ergebnis.OeffnungQcm)} = {KgJeQm(last.JeDachflaeche)}, "
            + $"mit Eis {KgJeQm(last.MitEis)}, × {Zahl(ergebnis.Faktor)} = {KgJeQm(last.JeGrundriss)} = {KilonewtonJeQm(last.Kilonewton)}.";
    }

    private static string GanzesDach(decimal? grundflaecheQm, SchneelastErgebnis? ergebnis)
    {
        if (grundflaecheQm is not { } qm || ergebnis is null)
        {
            return "Ganzes Dach: Last je m² Grundriss × Grundfläche.";
        }

        var kg = SchneelastRechner.GesamtKg(ergebnis.Mittel.JeGrundriss, qm);
        return $"Ganzes Dach: {KgJeQm(ergebnis.Mittel.JeGrundriss)} × {Zahl(qm)} m² = {Formatting.Number(kg, 0)} kg = {Tonnen(kg)}.";
    }

    private static string Anteil(SchneelastEingabe eingabe, SchneelastErgebnis? ergebnis)
    {
        if (eingabe.StatikKilonewton is not { } statik || ergebnis is null)
        {
            return "Anteil an der Statik: Last / Schneelast laut Statik.";
        }

        var mittel = $"Anteil an der Statik: {Bruch(ergebnis.Mittel, statik)}";
        return eingabe.ProbenKg.Count > 1
            ? $"{mittel}, schwerste Probe {Bruch(ergebnis.Schwerste, statik)}."
            : mittel + ".";
    }

    private static string Bruch(Dachlast last, decimal statik) =>
        $"{Formatting.Number(last.Kilonewton, 2)} / {Zahl(statik)} = {Prozent(SchneelastRechner.AnteilProzent(last.Kilonewton, statik))}";

    private static string Qm(decimal qcm) => $"{Zahl(qcm / SchneelastRechner.QcmJeQm)} m²";
}
