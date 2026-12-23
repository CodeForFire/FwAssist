using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Motorsaege;

/// <summary>
/// The Fälltechniken of Modul A to D, Sicherheit and Einsatz in six tabs (#122). Only the tab is state, and it is kept
/// in <see cref="IHelperSettings"/>, so the crew finds the page it left after a process death.
/// </summary>
public sealed partial class MotorsaegeViewModel : ObservableObject, IMitAbkuerzungen
{
    private const string SeiteKey = MotorsaegeModule.HelperId + ".seite";

    private readonly IHelperSettings _settings;

    public MotorsaegeViewModel(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _seite = Enum.TryParse<MotorsaegeSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : MotorsaegeSeite.ModulA;
    }

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => MotorsaegeAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Seite.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsModulA))]
    [NotifyPropertyChangedFor(nameof(IsModulB))]
    [NotifyPropertyChangedFor(nameof(IsModulC))]
    [NotifyPropertyChangedFor(nameof(IsModulD))]
    [NotifyPropertyChangedFor(nameof(IsSicherheit))]
    [NotifyPropertyChangedFor(nameof(IsEinsatz))]
    [NotifyPropertyChangedFor(nameof(Abschnitte))]
    private MotorsaegeSeite _seite;

    public bool IsModulA
    {
        get => Seite == MotorsaegeSeite.ModulA;
        set => Choose(value, MotorsaegeSeite.ModulA);
    }

    public bool IsModulB
    {
        get => Seite == MotorsaegeSeite.ModulB;
        set => Choose(value, MotorsaegeSeite.ModulB);
    }

    public bool IsModulC
    {
        get => Seite == MotorsaegeSeite.ModulC;
        set => Choose(value, MotorsaegeSeite.ModulC);
    }

    public bool IsModulD
    {
        get => Seite == MotorsaegeSeite.ModulD;
        set => Choose(value, MotorsaegeSeite.ModulD);
    }

    public bool IsSicherheit
    {
        get => Seite == MotorsaegeSeite.Sicherheit;
        set => Choose(value, MotorsaegeSeite.Sicherheit);
    }

    public bool IsEinsatz
    {
        get => Seite == MotorsaegeSeite.Einsatz;
        set => Choose(value, MotorsaegeSeite.Einsatz);
    }

    /// <summary>The sections of the chosen tab.</summary>
    public IReadOnlyList<ReferenzAbschnitt> Abschnitte => Motorsaegeinhalte.Of(Seite);

    partial void OnSeiteChanged(MotorsaegeSeite value) => _settings.Set(SeiteKey, value.ToString());

    private void Choose(bool isChosen, MotorsaegeSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }
}
