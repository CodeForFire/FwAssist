using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Erstmassnahmen;

/// <summary>
/// The first steps at a Gefahrgut-Einsatz in three tabs (#117). Only the tab is state, and it is kept
/// in <see cref="IHelperSettings"/>, so the crew finds the page it left after a process death.
/// </summary>
public sealed partial class ErstmassnahmenViewModel : ObservableObject, IMitAbkuerzungen
{
    private const string SeiteKey = ErstmassnahmenModule.HelperId + ".seite";

    private readonly IHelperSettings _settings;

    public ErstmassnahmenViewModel(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _seite = Enum.TryParse<ErstmassnahmenSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : ErstmassnahmenSeite.Gams;
    }

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => ErstmassnahmenAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Seite.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGams))]
    [NotifyPropertyChangedFor(nameof(IsAbsperren))]
    [NotifyPropertyChangedFor(nameof(IsErkunden))]
    [NotifyPropertyChangedFor(nameof(Abschnitte))]
    private ErstmassnahmenSeite _seite;

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsGams
    {
        get => Seite == ErstmassnahmenSeite.Gams;
        set => Choose(value, ErstmassnahmenSeite.Gams);
    }

    public bool IsAbsperren
    {
        get => Seite == ErstmassnahmenSeite.Absperren;
        set => Choose(value, ErstmassnahmenSeite.Absperren);
    }

    public bool IsErkunden
    {
        get => Seite == ErstmassnahmenSeite.Erkunden;
        set => Choose(value, ErstmassnahmenSeite.Erkunden);
    }

    /// <summary>The sections of the chosen tab.</summary>
    public IReadOnlyList<ReferenzAbschnitt> Abschnitte => Erstmassnahmeninhalte.Of(Seite);

    partial void OnSeiteChanged(ErstmassnahmenSeite value) => _settings.Set(SeiteKey, value.ToString());

    private void Choose(bool isChosen, ErstmassnahmenSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }
}
