using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Location;
using FwAssist.AppLogic.Services.Map;
using FwAssist.Core;

namespace FwAssist.Helpers.Hydranten;

/// <summary>
/// The Richtungspfeil: a large arrow from the phone's live position to one hydrant, turned by the
/// compass so it points the right way however the phone is held, with the distance still to go.
/// Unlike every other figure in the Hydrantenkarte it starts at the phone, not at the
/// Einsatzstelle, because it guides the person walking to the hydrant. The position is used here
/// and nowhere else: it is not stored and never leaves the device.
/// </summary>
public sealed partial class RichtungspfeilViewModel : ObservableObject
{
    /// <summary>Closer than this, in metres, the hydrant is reached: the phone signals it once and says so in large letters.</summary>
    public const double AngekommenMetres = 10;

    /// <summary>
    /// Only further than this, in metres, does a reached hydrant count as left again, so a GPS fix
    /// that wanders around <see cref="AngekommenMetres"/> does not signal the arrival over and over.
    /// </summary>
    public const double VerlassenMetres = 20;

    public const string SuchtText = "Suche GPS-Signal …";

    /// <summary>What the screen shows, and a screen reader says, within <see cref="AngekommenMetres"/> of the hydrant.</summary>
    public const string AngekommenText = "AM HYDRANTEN";

    public const string VerweigertText = "Ohne Standortfreigabe zeigt der Pfeil nichts. Freigabe in den Android-Einstellungen erteilen.";

    public const string AusgeschaltetText = "Standort ist ausgeschaltet. In den Android-Einstellungen einschalten.";

    public const string VerlorenText = "GPS-Signal verloren. Die Richtung kann veraltet sein.";

    public const string OhneKompassText = "Dieses Handy hat keinen Kompass. Richtung nach Himmelsrichtung gehen.";

    /// <summary>Said before the permission is asked for a second time, as Android wants it.</summary>
    public const string ErklaerungText = "Der Pfeil braucht den Standort des Handys, um zum Hydranten zu führen. Er wird nicht gespeichert und nicht gesendet.";

    /// <summary>Said under the arrow when only the approximate position is granted.</summary>
    public const string UngefaehrText = "Nur der ungefähre Standort ist freigegeben. Der Pfeil kann weit daneben zeigen.";

    public const string EinstellungenFehlerText = "Die Android-Einstellungen ließen sich nicht öffnen.";

    public const string FreigebenLabel = "STANDORT FREIGEBEN";
    public const string AppEinstellungenLabel = "ANDROID-EINSTELLUNGEN";
    public const string StandortEinschaltenLabel = "STANDORT EINSCHALTEN";
    public const string GenauLabel = "GENAUEN STANDORT ERLAUBEN";
    public const string ErneutLabel = "ERNEUT VERSUCHEN";

    /// <summary>A fix older than this no longer counts as where the phone is.</summary>
    public static readonly TimeSpan VerlorenNach = TimeSpan.FromSeconds(15);

    private readonly ILocationSource _location;
    private readonly ICompass? _compass;
    private readonly TimeProvider _time;
    private readonly IAttentionSignal? _signal;
    private readonly ISystemSettings? _systemSettings;

    public RichtungspfeilViewModel(
        WaterPoint target,
        ILocationSource location,
        ICompass? compass = null,
        TimeProvider? time = null,
        IAttentionSignal? signal = null,
        IScreenReader? screenReader = null,
        ISystemSettings? systemSettings = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(location);
        Target = target;
        _location = location;
        _compass = compass;
        _time = time ?? TimeProvider.System;
        _signal = signal;
        _systemSettings = systemSettings;

        // The distance changes with every step and is not read out; that the arrow has a problem,
        // and that the hydrant is reached, are.
        screenReader.AnnounceChanges(this, nameof(Status), () => Status);
        screenReader.AnnounceChanges(this, nameof(Hinweis), () => Hinweis);
        screenReader.AnnounceChanges(this, nameof(IsArrived), () => IsArrived ? AngekommenText : null, atOnce: true);
    }

    /// <summary>The hydrant the arrow points to.</summary>
    public WaterPoint Target { get; }

    /// <summary>The phone's last position; null until the first fix.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Metres))]
    [NotifyPropertyChangedFor(nameof(Bearing))]
    [NotifyPropertyChangedFor(nameof(ArrowAngle))]
    [NotifyPropertyChangedFor(nameof(ShowsArrow))]
    [NotifyPropertyChangedFor(nameof(DistanceText))]
    [NotifyPropertyChangedFor(nameof(DirectionText))]
    [NotifyPropertyChangedFor(nameof(AccuracyText))]
    [NotifyPropertyChangedFor(nameof(IsLost))]
    [NotifyPropertyChangedFor(nameof(Status))]
    private GeoFix? _fix;

