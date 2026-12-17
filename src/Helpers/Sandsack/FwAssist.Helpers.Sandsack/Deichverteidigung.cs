using FwAssist.Core;

namespace FwAssist.Helpers.Sandsack;

/// <summary>
/// What the DEICHVERTEIDIGUNG tab says (#83): the rest of the Taschenkarte Deichverteidigung, THW OV
/// Emden, Stand 12/2007 (TK, as in <see cref="Sandsackvorgaben"/>). The wording is our own and
/// states the card's facts in new sentences; no value is added, dropped or changed. Every figure
/// the RECHNER also uses comes from <see cref="Sandsackvorgaben"/>, so the two tabs cannot
/// disagree. Left out on purpose: the OV's address, the card's web addresses, its suppliers and the
/// pointer to an Excel table, because the helper works offline and names no supplier.
/// </summary>
public static class Deichverteidigung
{
    public const string Einleitung =
        "Was die Taschenkarte Deichverteidigung außer den Zahlen des RECHNERs enthält. Ein Abschnitt öffnet sich mit einem Tippen.";

    // SANDSACK
    public const string SandsackTitel = "SANDSACK";

    public const string SandsackUntertitel = "Gewicht, Füllung, Paletten, Leistung";

    /// <summary>TK, "Sandsack": weight, palette, tonne, area and volume, and the Helfer's rate.</summary>
    public static IReadOnlyList<ResultLine> SandsackWerte { get; } =
    [
        new("Ein gefüllter Sack", "15–20 kg"),
        new("Säcke auf einer Europalette", "50–70"),
        new("Eine volle Palette", "1,2–1,5 t"),
        new("Säcke je Tonne", "etwa 50"),
        new("Säcke je m²", "etwa 8"),
        new("Säcke je m³", "etwa 80"),
        new(
            "Je Helfer und Stunde",
            $"{Formatting.Number(Sandsackvorgaben.SaeckeJeHelferUndStunde, 0)}–{Formatting.Number(Sandsackvorgaben.SaeckeJeHelferUndStundeMax, 0)}"),
    ];

    public const string Fuellen =
        "Nie mehr als 20 kg einfüllen und den Sack höchstens zu zwei Dritteln füllen, dann lässt er sich besser verarbeiten.";

    public static string Leistung { get; } =
        $"Die {Formatting.Number(Sandsackvorgaben.SaeckeJeHelferUndStunde, 0)} bis {Formatting.Number(Sandsackvorgaben.SaeckeJeHelferUndStundeMax, 0)} Säcke je Helfer und Stunde gelten für eine Arbeit: entweder füllen und tragen oder verlegen.";

    // SANDSACKDAMM
    public const string DammTitel = "SANDSACKDAMM";

    public const string DammUntertitel = "Aufbau und Tabelle";

    /// <summary>TK, "Sandsackdamm, normale Stabilität"; b ≥ 2·h is <see cref="Sandsackvorgaben.BasisbreiteJeHoehe"/>.</summary>
    public const string DammNormal =
        "So viele Säcke, wie der Damm Lagen hoch wird, liegen in der Regel auch nebeneinander in der Basis. Die Basis ist mindestens doppelt so breit wie der Damm hoch: b ≥ 2·h.";

    public const string DammErhoeht = "Für einen Deich, auf den mehr Dynamik wirkt.";

    public const string VerbundTitel = "DICHTER VERBUND";

    public const string Verbund =
        "Die Säcke immer dicht im Verbund legen, dann ist der Damm nahezu undurchlässig. Zusätzliche Folie auf der Wasserseite hat sich bewährt.";

    public const string DammTabelleHinweis =
        "Säcke und Sand hängen davon ab, wie die Säcke verlegt werden. Alle Zahlen sind Näherungen, je nach Sacktyp, und zeigen nur eine Größenordnung; genau nachprüfen lassen sie sich nicht. Der RECHNER zählt mit „quer“.";

    // QUELLKADE
    public const string QuellkadeTitel = "QUELLKADE";

    public const string QuellkadeUntertitel = "Wasser tritt an einer Stelle aus";

    public const string QuellkadeWozu =
        "Tritt an einer Stelle Wasser aus, am Deich oder im Hinterland dahinter, wird die Stelle mit einer Quellkade (Ringdamm) umbaut.";

