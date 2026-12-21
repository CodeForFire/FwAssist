namespace FwAssist.AppLogic.Referenz;

/// <summary>One line of a section: a short key on the left, the rule on the right.</summary>
/// <param name="Schluessel">A letter, a level, a colour or a temperature; a bullet for a plain line.</param>
/// <param name="Text">The rule, in our own words.</param>
public sealed record ReferenzZeile(string Schluessel, string Text)
{
    /// <summary>The key of a line that has none of its own.</summary>
    public const string Punkt = "•";

    /// <summary>A plain line, shown with a bullet.</summary>
    public static ReferenzZeile Bullet(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new(Punkt, text);
    }
}
