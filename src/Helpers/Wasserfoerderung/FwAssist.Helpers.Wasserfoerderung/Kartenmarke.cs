using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>What a mark on the map stands for. Each has its own shape, not only its own colour.</summary>
public enum Markenart
{
    Entnahme,
    Pumpe,
    Abgabe,
    Behaelter,
    Wegpunkt,
    Luecke,
}

/// <summary>A mark of the Schlauchstrecke on the map.</summary>
/// <param name="Position">Where it stands.</param>
/// <param name="Art">What it is.</param>
/// <param name="Zeichen">The number in it, or empty.</param>
/// <param name="Text">The label beside it, or empty.</param>
/// <param name="IsGewaehlt">The pump or the Wegpunkt being moved.</param>
public sealed record Kartenmarke(GeoPoint Position, Markenart Art, string Zeichen, string Text, bool IsGewaehlt = false)
{
    public bool IsEntnahme => Art == Markenart.Entnahme;

    public bool IsPumpe => Art == Markenart.Pumpe;

    public bool IsAbgabe => Art == Markenart.Abgabe;

    /// <summary>The Wasserabgabe into an open Behälter.</summary>
    public bool IsBehaelter => Art == Markenart.Behaelter;

    public bool IsWegpunkt => Art == Markenart.Wegpunkt;

    /// <summary>The label stands on the right; only the Wasserabgabe has it on the left.</summary>
    public bool IsTextRechts => Text.Length > 0 && !IsTextLinks;

    public bool IsTextLinks => IsAbgabe || IsBehaelter;

    /// <summary>The mark of the Wasserabgabe, by what stands there.</summary>
    internal static Kartenmarke Wasserabgabe(GeoPoint position, Foerderauftrag auftrag) => auftrag.IsBehaelter
        ? new(position, Markenart.Behaelter, string.Empty, "Behälter")
        : new(position, Markenart.Abgabe, string.Empty, "Abgabe");
}
