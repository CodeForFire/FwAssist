namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>What the user chose: how much water, through which hose, with which pumps.</summary>
/// <param name="Schlauch">The hose size.</param>
/// <param name="Leitungen">The parallel lines.</param>
/// <param name="Foerderstrom">All lines together, in l/min.</param>
/// <param name="Ausgangsdruck">What every pump gives, in bar.</param>
/// <param name="Eingangsdruck">What has to arrive at the next one, in bar.</param>
/// <param name="Restdruck">
/// What has to arrive at an open Behälter at the Wasserabgabe, in bar (#304); null when a pump
/// stands there, which needs the <paramref name="Eingangsdruck"/>.
/// </param>
public sealed record Foerderauftrag(Schlauch Schlauch, int Leitungen, int Foerderstrom, decimal Ausgangsdruck, decimal Eingangsdruck, decimal? Restdruck = null)
{
    /// <summary>The hose ends in an open Behälter: the offene Schaltreihe.</summary>
    public bool IsBehaelter => Restdruck is not null;

    /// <summary>What a section may use up, in bar.</summary>
    public decimal Verfuegbar => Ausgangsdruck - Eingangsdruck;

    /// <summary>The Förderstrom is divided evenly over the lines.</summary>
    public decimal JeLeitung => (decimal)Foerderstrom / Leitungen;

    /// <summary>The friction of one line; the lines run side by side, so it is that of all.</summary>
    public Reibungswert Reibung => Schlauch.ReibungBei(JeLeitung);

    /// <summary>
    /// The distance of two pumps on the flat, rounded down to 10 m. [1], table 4, rounds 928 m up to
    /// 930 for 600 l/min at 8 bar; here a spacing never exceeds what the pressure allows.
    /// </summary>
    public int AbstandInDerEbene => InDerEbene(Verfuegbar);

    /// <summary>How far the last pump reaches on the flat, to the Behälter if there is one, rounded down to 10 m.</summary>
    public int LetzterAbstandInDerEbene => InDerEbene(Ausgangsdruck - (Restdruck ?? Eingangsdruck));

    /// <summary>
    /// The smallest pump that delivers the whole Förderstrom, which every position has to; null when
    /// one pump alone cannot.
    /// </summary>
    public Pumpentyp? Mindestpumpe =>
        Foerdervorgaben.Pumpen(Ausgangsdruck).FirstOrDefault(p => p.Nennfoerderstrom >= Foerderstrom);

    /// <summary>The pressure lost to friction over <paramref name="meter"/>, in bar.</summary>
    public decimal ReibungAuf(int meter) => meter * Reibung.BarJe100Meter / 100m;

    private int InDerEbene(decimal bar) => (int)Math.Floor(bar * 100m / Reibung.BarJe100Meter / 10m) * 10;
}
