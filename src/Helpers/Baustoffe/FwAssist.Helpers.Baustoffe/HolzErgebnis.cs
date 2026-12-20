namespace FwAssist.Helpers.Baustoffe;

/// <summary>
/// What is left of a timber member after a given time in the fire. Every figure is the one the
/// screen shows, already rounded to the safe side, and each is computed from the ones before it.
/// </summary>
/// <param name="AbbrandrateMmJeMinute">βn of the wood.</param>
/// <param name="AbbrandMm">The charred depth, rounded up to whole millimetres.</param>
/// <param name="DurchwaermtMm">The heated layer that no longer carries, k0 · d0, not rounded.</param>
/// <param name="WirksamMm">Charred and heated together, rounded up to whole millimetres.</param>
/// <param name="RestBreiteCm">The width left, rounded down to 0,1 cm; 0 once nothing is left.</param>
/// <param name="RestHoeheCm">The height left, rounded down to 0,1 cm; 0 once nothing is left.</param>
/// <param name="AusgangsflaecheQcm">Width × height before the fire, rounded up to whole cm².</param>
/// <param name="RestflaecheQcm">Width × height left, rounded down to whole cm².</param>
/// <param name="RestflaecheProzent">The area left, in whole per cent, rounded down.</param>
/// <param name="Biegung">The bending figures, or <see langword="null"/> for a column.</param>
public sealed record HolzErgebnis(
    decimal AbbrandrateMmJeMinute,
    decimal AbbrandMm,
    decimal DurchwaermtMm,
    decimal WirksamMm,
    decimal RestBreiteCm,
    decimal RestHoeheCm,
    decimal AusgangsflaecheQcm,
    decimal RestflaecheQcm,
    decimal RestflaecheProzent,
    HolzBiegung? Biegung)
{
    /// <summary>
    /// Whether no load-bearing wood is left in the cross-section. <see cref="HolzRechner.Rechne"/>
    /// sets width and height to 0 together once either is gone.
    /// </summary>
    public bool IstDurchgebrannt => RestBreiteCm == 0m;
}

/// <summary>
/// The section modulus before and after, as width × height². The 1/6 of W = b·h²/6 cancels in the
/// ratio, so it is left out and every figure can be worked through by hand.
/// </summary>
/// <param name="Ausgang">Width × height² before the fire, rounded up to a whole number.</param>
/// <param name="Rest">Width × height² left, rounded down to a whole number.</param>
/// <param name="Prozent">The Rest-Biegewiderstand, in whole per cent, rounded down.</param>
public sealed record HolzBiegung(decimal Ausgang, decimal Rest, decimal Prozent);
