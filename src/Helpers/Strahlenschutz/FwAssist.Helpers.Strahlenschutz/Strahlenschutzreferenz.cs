using FwAssist.AppLogic.Referenz;
using FwAssist.Core;

namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>
/// The reference pages that replaced the ABSTAND and ABSPERRUNG Rechner (#113). Every section names
/// its source on screen: FwDV 500 (Stand Januar 2022), ADR Tabelle 5.1.5.3.4, and the Bundesamt für
/// Strahlenschutz (BfS) pages "Was ist ionisierende Strahlung?", "Von der Aktivität zur Dosis",
/// "Wie wirkt Strahlung?" and "Folgen eines Strahlenunfalls", and StrlSchV Anlage 18 for Gray and
/// Sievert (#287). The printed "Gedankenstütze bei
/// Strahlenschutzeinsätzen" the issue names was an outline only; nothing is taken from it.
/// <para>
/// Every value that is a number comes from <see cref="Strahlenschutzvorgaben"/> or from
/// <see cref="StrahlenRechner"/>, so the text cannot drift from the constants. A number and its unit
/// are joined by a no-break space, so a phone never wraps them apart.
/// </para>
/// </summary>
public static class Strahlenschutzreferenz
{
    /// <summary>The no-break space between a number and its unit.</summary>
    public const string Nbsp = " ";

    /// <summary>The dose rate the Abstandsgesetz table starts from, in µSv/h at 1 m.</summary>
    public const decimal AbstandsgesetzBeispiel = 100m;

    private const string FwDv = "FwDV" + Nbsp + "500 (2022)";

    /// <summary>The distances of the Abstandsgesetz table, in metres, from 100 µSv/h at 1 m.</summary>
    public static readonly IReadOnlyList<decimal> AbstandsgesetzMeter = [1m, 2m, 4m, 10m];

    public static readonly ReferenzAbschnitt Versandstuecke = new(
        "VERSANDSTÜCK-KATEGORIEN",
        [
            new("I-WEISS", $"Zettel 7A. TKZ 0. Oberfläche höchstens {MilliProStunde(Strahlenschutzvorgaben.OberflaecheIWeiss)}."),
            new("II-GELB", $"Zettel 7B. TKZ über 0 bis {Wie(Strahlenschutzvorgaben.TkzIIGelbBis)}. Oberfläche höchstens {MilliProStunde(Strahlenschutzvorgaben.OberflaecheIIGelb)}."),
            new("III-GELB", $"Zettel 7C. TKZ über {Wie(Strahlenschutzvorgaben.TkzIIGelbBis)} bis {Wie(Strahlenschutzvorgaben.TkzIIIGelbBis)}. Oberfläche höchstens {MilliProStunde(Strahlenschutzvorgaben.OberflaecheIIIGelb)}."),
            new(
                "III-GELB",
                $"TKZ über {Wie(Strahlenschutzvorgaben.TkzIIIGelbBis)} oder Oberfläche über {MilliProStunde(Strahlenschutzvorgaben.OberflaecheIIIGelb)} " + $"(höchstens {MilliProStunde(Strahlenschutzvorgaben.OberflaecheAusschliesslich)}): nur unter ausschließlicher Verwendung."),
        ],
        [
            "Stufen TKZ und Oberfläche verschieden ein, gilt die höhere Kategorie.",
            "Die Kategorien sind nicht die Gefahrengruppen IA bis IIIA.",
        ],
        "Quelle: ADR Tabelle 5.1.5.3.4; " + FwDv + " 2.4.1.");

