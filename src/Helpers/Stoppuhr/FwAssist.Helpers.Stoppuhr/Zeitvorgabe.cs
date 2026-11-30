namespace FwAssist.Helpers.Stoppuhr;

/// <summary>
/// The times a Stoppuhr run is held to: its Zeitmarken, in order, and the Höchstzeit after which the
/// time counts as exceeded. A <see langword="null"/> <paramref name="Hoechstzeit"/> has no limit.
/// </summary>
/// <param name="Id">Kept in the settings; permanent once shipped.</param>
/// <param name="Label">The selector's label, upper case.</param>
/// <param name="Title">What the run is, in words.</param>
/// <param name="Hoechstzeit">The limit, or null for none.</param>
/// <param name="Marken">The Zeitmarken, sorted by time.</param>
/// <param name="Start">Which command starts the clock; empty when the user decides.</param>
/// <param name="Source">Where the times come from; empty for the user's own.</param>
public sealed record Zeitvorgabe(
    string Id,
    string Label,
    string Title,
    TimeSpan? Hoechstzeit,
    IReadOnlyList<Zeitmarke> Marken,
    string Start,
    string Source)
{
    /// <summary>The Stoppuhr as it always was: no marks, no limit.</summary>
    public static Zeitvorgabe Ohne { get; } = new("ohne", "OHNE", "Ohne Zeitmarken", null, [], string.Empty, string.Empty);
}
