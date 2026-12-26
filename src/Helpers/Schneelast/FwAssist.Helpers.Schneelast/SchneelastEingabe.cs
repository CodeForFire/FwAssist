namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// What is entered on WIEGEN. A value that is <see langword="null"/> is empty or not valid.
/// </summary>
/// <param name="ProbenKg">The samples entered so far, none to three.</param>
/// <param name="DurchmesserCm">The pipe's inner diameter.</param>
/// <param name="EisCm">Ice that was not weighed with the samples.</param>
/// <param name="NeigungGrad">The roof's pitch.</param>
/// <param name="GrundflaecheQm">The roof's area in plan.</param>
/// <param name="StatikKilonewton">The Schneelast on the roof from the building's Statik.</param>
public sealed record SchneelastEingabe(
    IReadOnlyList<decimal> ProbenKg,
    decimal? DurchmesserCm = null,
    decimal? EisCm = null,
    decimal? NeigungGrad = null,
    decimal? GrundflaecheQm = null,
    decimal? StatikKilonewton = null)
{
    /// <summary>The result, or <see langword="null"/> while a sample, the pipe or the pitch is missing.</summary>
    public SchneelastErgebnis? Rechne() =>
        ProbenKg.Count > 0 && DurchmesserCm is { } durchmesser && NeigungGrad is { } neigung
            ? SchneelastRechner.Rechne(ProbenKg, durchmesser, EisCm ?? 0m, neigung)
            : null;
}
