namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>A pump by its name and Nennförderstrom in l/min.</summary>
public sealed record Pumpentyp(string Name, int Nennfoerderstrom);
