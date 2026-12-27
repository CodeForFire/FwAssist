namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// A Schneelastzone of DIN EN 1991-1-3/NA:2019-04 and its formula for the load on the ground:
/// <c>Erhoehung × (Grundwert + Faktor × ((Höhe + 140) / 760)²)</c>, at least <c>Mindestwert</c>.
/// </summary>
/// <param name="Name">As the DIBt's list names it: "1", "1a", "2", "2a" or "3".</param>
/// <param name="Grundwert">The part that does not depend on the height, in kN/m².</param>
/// <param name="Faktor">The part that grows with the height, in kN/m².</param>
/// <param name="Mindestwert">The least load of the zone, in kN/m².</param>
/// <param name="Erhoehung">1,25 for the zones 1a and 2a, else 1.</param>
public sealed record Schneelastzone(string Name, decimal Grundwert, decimal Faktor, decimal Mindestwert, decimal Erhoehung = 1m)
{
    /// <summary>Every zone, from the least snow to the most.</summary>
    public static IReadOnlyList<Schneelastzone> Alle { get; } =
    [
        new("1", 0.19m, 0.91m, 0.65m),
        new("1a", 0.19m, 0.91m, 0.81m, 1.25m),
        new("2", 0.25m, 1.91m, 0.85m),
        new("2a", 0.25m, 1.91m, 1.06m, 1.25m),
        new("3", 0.31m, 2.91m, 1.10m),
    ];

    /// <summary>The zone of that name, or <see langword="null"/>.</summary>
    public static Schneelastzone? Finde(string? name) =>
        Alle.FirstOrDefault(z => string.Equals(z.Name, name, StringComparison.Ordinal));
}
