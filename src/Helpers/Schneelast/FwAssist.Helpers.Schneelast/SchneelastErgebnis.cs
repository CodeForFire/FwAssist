namespace FwAssist.Helpers.Schneelast;

/// <summary>What the samples come to.</summary>
/// <param name="OeffnungQcm">The pipe's opening.</param>
/// <param name="Faktor">The correction for the roof's pitch.</param>
/// <param name="Mittel">The load of the mean sample.</param>
/// <param name="Schwerste">The load of the heaviest one.</param>
public sealed record SchneelastErgebnis(decimal OeffnungQcm, decimal Faktor, Dachlast Mittel, Dachlast Schwerste);
