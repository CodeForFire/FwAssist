namespace FwAssist.Helpers.Baustoffe;

/// <summary>
/// The cross-section to scale, for the drawing beside the results: the whole member is the
/// charred wood, the heated layer lies inside it, and what still carries inside that. A side in
/// the fire is marked on the drawing.
/// </summary>
public sealed record Querschnittbild(
    double Breite,
    double Hoehe,
    Rechteck Durchwaermt,
    Rechteck Rest,
    bool FeuerLinks,
    bool FeuerRechts,
    bool FeuerOben,
    bool FeuerUnten)
{
    /// <summary>The widest the drawing gets.</summary>
    public const double MaxBreite = 110;

    /// <summary>The tallest the drawing gets.</summary>
    public const double MaxHoehe = 160;

    /// <summary>How far the drawing sits in from the edge of its canvas, room for the fire's lines.</summary>
    public const double Rand = 4;

    /// <summary>Where the line of a fire on the right starts, a pixel clear of the wood.</summary>
    public double RechteKante => Rand + Breite + 1;

    /// <summary>Where the line of a fire below starts, a pixel clear of the wood.</summary>
    public double UntereKante => Rand + Hoehe + 1;

    /// <summary>The member as the user entered it, with what the fire left, to the same scale.</summary>
    public static Querschnittbild Of(Brandseiten seiten, decimal breiteCm, decimal hoeheCm, HolzErgebnis ergebnis)
    {
        ArgumentNullException.ThrowIfNull(ergebnis);
        var b = (double)breiteCm;
        var h = (double)hoeheCm;
        var scale = Math.Min(MaxBreite / b, MaxHoehe / h);
        var links = HolzRechner.SeitenInDerBreite(seiten) > 0;
        var oben = HolzRechner.SeitenInDerHoehe(seiten) > 1;
        var kohle = (double)(ergebnis.AbbrandMm / HolzRechner.MmJeCm) * scale;
        var wirksam = (double)(ergebnis.WirksamMm / HolzRechner.MmJeCm) * scale;

        return new Querschnittbild(
            b * scale,
            h * scale,
            Innen(b * scale, h * scale, links, oben, kohle),
            new Rechteck(
                links ? wirksam : 0,
                oben ? wirksam : 0,
                (double)ergebnis.RestBreiteCm * scale,
                (double)ergebnis.RestHoeheCm * scale),
            links,
            links,
            oben,
            FeuerUnten: true);
    }

    // What lies inside a layer this thick on the sides in the fire; no width or height once it meets.
    private static Rechteck Innen(double breite, double hoehe, bool links, bool oben, double schicht) =>
        new(
            links ? schicht : 0,
            oben ? schicht : 0,
            Math.Max(0, breite - ((links ? 2 : 0) * schicht)),
            Math.Max(0, hoehe - ((oben ? 2 : 1) * schicht)));
}
