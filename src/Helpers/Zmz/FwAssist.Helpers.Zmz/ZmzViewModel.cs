using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Zmz;

/// <summary>
/// A reference with five tabs. The tab and the open Taschenkarte are kept in
/// <see cref="IHelperSettings"/>: a Kommandant reading one card must find it again after Android
/// killed the process.
/// </summary>
public sealed partial class ZmzViewModel : ObservableObject
{
    private const string SeiteKey = ZmzModule.HelperId + ".seite";
    private const string LageKey = ZmzModule.HelperId + ".lage";

    private readonly IHelperSettings _settings;

    public ZmzViewModel(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _seite = Enum.TryParse<ZmzSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : ZmzSeite.Lagen;
        _lage = Zmzinhalte.Lagen.FirstOrDefault(
            k => string.Equals(k.Lage.ToString(), settings.Get(LageKey), StringComparison.Ordinal));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLagen))]
    [NotifyPropertyChangedFor(nameof(IsFlugunfall))]
    [NotifyPropertyChangedFor(nameof(IsRegeln))]
    [NotifyPropertyChangedFor(nameof(IsSignale))]
    [NotifyPropertyChangedFor(nameof(IsBegriffe))]
    [NotifyPropertyChangedFor(nameof(IsLagenListe))]
    [NotifyPropertyChangedFor(nameof(IsLagekarte))]
    private ZmzSeite _seite;

    /// <summary>The open Taschenkarte, or <see langword="null"/> while the list of Lagen shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLagenListe))]
    [NotifyPropertyChangedFor(nameof(IsLagekarte))]
    private Lagekarte? _lage;

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsLagen
    {
        get => Seite == ZmzSeite.Lagen;
        set => Choose(value, ZmzSeite.Lagen);
    }

    public bool IsFlugunfall
    {
        get => Seite == ZmzSeite.Flugunfall;
        set => Choose(value, ZmzSeite.Flugunfall);
    }

    public bool IsRegeln
    {
        get => Seite == ZmzSeite.Regeln;
        set => Choose(value, ZmzSeite.Regeln);
    }

    public bool IsSignale
    {
        get => Seite == ZmzSeite.Signale;
        set => Choose(value, ZmzSeite.Signale);
    }

    public bool IsBegriffe
    {
        get => Seite == ZmzSeite.Begriffe;
        set => Choose(value, ZmzSeite.Begriffe);
    }

    /// <summary>The LAGEN tab with no card open: the list to choose from.</summary>
    public bool IsLagenListe => IsLagen && Lage is null;

    /// <summary>The LAGEN tab with a card open.</summary>
    public bool IsLagekarte => IsLagen && Lage is not null;

    [RelayCommand]
    private void ChooseLage(Lagekarte karte)
    {
        ArgumentNullException.ThrowIfNull(karte);
        Lage = karte;
    }

    [RelayCommand]
    private void ShowAllLagen() => Lage = null;

    partial void OnSeiteChanged(ZmzSeite value) => _settings.Set(SeiteKey, value.ToString());

    partial void OnLageChanged(Lagekarte? value) => _settings.Set(LageKey, value?.Lage.ToString() ?? string.Empty);

    private void Choose(bool isChosen, ZmzSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }
}
