using FwAssist.Core;

namespace FwAssist.Helpers.Sandsack;

/// <summary>
/// Every reference value the Sandsack helper uses. All of them come from one source, the
/// "Taschenkarte Deichverteidigung" of the THW Ortsverband Emden, Stand 12/2007 (TK below), the
/// card attached to #19. The card itself calls its figures "nur ca. Werte; Abhängig vom
/// Sandsacktyp", which is why the screen calls the results Richtwerte.
/// <para>
/// Two other calculators were weighed and not used for numbers: THW Markt Schwaben's
/// Sandsackrechner does not publish how it counts, and THW Hamburg-Nord's table gives fewer sacks
/// and leaves filling and transport out.
/// </para>
/// </summary>
public static class Sandsackvorgaben
{
    /// <summary>
    /// TK, table "Sandsackdamm": sacks and sand per metre of Sandsackdamm, by height. The card lists
    /// each height for a dam of 1 m, 5 m and 100 m. Each value here is the largest per-metre figure of
    /// those three rows, in the column "quer verlegt", which needs more sacks than "längs verlegt",
    /// and the upper end of the sand range ("min - max"). Only the sand for 2,0 m comes from the 5 m
    /// row (48 m³, so 9,6 m³ per metre); every other value is the 1 m row's.
    /// </summary>
    public static IReadOnlyList<Dammstufe> Dammstufen { get; } =
    [
        new(0.5m, 45m, 1m),
        new(1.0m, 160m, 3m),
        new(1.5m, 350m, 6m),
        new(2.0m, 580m, 9.6m),
    ];

    /// <summary>
    /// TK, table "Sandsackdamm", whole: a dam of 1 m, 5 m and 100 m, each at 0,5 to 2,0 m high,
    /// with the sand as "min - max" and the sacks "längs verlegt" and "quer verlegt". Shown as it
    /// stands on the DEICHVERTEIDIGUNG tab. Each of <see cref="Dammstufen"/> is the largest per-metre
    /// figure of its height here, which a test holds.
    /// </summary>
    public static IReadOnlyList<Dammzeile> Dammtabelle { get; } =
    [
        new(1m, 0.5m, 1m, 1m, 30, 45),
        new(1m, 1.0m, 2m, 3m, 120, 160),
        new(1m, 1.5m, 4m, 6m, 260, 350),
        new(1m, 2.0m, 7m, 9m, 450, 580),
        new(5m, 0.5m, 3m, 4m, 160, 220),
        new(5m, 1.0m, 10m, 13m, 600, 800),
        new(5m, 1.5m, 21m, 28m, 1300, 1750),
        new(5m, 2.0m, 35m, 48m, 2250, 2900),
        new(100m, 0.5m, 55m, 70m, 3200, 4300),
        new(100m, 1.0m, 190m, 260m, 11800, 15800),
        new(100m, 1.5m, 420m, 560m, 25800, 34500),
        new(100m, 2.0m, 700m, 930m, 45000, 57500),
    ];

    /// <summary>
    /// TK, "Deichfusssicherung", the table "Lagen (m) / Höhe (m) / Sandsäcke / m²": 1 to 5 Lagen,
    /// 0,1 m each, 8 - 10 sacks per m² and Lage.
    /// </summary>
    public static IReadOnlyList<Fusslage> Fusslagen { get; } =
    [
        new(1, 0.1m, 8, 10),
        new(2, 0.2m, 16, 20),
        new(3, 0.3m, 24, 30),
        new(4, 0.4m, 32, 40),
        new(5, 0.5m, 40, 50),
    ];

    /// <summary>
    /// TK, "Sandsack": "40 - 60 Sandsäcke / Helfer / Stunde (entw. Füllen/Transport od. Verlegen)".
    /// The lower end, so the time errs long.
    /// </summary>
    public const decimal SaeckeJeHelferUndStunde = 40m;

    /// <summary>The upper end of TK's rate; shown on the DEICHVERTEIDIGUNG tab, never planned with.</summary>
    public const decimal SaeckeJeHelferUndStundeMax = 60m;

    /// <summary>TK, "Bedarf für eine Quellkade": "Höhe von 80cm, etwa 800 - 1000 Sandsäcke".</summary>
    public const int QuellkadeHoeheZentimeter = 80;

