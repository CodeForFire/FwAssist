using FwAssist.Core;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>What the user has to know about a plan before relying on it, in German, the gravest first.</summary>
public static class Foerderhinweise
{
    public static IReadOnlyList<string> Zu(Pumpenplan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var auftrag = plan.Auftrag;
        List<string> hinweise = [];
        if (plan.ZuSteilAb is { } ab)
        {
            hinweise.Add($"Ab {Anzeige.Meter(ab)} ist die Strecke zu steil für diese Einstellungen. Anderen Weg wählen.");
        }

        hinweise.AddRange(plan.Abschnitte
            .Where(a => a.NiedrigsterDruck < auftrag.Eingangsdruck && a.Von != plan.ZuSteilAb && !plan.EndetImBehaelter(a))
            .Select(a => $"Hinter Pumpe {a.Nummer} fällt der Druck auf {Anzeige.Bar(a.NiedrigsterDruck)}, weniger als der Eingangsdruck. Die nächste Pumpe früher setzen."));

        // The Schlauch has to stand it when the water stops, too.
        var grenze = auftrag.Schlauch.Arbeitsdruck;
        hinweise.AddRange(plan.Abschnitte
            .Where(a => a.Ruhedruck > grenze)
            .Select(a => $"Steht das Wasser, steigt der Druck bergab hinter Pumpe {a.Nummer} auf bis zu {Aufgerundet(a.Ruhedruck)} bar, mehr als die {Anzeige.Zahl(grenze)} bar Arbeitsdruck eines {auftrag.Schlauch.Art}-Schlauchs (DIN 14811:2008-01). Ausgangsdruck senken oder anderen Weg wählen."));

        // No source gives what a pump stands at its inlet, so that is left to the crew.
        hinweise.AddRange(plan.Abschnitte
            .Where(a => a.HoechsterDruck > auftrag.Ausgangsdruck && a.Ruhedruck <= grenze && !plan.EndetImBehaelter(a))
            .Select(a => $"Bergab steigt der Druck hinter Pumpe {a.Nummer} auf bis zu {Aufgerundet(a.HoechsterDruck)} bar. Prüfen, was die nächste Pumpe verträgt."));
        hinweise.AddRange(ZumAuftrag(auftrag));
        if (plan.Profil.MeterOhneHoehe > 0)
        {
            hinweise.Add(plan.Profil.MeterOhneHoehe >= plan.Laenge
                ? "Ohne Höhen gerechnet, als wäre alles eben. Bergauf stehen die Pumpen enger."
                : $"Für {Anzeige.Meter(plan.Profil.MeterOhneHoehe)} der Strecke fehlen Höhen. Dort ist mit gleichmäßiger Steigung gerechnet.");
        }

        return hinweise;
    }

    /// <summary>What the choices alone already bring up, before there is a route.</summary>
    public static IReadOnlyList<string> ZumAuftrag(Foerderauftrag auftrag)
    {
        ArgumentNullException.ThrowIfNull(auftrag);
        List<string> hinweise = [];
        var pumpen = Foerdervorgaben.Pumpen(auftrag.Ausgangsdruck);
        if (auftrag.Mindestpumpe is not { } pumpe)
        {
            hinweise.Add($"{Formatting.Number(auftrag.Foerderstrom)} l/min sind mehr als der Nennförderstrom einer {pumpen[^1].Name}. An jedem Standort mehrere Pumpen einplanen.");
        }
        else if (pumpe != pumpen[0])
        {
            hinweise.Add($"Jede Pumpe muss {Formatting.Number(auftrag.Foerderstrom)} l/min fördern: mindestens {pumpe.Name}.");
        }

        if (auftrag.Schlauch.Art == Schlauchart.B && auftrag.JeLeitung > Foerdervorgaben.HoechstensJeBLeitung)
        {
            hinweise.Add("Mehr als 1.000 l/min in einer B-Leitung: besser auf zwei Leitungen aufteilen.");
        }

        if (auftrag.Schlauch.PruefdruckAlt is { } alt && auftrag.Ausgangsdruck > alt)
        {
            hinweise.Add($"Ältere {auftrag.Schlauch.Art}-Schläuche (DIN 14811-1:1990) werden nur mit {Anzeige.Zahl(alt)} bar geprüft. Bei {Anzeige.Zahl(auftrag.Ausgangsdruck)} bar Ausgangsdruck nur Schläuche nach DIN 14811:2008 nehmen.");
        }

        if (auftrag.IsBehaelter)
        {
            hinweise.Add(Foerdervorgaben.VorDemBehaelter);
        }

        if (auftrag.Schlauch.IsLaengeAngenommen)
        {
            hinweise.Add($"{auftrag.Schlauch.Art}-Schläuche sind mit angenommenen {auftrag.Schlauch.LaengeMeter} m je Schlauch gezählt. Die Fachinformation legt keine Länge fest. Mit den eigenen Schläuchen vergleichen.");
        }

        return hinweise;
    }

    private static string Aufgerundet(decimal bar) => Anzeige.Zahl(Math.Ceiling(bar * 10m) / 10m);
}