    public static readonly ReferenzAbschnitt Referenzwerte = new(
        "REFERENZWERTE",
        [
            new(
                Milli(Strahlenschutzvorgaben.ReferenzwertAusbildung),
                $"Aus- und Fortbildung: Die Körperdosis darf {Milli(Strahlenschutzvorgaben.ReferenzwertAusbildung)} pro Kalenderjahr nicht überschreiten."),
            new(
                Milli(Strahlenschutzvorgaben.ReferenzwertSachgueter),
                $"Einsatz zum Schutz der Umwelt oder von Sachgütern. Früher {Milli(Strahlenschutzvorgaben.ReferenzwertSachgueterFrueher)}: " + $"ältere Dosiswarngeräte dürfen weiter {Milli(Strahlenschutzvorgaben.ReferenzwertSachgueterFrueher)} nutzen."),
            new(Milli(Strahlenschutzvorgaben.ReferenzwertMenschen), "Einsatz zum Schutz von Menschenleben oder der Gesundheit."),
            new(
                Milli(Strahlenschutzvorgaben.ReferenzwertRettung),
                "Einmal im Leben je Einsatzkraft. Einsatz zur Rettung von Menschenleben, zur Vermeidung schwerer strahlungsbedingter Gesundheitsschäden oder zur Vermeidung oder Bekämpfung einer Katastrophe."),
            new(
                Milli(Strahlenschutzvorgaben.ReferenzwertAusnahme),
                $"Nur in Ausnahmefällen, von der Einsatzleitung festgelegt, wenn {Milli(Strahlenschutzvorgaben.ReferenzwertRettung)} überschritten werden können."),
        ],
        [
            $"Über {Milli(Strahlenschutzvorgaben.ReferenzwertMenschen)} nur Freiwillige: vorher informiert, mit Zustimmung. Die Einsatzleitung fragt an der Einsatzstelle.",
            $"Frauen im gebärfähigen Alter: Gebärmutter höchstens {Milli(Strahlenschutzvorgaben.GebaermutterProMonat)} im Monat.",
            "Einsatzdauer in h = Referenzwert in mSv ÷ Dosisleistung in mSv/h.",
        ],
        "Quelle: " + FwDv + " 2.3.2 und 2.4.1; §" + Nbsp + "114 StrlSchG.");

    public static readonly ReferenzAbschnitt VierA = new(
        "4A-REGEL",
        [
            new("Abstand halten", "Möglichst große Distanz zur Gefahrenquelle. Absperrung nutzen, Distanzwerkzeuge einsetzen."),
            new("Aufenthalts­dauer begrenzen", "So kurz wie möglich im Gefahrenbereich, um Strahlenexposition und Kontamination gering zu halten."),
            new("Abschirmung nutzen", "Deckung, bauliche Abschirmung, Schutzkleidung oder Atemschutz."),
            new("Aktivität begrenzen", "Freigesetzte oder wirksame Aktivität und ihre Ausbreitung gering halten, z. B. eindämmen."),
        ],
        [],
        "Quelle: " + FwDv + " 2.4.2.2 und Anlage" + Nbsp + "2.");

    public static readonly ReferenzAbschnitt Gefahrengruppen = new(
        "GEFAHRENGRUPPEN",
        [
            new("IA", "Bis zum 10⁴-fachen der Freigrenze. Umschlossene Stoffe geprüfter Bauart und Typ-B- oder Typ-C-Behälter bis zum 10⁷-fachen."),
            new("IIA", "Über dem 10⁴-fachen bis zum 10⁷-fachen der Freigrenze."),
            new("IIIA", "Über dem 10⁷-fachen der Freigrenze, Kernbrennstoffe nach Atomgesetz (AtG), oder ein Bereich, der eine sachkundige Person braucht."),
        ],
        [
            "Bereiche sind am Zugang gekennzeichnet und im Feuerwehrplan eingetragen.",
            "IIIA mit Kernbrennstoffen nie ohne Strahlenschutzbeauftragten betreten, auch nicht zur Menschenrettung.",
        ],
        "Quelle: " + FwDv + " 2.1, 2.2 und 2.4.2.5.");

