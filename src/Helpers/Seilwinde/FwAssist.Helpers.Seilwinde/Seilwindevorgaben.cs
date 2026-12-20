using FwAssist.Core;

namespace FwAssist.Helpers.Seilwinde;

/// <summary>
/// Every reference value the Seilwinde helper uses, each with its source (#17). The sources:
/// <list type="bullet">
/// <item>The Bergetabelle v2 of the Landesfeuerwehrverband Kärnten (Bergetabelle below),
/// https://www.feuerwehr-ktn.at/fileadmin/user_upload/Bergetabelle_v2.pdf. It takes the Steigung in
/// Grad, counts 1 t as 10 kN and adds "Haft / Rollwiderstand + Steigungswiderstand =
/// Gesamtwiderstand", the steps the helper follows.</item>
/// <item>"Sichern und Anschlagen" of Pomp Windentechnologie GmbH (PWT below), a winch maker's user
/// guide for Feuerwehren, https://feuerwehrwinde.de/download/sichern_und_anschlagen.pdf. It is a
/// manufacturer's document; only Faustregeln and facts are taken from it.</item>
/// <item>The Staatliche Feuerwehrschule Würzburg, Modulare Truppausbildung Basis 5.8, Gerätekunde
/// Hilfeleistung (SFS below), on Feuerwehr-Lernbar.</item>
/// </list>
/// None of them is an official rule for an Einsatz in Germany, which is why every page says
/// <see cref="NurEinHinweis"/>.
/// </summary>
public static class Seilwindevorgaben
{
    /// <summary>The card on both tabs: the values are a hint, to be checked on site.</summary>
    public const string NurEinHinweis =
        "Keine amtliche Vorgabe. Ob die Werte an dieser Einsatzstelle gelten, vor Ort selbst prüfen.";

    /// <summary>The last line of ZUGKRAFT.</summary>
    public const string Richtwerte =
        "Richtwerte. Betriebsanleitung des Geräts und Tragfähigkeit der Anschlagmittel beachten.";

    /// <summary>Where the numbers come from, under the result.</summary>
    public const string Quellen =
        "Quellen: Bergetabelle des Landesfeuerwehrverbands Kärnten; PWT „Sichern und Anschlagen“; "
        + "Staatliche Feuerwehrschule Würzburg, Truppausbildung Basis 5.8.";

    /// <summary>Bergetabelle: 1 t counts as 10 kN. 10 instead of 9,81 is on the safe side.</summary>
    public const decimal KilonewtonJeTonne = 10m;

    /// <summary>
    /// What a Rolle leaves of the force through it. PWT and the SFS count without loss (2 ×, 3 ×);
    /// the helper keeps 10 % per Rolle so the Seilkraft at the device stays on the safe side.
    /// </summary>
    public const decimal WirkungsgradJeRolle = 0.9m;

    /// <summary>The most strands the helper works out: 2 Rollen, 3 Stränge.</summary>
    public const int MaxStraenge = 3;

    /// <summary>Bergetabelle: "Aufrichtekraft = halbes Fahrzeuggewicht", a Faustwert.</summary>
    public const decimal AufrichtenAnteil = 0.5m;

    /// <summary>
    /// PWT, page 19, after DIN 14584, which asks a winch to pull up to 45°: steeper is Heben.
    /// </summary>
    public const decimal HebenAbGrad = 45m;

    /// <summary>PWT, page 5: a Windenfahrzeug of 10 to 14 t holds about 50 kN on dry asphalt.</summary>
    public const decimal WindenfahrzeugHaeltKilonewton = 50m;

    /// <summary>SFS Basis 5.8, page 9: the Sicherheitsabstand is 1,5 times the wirksame Seillänge.</summary>
    public const string Sicherheitsabstand = "Sicherheitsabstand: 1,5-fache der wirksamen Seillänge.";

    public const string HebenHinweis = "Über 45° gilt als Heben: nur mit hubtauglicher Winde und Umlenkrolle.";

    public const string WindenfahrzeugHinweis =
        "Windenfahrzeug als Festpunkt: 10 bis 14 t halten auf trockenem Asphalt etwa 50 kN. "
        + "Darüber Unterlegkeile oder ein zweiter Festpunkt.";

