namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// The Schneelast today's norm requires of a roof, DIN EN 1991-1-3/NA:2019-04. It stands in for the
/// building's Statik only as an estimate: an older building was designed to another norm.
/// <para>
/// Every step rounds down, against the measured load, which rounds up: a roof must never look
/// stronger than it is. What the norm adds in special cases (Schneefanggitter, Verwehung,
/// Norddeutsches Tiefland, places with a value of their own) is left out for the same reason.
/// </para>
/// </summary>
/// <param name="Boden">The load on the ground (sk) in kN/m².</param>
/// <param name="Formbeiwert">The share of it that lies on a roof of this pitch (μ1).</param>
/// <param name="Dach">The load on the roof in kN/m² of the Grundriss.</param>
public sealed record Normlast(decimal Boden, decimal Formbeiwert, decimal Dach)
{
    /// <summary>The height the norm's formula ends at.</summary>
    public const decimal MaxHoehe = 1500m;

    /// <summary>What is added to the height in the formula, in metres.</summary>
    public const decimal HoehenZuschlag = 140m;

    /// <summary>What the height is divided by, in metres.</summary>
    public const decimal HoehenTeiler = 760m;

    /// <summary>The Formbeiwert of a flat or gently pitched roof.</summary>
    public const decimal FlachBeiwert = 0.8m;

    /// <summary>Up to this pitch all of <see cref="FlachBeiwert"/> counts.</summary>
    public const decimal FlachBis = 30m;

    /// <summary>From this pitch on the norm expects the snow to slide off.</summary>
    public const decimal SteilAb = 60m;

    private const decimal Hundertstel = 0.01m;

    /// <summary>The load in kg/m², a whole number.</summary>
    public decimal Kg => Dach * SchneelastRechner.KgJeKilonewton;

    /// <summary>What the formula gives, before the zone's Mindestwert.</summary>
    public static decimal Formel(Schneelastzone zone, decimal hoehe)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var h = hoehe + HoehenZuschlag;
        return Ab(zone.Erhoehung * (zone.Grundwert + (zone.Faktor * h * h / (HoehenTeiler * HoehenTeiler))));
    }

    /// <summary>The Formbeiwert μ1: 0,8 up to 30°, then falling to nothing at 60°.</summary>
    public static decimal Beiwert(decimal neigungGrad) => neigungGrad <= FlachBis
        ? FlachBeiwert
        : Ab(FlachBeiwert * Math.Max(0m, SteilAb - neigungGrad) / (SteilAb - FlachBis));

    /// <summary>The load a roof of this pitch has to carry in this zone at this height.</summary>
    public static Normlast Rechne(Schneelastzone zone, decimal hoehe, decimal neigungGrad)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var boden = Math.Max(zone.Mindestwert, Formel(zone, hoehe));
        var beiwert = Beiwert(neigungGrad);
        return new(boden, beiwert, Ab(beiwert * boden));
    }

    private static decimal Ab(decimal value) => Math.Floor(value / Hundertstel) * Hundertstel;
}
