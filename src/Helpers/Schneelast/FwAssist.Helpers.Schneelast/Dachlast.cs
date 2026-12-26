namespace FwAssist.Helpers.Schneelast;

/// <summary>The load one weight of snow stands for, step by step.</summary>
/// <param name="ProbeKg">The snow in the pipe.</param>
/// <param name="JeDachflaeche">The snow in kg per m² of the roof's surface.</param>
/// <param name="MitEis">The same with the ice that was not weighed.</param>
/// <param name="JeGrundriss">The load in kg per m² of the Grundriss, which the Statik counts in.</param>
public sealed record Dachlast(decimal ProbeKg, decimal JeDachflaeche, decimal MitEis, decimal JeGrundriss)
{
    /// <summary>The load in kN/m², as the Statik gives it.</summary>
    public decimal Kilonewton => SchneelastRechner.Kilonewton(JeGrundriss);
}
