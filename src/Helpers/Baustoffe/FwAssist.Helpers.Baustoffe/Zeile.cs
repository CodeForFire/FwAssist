namespace FwAssist.Helpers.Baustoffe;

/// <summary>One line of a section: a short key on the left, the text on the right.</summary>
/// <param name="Schluessel">A temperature; a bullet for a plain line.</param>
/// <param name="Text">The text, in our own words.</param>
public sealed record Zeile(string Schluessel, string Text)
{
    /// <summary>The key of a line that has none of its own.</summary>
    public const string Punkt = "•";

    /// <summary>A plain line, shown with a bullet.</summary>
    public static Zeile Bullet(string text) => new(Punkt, text);
}
