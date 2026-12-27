namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>One hose size, with what its source says about it; see <see cref="Foerdervorgaben"/>.</summary>
/// <param name="Art">The size.</param>
/// <param name="Nennweite">The size as the crew says it, in mm.</param>
/// <param name="LiterJeMeter">The water one metre holds, from the inner diameter, rounded to 0.01 l.</param>
/// <param name="LaengeMeter">The length of one Schlauch.</param>
/// <param name="Arbeitsdruck">What it stands in use, in bar, for a Schlauch to DIN 14811:2008-01.</param>
/// <param name="Reibung">The friction of one line, by rising Förderstrom.</param>
/// <param name="ReibungQuelle">Where the friction comes from, in German for the screen.</param>
public sealed record Schlauch(
    Schlauchart Art,
    int Nennweite,
    decimal LiterJeMeter,
    int LaengeMeter,
    decimal Arbeitsdruck,
    IReadOnlyList<Reibungswert> Reibung,
    string ReibungQuelle)
{
    /// <summary>The source sets no <see cref="LaengeMeter"/>: it is assumed, and the screen says so.</summary>
    public bool IsLaengeAngenommen { get; init; }

    /// <summary>
    /// What a Schlauch to the older DIN 14811-1:1990-01 is only tested with, in bar; null where that is
    /// no less than any Ausgangsdruck on offer, or where the source gives none.
    /// </summary>
    public decimal? PruefdruckAlt { get; init; }

    /// <summary>
    /// Values of the Förderstrom for one line that are offered beside those of the table. They are
    /// calculated with the friction of the next higher row, see <see cref="ReibungBei"/>.
    /// </summary>
    public IReadOnlyList<int> WeitereFoerderstroeme { get; init; } = [];

    /// <summary>The highest Förderstrom of one line the source has a friction for.</summary>
    public int HoechsterFoerderstrom => Reibung[^1].LiterJeMinute;

    /// <summary>
    /// The table's row for one line carrying <paramref name="literJeMinute"/>: between two rows the
    /// higher one, which errs towards more pumps. Above the table there is none.
    /// </summary>
    public Reibungswert ReibungBei(decimal literJeMinute) =>
        Reibung.FirstOrDefault(r => r.LiterJeMinute >= literJeMinute)
        ?? throw new ArgumentOutOfRangeException(nameof(literJeMinute), literJeMinute, "The source has no friction for this Förderstrom.");
}