    /// <summary>
    /// Bergetabelle, "Haft / Rollwiderstand" in kN per t, divided by <see cref="KilonewtonJeTonne"/>:
    /// the Faktor of a load that rolls. In the three Schlamm classes the vehicle is stuck, so a load
    /// that slides takes the same Faktor. For a load that slides on firm ground the Bergetabelle has
    /// no column; <see cref="Untergrundklasse.Rutscht"/> for a to d is a candidate value on the safe
    /// side until a source names one.
    /// </summary>
    public static IReadOnlyList<Untergrundklasse> Untergruende { get; } =
    [
        new(Untergrund.FesterGrund, "FESTER GRUND", string.Empty, "fester Grund", 0.04m, 0.7m),
        new(Untergrund.Wiese, "WIESE", string.Empty, "Wiese", 0.15m, 0.6m),
        new(Untergrund.Schotter, "SCHOTTER", string.Empty, "Schotter", 0.2m, 0.7m),
        new(Untergrund.Acker, "ACKER", string.Empty, "Acker", 0.25m, 0.8m),
        new(Untergrund.SchlammAchse, "SCHLAMM", "bis über Achse", "Schlamm bis über Achse", 1.0m, 1.0m),
        new(Untergrund.SchlammRaeder, "SCHLAMM", "über Räder", "Schlamm über Räder", 2.0m, 2.0m),
        new(Untergrund.SchlammAufbau, "SCHLAMM", "bis Aufbau", "Schlamm bis Aufbau", 3.0m, 3.0m),
    ];

    /// <summary>
    /// Bergetabelle, "Fahrzeuggewichte". The Geländewagen is listed as 2–3 t; the upper end is on
    /// the safe side.
    /// </summary>
    public static IReadOnlyList<Voreinstellung> Gewichte { get; } =
    [
        new("PKW", 1.5m, "t"),
        new("KLEINBUS", 1.7m, "t"),
        new("GELÄNDEWAGEN", 3m, "t"),
        new("LKW 2 ACHSEN", 18m, "t"),
        new("LKW 3 ACHSEN", 26m, "t"),
        new("LKW 4 ACHSEN", 32m, "t"),
    ];

    /// <summary>
    /// The usual Nennzugkraft in kN: Mehrzweckzug 16 and 32 kN (SFS Basis 5.8, "Z 16", "Z 32") and
    /// the Normwinde of 50 kN after DIN 14584 (PWT, page 18).
    /// </summary>
    public static IReadOnlyList<Voreinstellung> Geraete { get; } =
    [
        new("MZ 16", 16m),
        new("MZ 32", 32m),
        new("WINDE 50", 50m),
    ];

    /// <summary>
    /// The UMLENKUNGEN card "Anschlagmittel und Festpunkt": PWT, pages 5, 6, 13, 14 and 19 (the
    /// Rundschlinge after its Betriebsanleitung, DIN EN 1492-2), and the Sicherheitsabstand of the SFS.
    /// </summary>
    public static IReadOnlyList<string> AnschlagRegeln { get; } =
    [
        "Spreizwinkel über 45°: nur die halbe Tragfähigkeit ansetzen. Angaben auf dem Anschlagmittel gehen vor.",
        "Rundschlinge: Strang höchstens 60° geneigt, nicht knoten, nicht durch Ineinanderschlingen verlängern.",
        "Kein Wirbelhaken zwischen Winde und Last. Windenseil nicht als Anschlagseil und nicht über Kanten.",
        WindenfahrzeugHinweis,
        "Neigung über 45° gilt als Heben: nur mit hubtauglicher Winde und Umlenkrolle.",
        Sicherheitsabstand,
    ];
}

/// <summary>The Bergetabelle's classes of ground. The names are stored, so a value is never renamed.</summary>
public enum Untergrund
{
    FesterGrund,
    Wiese,
    Schotter,
    Acker,
    SchlammAchse,
    SchlammRaeder,
    SchlammAufbau,
}

/// <summary>Whether the load rolls on its wheels or slides. The names are stored.</summary>
public enum Lastart
{
    Rollt,
    Rutscht,
}

/// <summary>One class of ground: its button, its name in a sentence and its two Faktoren.</summary>
public sealed record Untergrundklasse(
    Untergrund Id,
    string Label,
    string Untertitel,
    string Name,
    decimal Rollt,
    decimal Rutscht)
{
    /// <summary>Whether the vehicle is stuck in Schlamm, so rolling and sliding take the same Faktor.</summary>
    public bool IsSchlamm => Id is Untergrund.SchlammAchse or Untergrund.SchlammRaeder or Untergrund.SchlammAufbau;

    public decimal Faktor(Lastart last) => last == Lastart.Rollt ? Rollt : Rutscht;
}

/// <summary>
/// A button that fills a field: its text, the value, and the unit that a second line shows it in.
/// Without a unit there is no second line, as on MZ 16, which already says its value.
/// </summary>
public sealed record Voreinstellung(string Label, decimal Wert, string Einheit = "")
{
    /// <summary>The value as it goes into the field: "1,5".</summary>
    public string Eingabe => Formatting.Number(Wert, Wert.Scale);

    /// <summary>The second line of the button, "1,5 t", or empty.</summary>
    public string Untertitel => Einheit.Length == 0 ? string.Empty : $"{Eingabe} {Einheit}";

    /// <summary>What a screen reader says for the button.</summary>
    public string Name => Einheit.Length == 0 ? Label : $"{Label}, {Untertitel}";
}
