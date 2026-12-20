namespace FwAssist.Helpers.Baustoffe;

/// <summary>Where the fire reaches the member, and so which of its sides burn away.</summary>
public enum Brandseiten
{
    /// <summary>A beam under a ceiling: from below and from both sides.</summary>
    UntenUndSeiten,

    /// <summary>A column: from all four sides.</summary>
    AlleSeiten,

    /// <summary>A slab or a wall: from below only.</summary>
    EineSeite,
}