    public static readonly ReferenzAbschnitt Grundsaetze = new(
        "GRUNDSÄTZE IM EINSATZ",
        [
            new(
                MikroProStunde(Strahlenschutzvorgaben.GrenzwertGefahrenbereich),
                $"Grenze des Gefahrenbereichs: außerhalb höchstens {MikroProStunde(Strahlenschutzvorgaben.GrenzwertGefahrenbereich)} Gamma. Mit dem Dosisleistungswarngerät laufend prüfen."),
            new("Form" + Nbsp + "2", "Ohne ausreichende Erkenntnisse mit Schutzkleidung Form" + Nbsp + "2 erkunden."),
            new("3 × Null", "Kontaminiert ist, was mehr als die dreifache Nullrate zeigt. Die Nullrate vorher außerhalb messen."),
        ],
        [
            "Kontaminierte oder verdächtige Bereiche gehören in den Gefahrenbereich.",
            "Nichts verbreiten: Türen zu Kontrollbereichen schließen, sparsam löschen, verrauchte Bereiche nicht ins Freie entlüften.",
            "Menschenrettung in IIA und IIIA: mindestens Isoliergerät, Form" + Nbsp + "1, Personendosimeter und Dosiswarngerät. Bei Transportunfällen auch ohne Dosimeter, mit Flammschutzhaube und Kleidung nach EN" + Nbsp + "469.",
        ],
        "Quelle: " + FwDv + " 2.4.1, 2.4.2.1 und 2.4.2.3 bis 2.4.2.5.");

    public static readonly ReferenzAbschnitt Sonderausruestung = new(
        "SONDERAUSRÜSTUNG",
        [
            new("Dosiswarngerät", "Warnt beim befohlenen Referenzwert. Bei Form" + Nbsp + "1 und 2 im Brustbereich, bei Form" + Nbsp + "3 im Anzug."),
            new("Dosisleistungs­messgerät", "Gamma-Dosisleistung am Ort. Alpha und Beta nur mit Außensonde."),
            new(
                "Dosisleistungs­warngerät",
                $"Auf {MikroProStunde(Strahlenschutzvorgaben.GrenzwertGefahrenbereich)} eingestellt: markiert die Grenze des Gefahrenbereichs."),
            new("Kontaminations­nachweisgerät", "Prüft Personen und Material, bevor sie den Gefahrenbereich verlassen."),
        ],
        [
            "Je Gruppe: Schutzausrüstung mit Personendosimeter und Dosiswarngerät für mindestens 6" + Nbsp + "Einsatzkräfte, 2 Dosisleistungsmessgeräte, 1 Dosisleistungswarngerät, 1 Kontaminationsnachweisgerät.",
        ],
        "Quelle: " + FwDv + " 2.3.");

    public static readonly ReferenzAbschnitt Strahlenarten = new(
        "STRAHLENARTEN",
        [
            new(
                "Alpha",
                "In Luft wenige Zentimeter. Ein Blatt Papier schirmt ab. Von außen nur in die äußere Hautschicht; eingeatmet oder verschluckt schädigt sie das Gewebe besonders stark."),
            new(
                "Beta",
                "In Luft Zentimeter bis Meter, im Gewebe Millimeter bis Zentimeter. Ein einige Millimeter dickes Aluminiumblech schirmt ab."),
            new(
                "Gamma",
                "Durchdringt Materie sehr leicht und dringt tief ins Gewebe. Abschirmung nur mit schweren Stoffen wie Blei oder Beton."),
            new(
                "Neutronen",
                "Von Luft kaum geschwächt. Abschirmung aufwendig: wasserstoffreiche Stoffe wie Wasser, dazu Blei gegen die entstehende Gammastrahlung."),
        ],
        [
            "Vor direkter Gammastrahlung von außen können Einsatzkräfte nicht geschützt werden.",
            "Messgeräte der Feuerwehr messen Gamma. Alpha und Beta nur mit Außensonde.",
        ],
        "Quelle: BfS, „Was ist ionisierende Strahlung?“; " + FwDv + " 2.3.2 und 2.4.1.");

