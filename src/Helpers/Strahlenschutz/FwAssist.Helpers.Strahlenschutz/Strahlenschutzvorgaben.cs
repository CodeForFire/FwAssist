namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>
/// Every reference value the Strahlenschutz helper uses, each with its source:
/// <list type="bullet">
/// <item>ADR: ADR 5.1.5.3.1, how the Transportkennzahl (TKZ, Transport Index) is set; 5.2.2.2.2, the
/// Gefahrzettel 7B and 7C the screen shows; 5.2.2.1.11.1, labels on two opposite sides of the package;
/// 5.4.1.2.5.1, the TKZ in the Beförderungspapier (#112); Tabelle 5.1.5.3.4, the Kategorien of a
/// Versandstück (#113).</item>
/// <item>FwDV 500: Feuerwehr-Dienstvorschrift 500 "Einheiten im ABC-Einsatz", Stand Januar 2022,
/// for the Referenzwerte and the Grenze des Gefahrenbereichs (#113).</item>
/// </list>
/// </summary>
public static class Strahlenschutzvorgaben
{
    /// <summary>
    /// ADR 5.1.5.3.1 (a) and (b): the TKZ is the highest dose rate at 1 m from the package's outer
    /// surface in mSv/h, times 100. So 1 TKZ is 0,01 mSv/h, which is 10 µSv/h, at 1 m. ADR rounds the
    /// TKZ up to one decimal, so the dose rate it gives is an upper bound for an undamaged package.
    /// </summary>
    public const decimal MikrosievertProStundeJeTkz = 10m;

    /// <summary>
    /// ADR 5.1.5.3.1 (c): a value of 0,05 or less may be given as 0. A TKZ of 0 is therefore counted as
    /// 0,05, the most it can stand for.
    /// </summary>
    public const decimal TkzNullBis = 0.05m;

    /// <summary>The distance the TKZ refers to, in metres (ADR 5.1.5.3.1 (a)).</summary>
    public const decimal TkzBezugsabstandMeter = 1m;

    /// <summary>
    /// FwDV 500 2.4.2.1: outside the Gefahrenbereich the Gamma dose rate does not exceed 25 µSv/h, and
    /// 2.3.2: the Dosisleistungswarngerät is set to it.
    /// </summary>
    public const decimal GrenzwertGefahrenbereich = 25m;

    /// <summary>FwDV 500 2.4.1: Referenzwert in mSv for an Einsatz zum Schutz der Umwelt oder von Sachgütern.</summary>
    public const decimal ReferenzwertSachgueter = 20m;

    /// <summary>FwDV 500 2.4.1, footnote 2: the former value, which older Dosiswarngeräte may still use.</summary>
    public const decimal ReferenzwertSachgueterFrueher = 15m;

    /// <summary>FwDV 500 2.4.1: Referenzwert in mSv for an Einsatz zum Schutz von Menschenleben oder der Gesundheit.</summary>
    public const decimal ReferenzwertMenschen = 100m;

    /// <summary>FwDV 500 2.4.1: Referenzwert in mSv for an Einsatz zur Rettung von Menschenleben, once in a life.</summary>
    public const decimal ReferenzwertRettung = 250m;

    /// <summary>FwDV 500 2.4.1: the raised Referenzwert in mSv the Einsatzleitung may set in an exceptional case.</summary>
    public const decimal ReferenzwertAusnahme = 500m;

    /// <summary>FwDV 500 2.4.1: the Körperdosis in mSv per Kalenderjahr in Aus- und Fortbildung.</summary>
    public const decimal ReferenzwertAusbildung = 1m;

    /// <summary>FwDV 500 2.4.1, footnote 2 (§ 114 (1) with § 78 (4) StrlSchG): Organdosis der Gebärmutter in mSv per month.</summary>
    public const decimal GebaermutterProMonat = 2m;

    /// <summary>ADR Tabelle 5.1.5.3.4: highest dose rate at the surface in mSv/h for I-WEISS.</summary>
    public const decimal OberflaecheIWeiss = 0.005m;

    /// <summary>ADR Tabelle 5.1.5.3.4: highest dose rate at the surface in mSv/h for II-GELB.</summary>
    public const decimal OberflaecheIIGelb = 0.5m;

    /// <summary>ADR Tabelle 5.1.5.3.4: highest dose rate at the surface in mSv/h for III-GELB.</summary>
    public const decimal OberflaecheIIIGelb = 2m;

    /// <summary>ADR Tabelle 5.1.5.3.4: the surface limit in mSv/h for III-GELB unter ausschließlicher Verwendung.</summary>
    public const decimal OberflaecheAusschliesslich = 10m;

    /// <summary>ADR Tabelle 5.1.5.3.4: the highest TKZ of II-GELB.</summary>
    public const decimal TkzIIGelbBis = 1m;

    /// <summary>ADR Tabelle 5.1.5.3.4: the highest TKZ of III-GELB without ausschließliche Verwendung.</summary>
    public const decimal TkzIIIGelbBis = 10m;

    /// <summary>Named on screen, and no more than named. A number and its unit never wrap apart.</summary>
    public const string Quellen =
        "Quellen: ADR 5.1.5.3.1 (TKZ), 5.2.2.1.11.1 und 5.2.2.2.2 (Gefahrzettel), "
        + "5.4.1.2.5.1 (Beförderungspapier). "
        + "Keine dieser Stellen hat diese App geprüft oder herausgegeben.";
}
