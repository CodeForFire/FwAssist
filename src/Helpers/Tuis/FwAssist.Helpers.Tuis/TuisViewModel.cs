using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Tuis;

/// <summary>
/// TUIS in three tabs (#205). The tab is kept in <see cref="IHelperSettings"/>; the BEREITHALTEN
/// form in the device-only store, written on every change, so it survives a process death and
/// never reaches Android's backup. The other Leitstellen start folded every time the helper is
/// created, and that is not stored.
/// </summary>
public sealed partial class TuisViewModel : ObservableObject, IMitAbkuerzungen
{
    private const string SeiteKey = TuisModule.HelperId + ".seite";

    private readonly IHelperSettings _settings;
    private readonly IPhoneDialer? _dialer;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">Where the tab is kept.</param>
    /// <param name="deviceOnlySettings">Where the form is kept: never backed up, never sent.</param>
    /// <param name="dialer">Opens the dialer for ANRUFEN; without one, ANRUFEN says to dial by hand.</param>
    /// <param name="screenReader">Says <see cref="Status"/> and a cleared form; null says nothing.</param>
    public TuisViewModel(
        IHelperSettings settings,
        IHelperSettings deviceOnlySettings,
        IPhoneDialer? dialer = null,
        IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnlySettings);
        _settings = settings;
        _dialer = dialer;
        _screenReader = screenReader;
        screenReader.AnnounceChanges(this, nameof(Status), () => Status);
        _seite = Enum.TryParse<TuisSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : TuisSeite.Stufen;
        Angaben = Tuisinhalte.Angaben.Select(a => AngabeFeld.Rehydrate(a, deviceOnlySettings)).ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => TuisAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Seite.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStufen))]
    [NotifyPropertyChangedFor(nameof(IsAnfordern))]
    [NotifyPropertyChangedFor(nameof(IsBereithalten))]
    private TuisSeite _seite;

    /// <summary>
    /// What ANRUFEN could not do, in German, or <see langword="null"/>. Shown under the National
    /// Response Center and announced; another tab clears it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string? _status;

    /// <summary>Whether the 12 other Leitstellen are shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WeitereLabel))]
    private bool _weitereSichtbar;

    /// <summary>Whether ZURÜCKSETZEN is waiting for WIRKLICH LÖSCHEN or BEHALTEN.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNichtFragend))]
    private bool _fragtLoeschen;

    /// <summary>The BEREITHALTEN form, one field per <see cref="Angabe"/>.</summary>
    public IReadOnlyList<AngabeFeld> Angaben { get; }

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsStufen
    {
        get => Seite == TuisSeite.Stufen;
        set => Choose(value, TuisSeite.Stufen);
    }

    public bool IsAnfordern
    {
        get => Seite == TuisSeite.Anfordern;
        set => Choose(value, TuisSeite.Anfordern);
    }

    public bool IsBereithalten
    {
        get => Seite == TuisSeite.Bereithalten;
        set => Choose(value, TuisSeite.Bereithalten);
    }

    /// <summary>Whether <see cref="Status"/> has something to show.</summary>
    public bool HasStatus => Status is not null;

    /// <summary>ZURÜCKSETZEN shows while nothing is being asked.</summary>
    public bool IsNichtFragend => !FragtLoeschen;

    /// <summary>The toggle's label, which says what it does next.</summary>
    public string WeitereLabel => WeitereSichtbar ? Tuisinhalte.WeitereAusblenden : Tuisinhalte.WeitereZeigen;

    [RelayCommand]
    private void ToggleWeitere() => WeitereSichtbar = !WeitereSichtbar;

    /// <summary>Opens the dialer with a Notrufzentrale's number; the user still presses call.</summary>
    [RelayCommand]
    private void Call(Notrufzentrale zentrale)
    {
        ArgumentNullException.ThrowIfNull(zentrale);

        // Only the fixed numbers of Tuisinhalte come here, never input. The status is cleared
        // first, so a second tap without a dialer is announced again.
        Status = null;
        if (_dialer is null || !TelUri.TryCreate(zentrale.Nummer, out var uri) || !_dialer.TryDial(uri))
        {
            Status = Tuisinhalte.KeinTelefon;
        }
    }

    /// <summary>Asks first: nothing is cleared until WIRKLICH LÖSCHEN.</summary>
    [RelayCommand]
    private void Zuruecksetzen() => FragtLoeschen = true;

    [RelayCommand]
    private void WirklichLoeschen()
    {
        foreach (var feld in Angaben)
        {
            feld.Leeren();
        }

        FragtLoeschen = false;
        _screenReader?.Announce(Tuisinhalte.Geloescht);
    }

    [RelayCommand]
    private void Behalten() => FragtLoeschen = false;

    partial void OnSeiteChanged(TuisSeite value)
    {
        _settings.Set(SeiteKey, value.ToString());
        Status = null;
    }

    private void Choose(bool isChosen, TuisSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }
}
