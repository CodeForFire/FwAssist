namespace FwAssist.Helpers.Tuis;

/// <summary>One of TUIS's three Stufen of help.</summary>
/// <param name="Nummer">1, 2 or 3, as shown in the circle.</param>
/// <param name="Titel">The flyer's name for it, upper case.</param>
/// <param name="Text">What it brings, in our own words.</param>
public sealed record Stufe(string Nummer, string Titel, string Text);
