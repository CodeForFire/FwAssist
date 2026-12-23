using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Elektro;

/// <summary>
/// Sicherheitsregeln, Abstände, Löschen, Freileitungen, PV und Speicher, Elektrofahrzeuge and the Einsatz in seven
/// tabs (#245). Only the tab is state, and it is kept in <see cref="IHelperSettings"/>, so the crew finds the page it
/// left after a process death.
/// </summary>
public sealed partial class ElektroViewModel : ObservableObject, IMitAbkuerzungen
{
    private const string SeiteKey = ElektroModule.HelperId + ".seite";

    private readonly IHelperSettings _settings;

    public ElektroViewModel(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _seite = Enum.TryParse<ElektroSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : ElektroSeite.Regeln;
    }

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => ElektroAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Seite.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRegeln))]
    [NotifyPropertyChangedFor(nameof(IsAbstand))]
    [NotifyPropertyChangedFor(nameof(IsLoeschen))]
    [NotifyPropertyChangedFor(nameof(IsFreileitung))]
    [NotifyPropertyChangedFor(nameof(IsPvSpeicher))]
    [NotifyPropertyChangedFor(nameof(IsEFahrzeug))]
    [NotifyPropertyChangedFor(nameof(IsEinsatz))]
    [NotifyPropertyChangedFor(nameof(Abschnitte))]
    private ElektroSeite _seite;

    public bool IsRegeln
    {
        get => Seite == ElektroSeite.Regeln;
        set => Choose(value, ElektroSeite.Regeln);
    }

    public bool IsAbstand
    {
        get => Seite == ElektroSeite.Abstand;
        set => Choose(value, ElektroSeite.Abstand);
    }

    public bool IsLoeschen
    {
        get => Seite == ElektroSeite.Loeschen;
        set => Choose(value, ElektroSeite.Loeschen);
    }

    public bool IsFreileitung
    {
        get => Seite == ElektroSeite.Freileitung;
        set => Choose(value, ElektroSeite.Freileitung);
    }

    public bool IsPvSpeicher
    {
        get => Seite == ElektroSeite.PvSpeicher;
        set => Choose(value, ElektroSeite.PvSpeicher);
    }

    public bool IsEFahrzeug
    {
        get => Seite == ElektroSeite.EFahrzeug;
        set => Choose(value, ElektroSeite.EFahrzeug);
    }

    public bool IsEinsatz
    {
        get => Seite == ElektroSeite.Einsatz;
        set => Choose(value, ElektroSeite.Einsatz);
    }

    /// <summary>The sections of the chosen tab.</summary>
    public IReadOnlyList<ReferenzAbschnitt> Abschnitte => Elektroinhalte.Of(Seite);

    partial void OnSeiteChanged(ElektroSeite value) => _settings.Set(SeiteKey, value.ToString());

    private void Choose(bool isChosen, ElektroSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }
}