    /// <summary>Which way the top of the phone points, from true north; null without a compass reading.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ArrowAngle))]
    [NotifyPropertyChangedFor(nameof(ShowsArrow))]
    [NotifyPropertyChangedFor(nameof(IsLost))]
    [NotifyPropertyChangedFor(nameof(Status))]
    private double? _heading;

    /// <summary>What came of asking for the position; null while it is being asked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    [NotifyPropertyChangedFor(nameof(Hinweis))]
    [NotifyPropertyChangedFor(nameof(ActionLabel))]
    private LocationAccess? _access;

    /// <summary>The reason for the permission is on screen, and STANDORT FREIGEBEN asks for it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    [NotifyPropertyChangedFor(nameof(ActionLabel))]
    private bool _isExplaining;

    /// <summary>Only the approximate position is granted: the arrow cannot be trusted.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hinweis))]
    [NotifyPropertyChangedFor(nameof(ActionLabel))]
    private bool _isApproximate;

    /// <summary>Android's settings were opened; coming back, the user tries again.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActionLabel))]
    private bool _settingsOpened;

    /// <summary>Android's settings could not be opened.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hinweis))]
    private bool _settingsFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private bool _hasCompass = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private bool _isRunning;

    /// <summary>
    /// The hydrant is reached: the phone came within <see cref="AngekommenMetres"/> and has not
    /// since gone further than <see cref="VerlassenMetres"/>. The arrow stays, smaller, for the last metres.
    /// </summary>
    [ObservableProperty]
    private bool _isArrived;

    /// <summary>The distance from the phone to the hydrant, in metres; null without a fix.</summary>
    public double? Metres => Fix is { } fix ? Schlauchbedarf.Metres(fix.Position, Target.Position) : null;

    /// <summary>Which way the hydrant lies from the phone, in degrees from true north; null without a fix.</summary>
    public double? Bearing => Fix is { } fix ? Peilung.Grad(fix.Position, Target.Position) : null;

    /// <summary>How far the arrow turns clockwise from the top of the screen.</summary>
    public double ArrowAngle => Bearing is { } bearing && Heading is { } heading ? Peilung.Normalize(bearing - heading) : 0;

    /// <summary>
    /// The arrow is drawn: there is a fresh fix and a heading. It stays at the hydrant too, for the
    /// last metres. A heading only ever comes from a compass that started, so it also means there is one.
    /// </summary>
    public bool ShowsArrow => Bearing is not null && Heading is not null && !IsLost;

    /// <summary>The last fix is older than <see cref="VerlorenNach"/>; checked whenever a reading arrives.</summary>
    public bool IsLost => Fix is { } fix && _time.GetUtcNow() - fix.Time > VerlorenNach;

    /// <summary>"120 m"; null without a fix.</summary>
    public string? DistanceText => Metres is { } metres ? $"{Formatting.Number((int)Math.Round(metres))} m" : null;

    /// <summary>"Richtung NO (45°)", which also guides without a compass; null without a fix.</summary>
    public string? DirectionText => Bearing is { } bearing
        ? $"Richtung {Peilung.Himmelsrichtung(bearing)} ({Formatting.Number((int)Math.Round(bearing) % 360)}°)"
        : null;

    /// <summary>"GPS ± 8 m"; null without a fix.</summary>
    public string? AccuracyText => Fix is { } fix ? $"GPS ± {Formatting.Number((int)Math.Ceiling(fix.AccuracyMetres))} m" : null;

    /// <summary>What the user has to know, in German; null while the arrow simply works.</summary>
    public string? Status => Access switch
    {
        _ when IsExplaining => ErklaerungText,
        LocationAccess.Denied => VerweigertText,
        LocationAccess.SwitchedOff => AusgeschaltetText,
        _ when Fix is null => IsRunning ? SuchtText : null,
        _ when IsLost => VerlorenText,
        _ when !HasCompass => OhneKompassText,
        _ => null,
    };

    /// <summary>A second line under <see cref="Status"/>, in German: what limits the arrow while it works. Null for nothing.</summary>
    public string? Hinweis =>
        SettingsFailed ? EinstellungenFehlerText :
        IsApproximate && Access == LocationAccess.Granted ? UngefaehrText :
        null;

    /// <summary>
    /// The label of the button that does something about <see cref="Status"/> or
    /// <see cref="Hinweis"/>: ask for the permission, open Android's settings, try again. Null when
    /// there is nothing to do.
    /// </summary>
    public string? ActionLabel => Aktion switch
    {
        PfeilAktion.Freigeben => FreigebenLabel,
        PfeilAktion.AppEinstellungen => AppEinstellungenLabel,
        PfeilAktion.StandortEinschalten => StandortEinschaltenLabel,
        PfeilAktion.Genau => GenauLabel,
        PfeilAktion.Erneut => ErneutLabel,
        _ => null,
    };

