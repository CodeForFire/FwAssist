namespace FwAssist.AppLogic.Referenz;

/// <summary>An abbreviation a helper shows on screen, and what it stands for (#280).</summary>
/// <param name="Kurz">The abbreviation, spelled as on the page.</param>
/// <param name="Bedeutung">What it stands for, in our own words.</param>
/// <param name="Seiten">
/// The tabs it is on, by the names <see cref="IMitAbkuerzungen.AktuelleSeite"/> has; none when it is on all of them.
/// </param>
public sealed record Abkuerzung(string Kurz, string Bedeutung, params IReadOnlyList<string> Seiten)
{
    /// <summary>Whether the abbreviation is on this tab. A helper without tabs has <see langword="null"/>.</summary>
    public bool IsAuf(string? seite) => Seiten.Count == 0 || (seite is not null && Seiten.Contains(seite, StringComparer.Ordinal));
}
