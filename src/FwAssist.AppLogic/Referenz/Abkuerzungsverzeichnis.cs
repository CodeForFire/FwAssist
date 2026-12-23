namespace FwAssist.AppLogic.Referenz;

/// <summary>The list behind the title bar's button: what is on the current tab first, then the rest (#280).</summary>
public static class Abkuerzungsverzeichnis
{
    public const string Titel = "Abkürzungen";

    public const string DieseSeite = "AUF DIESER SEITE";

    public const string AndereSeiten = "AUF DEN ANDEREN SEITEN";

    /// <summary>The sections to show; one without an abbreviation is left out.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Of(IMitAbkuerzungen helper)
    {
        ArgumentNullException.ThrowIfNull(helper);
        var hier = helper.Abkuerzungen.ToLookup(a => a.IsAuf(helper.AktuelleSeite));
        return [.. new[] { Abschnitt(DieseSeite, hier[true]), Abschnitt(AndereSeiten, hier[false]) }.Where(a => a.Zeilen.Count > 0)];
    }

    private static ReferenzAbschnitt Abschnitt(string titel, IEnumerable<Abkuerzung> abkuerzungen) =>
        new(titel, [.. abkuerzungen.Select(a => new ReferenzZeile(a.Kurz, a.Bedeutung))], [], string.Empty);
}