    // Without a way to Android's settings, or once they were opened, all that is left is to try again.
    private PfeilAktion Aktion => Access switch
    {
        _ when IsExplaining => PfeilAktion.Freigeben,
        LocationAccess.Denied or LocationAccess.SwitchedOff when SettingsOpened || _systemSettings is null => PfeilAktion.Erneut,
        LocationAccess.Denied => PfeilAktion.AppEinstellungen,
        LocationAccess.SwitchedOff => PfeilAktion.StandortEinschalten,
        LocationAccess.Granted when IsApproximate && _systemSettings is not null => PfeilAktion.Genau,
        _ => PfeilAktion.Keine,
    };

    /// <summary>Asks for the position and starts the GPS and the compass.</summary>
    public Task StartAsync(CancellationToken cancellationToken = default) => StartAsync(explained: false, cancellationToken);

    private async Task StartAsync(bool explained, CancellationToken cancellationToken = default)
    {
        if (IsRunning)
        {
            return;
        }

        SettingsOpened = false;
        SettingsFailed = false;

        // Refused once: Android wants the reason said before the dialog comes a second time.
        if (!explained && _location.NeedsExplanation)
        {
            Access = null;
            IsExplaining = true;
            return;
        }

        IsExplaining = false;
        IsRunning = true;
        Access = null;
        _location.FixChanged += OnFix;
        var access = await _location.StartAsync(cancellationToken);

        // Stopped while the permission dialog was open: the GPS must not run on.
        if (!IsRunning)
        {
            _location.FixChanged -= OnFix;
            _location.Stop();
            return;
        }

        Access = access;
        if (access != LocationAccess.Granted)
        {
            _location.FixChanged -= OnFix;
            IsRunning = false;

            // Refused, but Android would still ask: the reason, and the way back to the dialog.
            IsExplaining = access == LocationAccess.Denied && _location.NeedsExplanation;
            return;
        }

        IsApproximate = _location.IsApproximate;

        if (_compass is null)
        {
            HasCompass = false;
            return;
        }

        _compass.HeadingChanged += OnHeading;
        if (!_compass.Start())
        {
            _compass.HeadingChanged -= OnHeading;
            HasCompass = false;
        }
    }

    /// <summary>Stops the GPS and the compass. Stopping twice does nothing.</summary>
    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        _location.FixChanged -= OnFix;
        _location.Stop();
        if (_compass is not null)
        {
            _compass.HeadingChanged -= OnHeading;
            _compass.Stop();
        }
    }

    /// <summary>What the button under the status does: see <see cref="ActionLabel"/>.</summary>
    [RelayCommand]
    private async Task Action()
    {
        switch (Aktion)
        {
            case PfeilAktion.Freigeben:
                await StartAsync(explained: true);
                break;
            case PfeilAktion.Erneut:
                await StartAsync(explained: false);
                break;
            case PfeilAktion.AppEinstellungen:
                Opened(_systemSettings?.OpenAppSettings(), retry: true);
                break;
            case PfeilAktion.StandortEinschalten:
                Opened(_systemSettings?.OpenLocationSettings(), retry: true);
                break;
            case PfeilAktion.Genau:
                Opened(_systemSettings?.OpenAppSettings(), retry: false);
                break;
            default:
                break;
        }
    }

    // A page that opened leaves ERNEUT VERSUCHEN for the way back; one that did not says so.
    private void Opened(bool? opened, bool retry)
    {
        SettingsFailed = opened == false;
        SettingsOpened = opened == true && retry;
    }

    // The permission can change in Android's settings while the arrow runs, so each fix asks again.
    private void OnFix(object? sender, GeoFixEventArgs e)
    {
        IsApproximate = _location.IsApproximate;
        Fix = e.Fix;
    }

    // Arriving signals once; only leaving clearly, past VerlassenMetres, lets the next arrival signal again.
    partial void OnFixChanged(GeoFix? value)
    {
        if (Metres is not { } metres)
        {
            return;
        }

        // Stryker disable once Equality : exactly 10.000 or 20.000 m is not a distance a GPS fix lands on.
        if (!IsArrived && metres <= AngekommenMetres)
        {
            IsArrived = true;
            _signal?.Play();
        }
        else if (IsArrived && metres > VerlassenMetres)
        {
            IsArrived = false;
        }
    }

    // A compass reads many times a second, so a heading is also when a fix is found out to be old.
    private void OnHeading(object? sender, HeadingEventArgs e)
    {
        Heading = e.Degrees;
        OnPropertyChanged(nameof(IsLost));
        OnPropertyChanged(nameof(ShowsArrow));
        OnPropertyChanged(nameof(Status));
    }

    private enum PfeilAktion
    {
        Keine,
        Freigeben,
        AppEinstellungen,
        StandortEinschalten,
        Genau,
        Erneut,
    }
}
