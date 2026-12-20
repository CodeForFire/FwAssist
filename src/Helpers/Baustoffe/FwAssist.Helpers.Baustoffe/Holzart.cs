namespace FwAssist.Helpers.Baustoffe;

/// <summary>The wood of the member, which sets its Abbrandrate (DIN EN 1995-1-2, Tabelle 3.1).</summary>
public enum Holzart
{
    /// <summary>Vollholz aus Nadelholz, ρk ≥ 290 kg/m³.</summary>
    Vollholz,

    /// <summary>Brettschichtholz aus Nadelholz, ρk ≥ 290 kg/m³.</summary>
    Brettschichtholz,

    /// <summary>Laubholz with ρk ≥ 450 kg/m³, such as Eiche.</summary>
    Laubholz,
}