    /// <summary>The lower end of <see cref="QuellkadeHoeheZentimeter"/>'s sacks.</summary>
    public const int QuellkadeSaeckeMin = 800;

    /// <summary>The upper end of <see cref="QuellkadeHoeheZentimeter"/>'s sacks.</summary>
    public const int QuellkadeSaeckeMax = 1000;

    /// <summary>
    /// The two jobs TK's rate counts separately: a sack is filled and carried once, and laid once.
    /// </summary>
    public const int ArbeitsgaengeJeSack = 2;

    /// <summary>
    /// TK, "Deichverteidigungsmaterialien", Sand: "Gewicht trocken 1.200 - 1.600 Kg/m³; naß
    /// 2.000 Kg/m³", in tonnes. The wet figure, the heaviest, so a load errs heavy.
    /// </summary>
    public const decimal SandTonnenJeKubikmeter = 2m;

    /// <summary>
    /// TK, "Deichverteidigungsmaterialien", Sand: "Gewicht trocken 1.200 - 1.600 Kg/m³", the lower
    /// end, in tonnes. Shown to explain the span only. No result is planned with it.
    /// </summary>
    public const decimal SandTrockenMinTonnenJeKubikmeter = 1.2m;

    /// <summary>The upper end of TK's dry weight; see <see cref="SandTrockenMinTonnenJeKubikmeter"/>.</summary>
    public const decimal SandTrockenMaxTonnenJeKubikmeter = 1.6m;

    /// <summary>TK, "Sandsackdamm, normale Stabilität": "b = > 2*h".</summary>
    public const decimal BasisbreiteJeHoehe = 2m;

    /// <summary>Named on screen, and no more than named.</summary>
    public const string Quellen =
        "Quelle: Taschenkarte Deichverteidigung, THW OV Emden, Stand 12/2007. "
        + "Keine dieser Stellen hat diese App geprüft oder herausgegeben.";
}

/// <summary>
/// One row of TK's table "Sandsackdamm": a dam up to <paramref name="HoeheMeter"/> high needs
/// <paramref name="SaeckeJeMeter"/> sacks and <paramref name="SandKubikmeterJeMeter"/> m³ sand per
/// metre of length.
/// </summary>
public sealed record Dammstufe(decimal HoeheMeter, decimal SaeckeJeMeter, decimal SandKubikmeterJeMeter);

/// <summary>
/// One row of TK's table "Sandsackdamm": a dam <paramref name="LaengeMeter"/> long and
/// <paramref name="HoeheMeter"/> high takes <paramref name="SandMinKubikmeter"/> to
/// <paramref name="SandMaxKubikmeter"/> m³ sand, and <paramref name="SaeckeLaengs"/> sacks laid
/// längs or <paramref name="SaeckeQuer"/> laid quer.
/// </summary>
public sealed record Dammzeile(
    decimal LaengeMeter,
    decimal HoeheMeter,
    decimal SandMinKubikmeter,
    decimal SandMaxKubikmeter,
    int SaeckeLaengs,
    int SaeckeQuer)
{
    public string Laenge => Formatting.Number(LaengeMeter, 0);

    public string Hoehe => Formatting.Number(HoeheMeter, 1);

    public string Sand => SandMinKubikmeter == SandMaxKubikmeter
        ? Formatting.Number(SandMinKubikmeter, 0)
        : $"{Formatting.Number(SandMinKubikmeter, 0)}–{Formatting.Number(SandMaxKubikmeter, 0)}";

    public string Laengs => Formatting.Number(SaeckeLaengs);

    public string Quer => Formatting.Number(SaeckeQuer);
}

/// <summary>
/// One row of TK's Deichfußsicherung table: <paramref name="Lagen"/> layers make it
/// <paramref name="HoeheMeter"/> high and take <paramref name="SaeckeMin"/> to
/// <paramref name="SaeckeMax"/> sacks per m².
/// </summary>
public sealed record Fusslage(int Lagen, decimal HoeheMeter, int SaeckeMin, int SaeckeMax)
{
    public string Anzahl => Formatting.Number(Lagen);

    public string Hoehe => Formatting.Number(HoeheMeter, 1);

    public string Saecke => $"{Formatting.Number(SaeckeMin)}–{Formatting.Number(SaeckeMax)}";
}
