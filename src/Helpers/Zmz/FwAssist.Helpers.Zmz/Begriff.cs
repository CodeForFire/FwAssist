namespace FwAssist.Helpers.Zmz;

/// <summary>A military term a crew meets at the Einsatzstelle.</summary>
/// <param name="Name">The term.</param>
/// <param name="Kurz">What it is.</param>
/// <param name="FuerEinsatzleiter">What it means for the Einsatzleiter.</param>
public sealed record Begriff(string Name, string Kurz, string FuerEinsatzleiter);