    public const string QuellkadeWirkung =
        "Sie wirkt wie kommunizierende Röhren: Das austretende Wasser staut sich in der Kade und baut Gegendruck auf, bis die Quelle nach einiger Zeit stillsteht. Dabei spült sie weniger Sediment aus, und der Deich bleibt standfest.";

    public const string Quellkade1 =
        "Die Quelle zuerst mit einem Sandsack markieren, das nimmt ihr Druck. Ein Geotextil darf zusätzlich hinein.";

    public const string Quellkade2 =
        "Etwa 1 m vor der Quelle rund 4 Säcke parallel zur Schadstelle auslegen und die Basis mindestens 4 bis 5 Säcke lang machen.";

    public const string Quellkade3 = "Die Säcke nach links und rechts an den Deich anschließen, mit rundem Abschluss.";

    public const string Quellkade4 =
        "Auf der Basis weiter aufsetzen wie beim Sandsackdamm. Dichter Verbund ist hier Pflicht. Von hinten lässt sich die Kade jederzeit erhöhen.";

    public const string Quellkade5 = "Hoch genug ist die Kade, sobald das Wasser in ihr nicht mehr steigt.";

    /// <summary>TK, "Bedarf für eine Quellkade".</summary>
    public static ResultLine QuellkadeBedarf { get; } = new(
        $"Säcke für {Formatting.Number(Sandsackvorgaben.QuellkadeHoeheZentimeter)} cm Höhe",
        $"{Formatting.Number(Sandsackvorgaben.QuellkadeSaeckeMin)}–{Formatting.Number(Sandsackvorgaben.QuellkadeSaeckeMax)}");

    public const string LeerTitel = "KADE LÄUFT LEER";

    public const string Leer =
        "Liegt zugleich auf der Wasserseite Folie über der Schadstelle, kann die Kade wieder leerlaufen. Meist zeigt das: Die Folie wirkt.";

    // DEICHFUSSSICHERUNG
    public const string DeichfussTitel = "DEICHFUSSSICHERUNG";

    public const string DeichfussUntertitel = "Sickerwasser auf der Landseite";

    public const string DeichfussWozu =
        "Sie stützt den Deichfuß zusätzlich und filtert dort, wo auf der Landseite Sickerwasser auf einer Fläche austritt.";

    public const string Deichfuss1 =
        "Zuerst einen wasserdurchlässigen Stoff oder eine Baustahlmatte auslegen. Beides zusammen geht auch.";

    public const string Deichfuss2 =
        "Darauf als Basis je 2 Säcke nebeneinander legen und bis zum nächsten Paar eine Fuge von etwa 5 cm (oder eine Fußbreite) lassen. Durch die Fuge läuft das Wasser gezielt aus dem Deich, und man sieht, wie viel es ist.";

    public const string Deichfuss3 =
        "Weitere Lagen als Auflast darauflegen, bis der Fuß stabil genug ist. Wie viel das ist, legt der Fachmann vor Ort fest.";

    public const string DurchlaessigTitel = "NUR WASSERDURCHLÄSSIG";

    public const string Durchlaessig =
        "Nie einen wasserundurchlässigen Stoff unterlegen! Geotextil oder Vlies hält das Sediment zurück und lässt die Säcke auf der ganzen Fläche drücken.";

    // AM DEICH
    public const string AmDeichTitel = "AM DEICH";

    public const string AmDeichUntertitel = "Begriffe und Idealaufbau";

    public const string BegriffeHinweis = "Zum Lesen seitlich verschieben.";

    /// <summary>TK, "Begriffe am Deich": the terms of the drawing, from the Wasserseite to the Landseite.</summary>
    public static IReadOnlyList<string> Begriffe { get; } =
    [
        "Wasserseite",
        "Flussbett",
        "Mittelwasserstand (MW)",
        "Bemessungshochwasserstand (BHW)",
        "Ufer",
        "Deichvorland",
        "wasserseitiger Deichfuß",
        "wasserseitige Berme",
        "wasserseitige Böschung",
        "Freibord",
        "Deichkrone",
        "Deichhöhe",
        "landseitige Böschung",
        "Deichverteidigungsweg",
        "landseitiger Deichfuß",
        "Deichentwässerungsgraben",
        "Deichhinterland",
        "Landseite (Binnenseite)",
    ];

