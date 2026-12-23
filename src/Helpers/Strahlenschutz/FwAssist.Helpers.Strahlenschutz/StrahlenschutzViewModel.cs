using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>
/// Three tabs: the TKZ-Rechner with the Versandstück-Kategorien, and two reference pages, EINSATZ and
/// STRAHLUNG (#113). The tab and the TKZ values are kept in <see cref="IHelperSettings"/> as they are
/// typed: an Einsatz does not wait for a phone that was killed in the background.
/// What is measured at an Einsatz goes to the device-only settings, never into a backup (#226).
/// </summary>
public sealed partial class StrahlenschutzViewModel : ObservableObject, IMitAbkuerzungen
{
    private const string ModusKey = StrahlenschutzModule.HelperId + ".modus";
    private const decimal MinMeter = 0.1m;
    private const decimal MaxMeter = 10000m;

    private static readonly string BezugsabstandText =
        Strahlenschutzvorgaben.TkzBezugsabstandMeter.ToString(CultureInfo.InvariantCulture);

    // What is measured at an Einsatz stays on the phone (#226); the rest is the crew's own equipment
    // or a choice, and may go into the backup.
    private static readonly string[] Messungen = ["tkz", "tkz.abstand"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">The choices and the equipment, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    public StrahlenschutzViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        Undo = new(screenReader);

        // The page opens on EINSATZ, its first tab, and so does a tab that is gone, such as
        // ABSTAND or ABSPERRUNG before #113.
        _modus = Enum.TryParse<Modus>(settings.Get(ModusKey), out var modus) && Enum.IsDefined(modus)
            ? modus
            : Modus.Einsatz;

        Tkz = Field(new("tkz", "Transportkennzahl (TKZ)", 0m, 1000m, "Von 0 bis 1.000 möglich."));
        TkzAbstand = Field(new("tkz.abstand", "Abstand zum Versandstück in m", MinMeter, MaxMeter, "Von 0,1 bis 10.000 m möglich.", BezugsabstandText));
        Recalculate();
    }

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    public NumberField Tkz { get; }

    public NumberField TkzAbstand { get; }

    public static string Quellen => Strahlenschutzvorgaben.Quellen;

    /// <summary>What the TKZ result does not know.</summary>
    public static string Hinweis => "Gilt nur für ein unbeschädigtes Versandstück. TKZ 0 zählt als 0,05.";

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => StrahlenschutzAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Modus.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTkz), nameof(IsEinsatz), nameof(IsStrahlung), nameof(Abschnitte))]
    private Modus _modus;

    public bool IsTkz
    {
        get => Modus == Modus.Tkz;
        set => Select(Modus.Tkz, value);
    }

    public bool IsEinsatz
    {
        get => Modus == Modus.Einsatz;
        set => Select(Modus.Einsatz, value);
    }

    public bool IsStrahlung
    {
        get => Modus == Modus.Strahlung;
        set => Select(Modus.Strahlung, value);
    }

    /// <summary>The reference sections of the chosen tab, below the Rechner on TKZ.</summary>
    public IReadOnlyList<ReferenzAbschnitt> Abschnitte => Strahlenschutzreferenz.Of(Modus);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    private IReadOnlyList<ResultLine> _results = [];

    public bool HasResults => Results.Count > 0;

    /// <summary>How the TKZ is worked out, one step per line, with the values entered so far (#103).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    partial void OnModusChanged(Modus value) => _settings.Set(ModusKey, value.ToString());

    /// <summary>The next package starts here: the TKZ goes, the distance returns to 1 m.</summary>
    [RelayCommand]
    private void Reset() => Undo.Reset(Fields, () =>
    {
        Tkz.Text = string.Empty;
        TkzAbstand.Text = BezugsabstandText;
    });

    private static string Dosis(decimal mikroProStunde) => StrahlenRechenweg.Dosis(mikroProStunde);

    private static string Meter(decimal value) => StrahlenRechenweg.Meter(value);

    private void Select(Modus modus, bool selected)
    {
        if (selected)
        {
            Modus = modus;
        }
    }

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    private static string Key(string name) => $"{StrahlenschutzModule.HelperId}.{name}";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    private NumberField[] Fields => [Tkz, TkzAbstand];

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();
        _screenReader.AnnounceRechner(Fields, Results.Select(r => $"{r.Label} {r.Value}"));
    }

    private void Recalculate()
    {
        Rechenweg = StrahlenRechenweg.Tkz(Tkz.Value, TkzAbstand.Value);
        Results = ShowTkz();
    }

    private IReadOnlyList<ResultLine> ShowTkz()
    {
        if (Tkz.Value is not { } tkz || TkzAbstand.Value is not { } abstand)
        {
            return [];
        }

        var bezug = Strahlenschutzvorgaben.TkzBezugsabstandMeter;
        var amBezug = new ResultLine($"In {Meter(bezug)}", Dosis(StrahlenRechner.Tkz(tkz, bezug)));
        return abstand == bezug
            ? [amBezug]
            : [amBezug, new($"In {Meter(abstand)}", Dosis(StrahlenRechner.Tkz(tkz, abstand)))];
    }
}

/// <summary>Which tab is on screen. The names are stored in settings, so they are permanent.</summary>
public enum Modus
{
    Tkz,
    Einsatz,
    Strahlung,
}

/// <summary>One line of the result: what, and how much, already formatted.</summary>
public sealed record ResultLine(string Label, string Value);
