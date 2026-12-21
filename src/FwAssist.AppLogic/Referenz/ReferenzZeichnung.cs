namespace FwAssist.AppLogic.Referenz;

/// <summary>
/// The drawing of a section, named by key so that the content stays free of Avalonia. The helper's
/// view keeps the drawing as a template under that key, and <c>FwAssist.Ui</c>'s
/// <c>ZeichnungControl</c> finds it there.
/// </summary>
/// <param name="Key">The key of its template among the view's resources.</param>
/// <param name="Name">What it shows, read out by a screen reader.</param>
public sealed record ReferenzZeichnung(string Key, string Name);