    /// <summary>TK, "Idealaufbau eines Deiches", the four numbered parts.</summary>
    public static IReadOnlyList<Deichkoerper> Koerper { get; } =
    [
        new(1, "Dichtkörper, undurchlässig"),
        new(2, "Stützkörper, durchlässig"),
        new(3, "Filterkörper, stark durchlässig"),
        new(4, "Anschluss an den dichten Untergrund"),
    ];

    public const string Merke =
        "Wer einen Deich verteidigt, baut nach demselben Muster: zur Wasserseite immer etwas Dichtendes, dahinter ein Stützkörper (nicht immer nötig), zur Landseite ein Filterkörper, der Wasser aus dem Deich lässt und Sediment zurückhält.";

    public const string FlussUndSee =
        "Flussdeiche sind auf den hydrostatischen Druck des Wassers ausgelegt, Seedeiche auf den dynamischen Druck der Wellen. Darum sind sie unterschiedlich aufgebaut.";

    public const string FachmannTitel = "FACHMANN VOR ORT";

    public const string Fachmann =
        "Jeder Deich (Damm) ist für die Anforderungen an seinem Ort gebaut. Immer einen Fachmann von vor Ort hinzuziehen (TeBe Deichverteidigung).";

    // MATERIAL
    // Before Materialien: a static initializer runs in the order it is written.
    private static readonly string Sand =
        "Füllt Sandsäcke und Big Packs oder wird lose geschüttet. "
        + $"Trocken {Kilo(Sandsackvorgaben.SandTrockenMinTonnenJeKubikmeter)}–{Kilo(Sandsackvorgaben.SandTrockenMaxTonnenJeKubikmeter)} kg je m³, "
        + $"nass {Kilo(Sandsackvorgaben.SandTonnenJeKubikmeter)} kg je m³.";

    public const string MaterialTitel = "MATERIAL";

    public const string MaterialUntertitel = "Vlies, Folie, Sand, Säcke, Big Packs";

    /// <summary>TK, "Deichverteidigungsmaterialien", without the suppliers and their addresses.</summary>
    public static IReadOnlyList<Material> Materialien { get; } =
    [
        new("Vliesstoff", "Unterlage, die am Deich filtert. Meist geliefert in Bahnen von 5,80 m × 50 m."),
        new("Geotextil", "Filtert wie ein Vliesstoff. Liefergrößen auf Anfrage."),
        new("Baustahlmatte", "Lässt die Säcke einer Deichfußsicherung auf der ganzen Fläche drücken. Gibt es im Baumarkt."),
        new(
            "Folie, wasserundurchlässig",
            "Nur auf der Wasserseite, oder beim Bau eines Sandsackdamms zusammen mit loser Sandschüttung.",
            Warnung: true),
        new("Sand", Sand),
        new("Sandsack", "Aus Jute, Kunststoff (PP) oder Mischgewebe. Gepresst in Ballen zu 1.000 oder 2.000 Stück (Jute 250 kg, PP 100 kg)."),
        new("Big Pack", "Etwa 1 m × 1 m × 1 m und 1.200 bis 2.000 kg schwer. Nur mit Maschinen zu bewegen."),
    ];

    // QUELLE
    public const string Quelle = "Taschenkarte Deichverteidigung, THW Ortsverband Emden, Stand 12/2007.";

    public const string SourceNote =
        "In eigenen Worten zusammengefasst, Zahlen wie auf der Karte. Die Zeichnungen sind für diese App neu gezeichnet. Das THW hat diese App nicht geprüft oder herausgegeben.";

    private static string Kilo(decimal tonnen) => Formatting.Number(tonnen * 1000m, 0);
}

/// <summary>One numbered part of TK's Idealaufbau eines Deiches.</summary>
public sealed record Deichkoerper(int Nummer, string Text);

/// <summary>One of TK's Deichverteidigungsmaterialien; a <paramref name="Warnung"/> is shown as one.</summary>
public sealed record Material(string Name, string Text, bool Warnung = false);
