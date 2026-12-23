namespace FwAssist.AppLogic.Referenz;

/// <summary>
/// A helper's view model whose pages show abbreviations that need explaining. The shell then has the
/// button for them in its title bar (#280).
/// </summary>
public interface IMitAbkuerzungen
{
    /// <summary>All of them, in alphabetical order.</summary>
    IReadOnlyList<Abkuerzung> Abkuerzungen { get; }

    /// <summary>The tab on screen; <see langword="null"/> for a helper without tabs.</summary>
    string? AktuelleSeite => null;
}