    public static readonly ReferenzAbschnitt Begriffe = new(
        "BEGRIFFE",
        [
            new("Bq", "Aktivität: Atomkerne, die pro Sekunde zerfallen. 1" + Nbsp + "MBq = 1.000.000" + Nbsp + "Bq."),
            new("Sv", "Dosis. 1" + Nbsp + "Sv = 1.000" + Nbsp + "mSv = 1.000.000" + Nbsp + "µSv."),
            new("Sv/h", "Dosisleistung: Dosis pro Stunde. Einsatzdauer = Referenzwert ÷ Dosisleistung."),
        ],
        [],
        "Quelle: BfS, „Von der Aktivität zur Dosis“; " + FwDv + " 2.3.2.");

    public static readonly ReferenzAbschnitt Abstandsgesetz = new(
        "ABSTANDSGESETZ",
        [.. AbstandsgesetzMeter.Select(AbstandsgesetzZeile)],
        [
            "Doppelter Abstand: ein Viertel der Dosisleistung. Halber Abstand: das Vierfache.",
            "Gilt für eine punktförmige Quelle. Zur sicheren Seite aufgerundet, wie im TKZ-Rechner.",
        ],
        "Quelle: Abstandsquadratgesetz 1/r², wie der TKZ-Rechner.");

    public static readonly ReferenzAbschnitt Wirkung = new(
        "BIOLOGISCHE WIRKUNG",
        [
            new("über 0,5" + Nbsp + "Sv", "Typischer Schwellenwert (500" + Nbsp + "mSv): erst darüber treten akute Schäden in nennenswertem Ausmaß auf."),
            new("unter 1" + Nbsp + "Sv", "In der Regel keine Beschwerden."),
            new("1 bis 6" + Nbsp + "Sv", "Typische Veränderungen im Blutbild."),
            new("5 bis 20" + Nbsp + "Sv", "Schäden an der Magen-Darm-Schleimhaut."),
            new("über 15" + Nbsp + "Sv", "Kaum Überlebenschancen, auch bei bester Versorgung."),
        ],
        [
            "Bei Gamma und Beta ist 1" + Nbsp + "Gy (Gray) = 1" + Nbsp + "Sv. Bei Alpha und Neutronen sind es mehr" + Nbsp + "Sv.",
            "Krebs kann schon nach niedrigen Dosen entstehen, oft Jahre später. Je kleiner die Dosis, desto seltener; die Schwere hängt nicht von der Dosis ab.",
        ],
        "Quelle: BfS, „Wie wirkt Strahlung?“ und „Folgen eines Strahlenunfalls“; StrlSchV Anlage" + Nbsp + "18.");

    /// <summary>The sections of a tab, top to bottom. TKZ shows its Rechner above them.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Of(Modus modus) => modus switch
    {
        Modus.Einsatz => [Referenzwerte, VierA, Gefahrengruppen, Grundsaetze, Sonderausruestung],
        Modus.Strahlung => [Strahlenarten, Begriffe, Abstandsgesetz, Wirkung],
        _ => [Versandstuecke],
    };

    /// <summary>One row of the Abstandsgesetz table: the distance, and the dose rate the TKZ-Rechner gives there.</summary>
    private static ReferenzZeile AbstandsgesetzZeile(decimal meter) => new(
        Joined(StrahlenRechenweg.Meter(meter)),
        Joined(StrahlenRechenweg.Dosis(StrahlenRechner.Abstand(AbstandsgesetzBeispiel, Strahlenschutzvorgaben.TkzBezugsabstandMeter, meter))));

    private static string Milli(decimal value) => Wie(value) + Nbsp + "mSv";

    private static string MilliProStunde(decimal value) => Wie(value) + Nbsp + "mSv/h";

    private static string MikroProStunde(decimal value) => Wie(value) + Nbsp + "µSv/h";

    private static string Joined(string text) => text.Replace(' ', ' ');

    /// <summary>A number with as many decimals as it was written with: "20", "0,005", "0,5".</summary>
    private static string Wie(decimal value) => Formatting.Number(value, value.Scale);
}
