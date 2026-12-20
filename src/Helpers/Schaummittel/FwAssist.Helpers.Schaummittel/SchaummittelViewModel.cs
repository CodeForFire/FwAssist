using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Core;

namespace FwAssist.Helpers.Schaummittel;

/// <summary>
/// The Schaummittel-Rechner in both directions, each named after the answer it gives. BENÖTIGTES
/// MATERIAL (<see cref="IsRaum"/>) works out what a room needs and comes first, because that is the
/// more frequent question. MAX. MÖGLICHES VOLUMEN (<see cref="IsVorrat"/>) works out what the supplies
/// fill. Everything is kept in <see cref="IHelperSettings"/> as it is typed: an Einsatz does not wait
/// for a phone that was killed in the background.
/// What is measured at an Einsatz goes to the device-only settings, never into a backup (#226).
/// </summary>
public sealed partial class SchaummittelViewModel : ObservableObject
{
    // The key and its "True"/"False" are permanent: a mode stored before the rename opens the same mode.
    private const string RaumKey = SchaummittelModule.HelperId + ".raum";
    private const string SupplyError = "Von 0,1 bis 1.000.000 l möglich.";
    private const string MeterError = "Von 0,1 bis 1.000 m möglich.";
    private const decimal MaxSupplyLiter = 1000000m;
    private const decimal MaxMeter = 1000m;
    private const decimal MinAmount = 0.1m;

    // What is measured at an Einsatz stays on the phone (#226); the rest is the crew's own equipment
    // or a choice, and may go into the backup.
    private static readonly string[] Messungen = ["schaummittel", "wasser", "laenge", "breite", "hoehe", "zuschlag"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">The choices and the equipment, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    public SchaummittelViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        Undo = new(screenReader);

        // Nothing stored, or nothing readable, opens the room.
        _isRaum = !bool.TryParse(settings.Get(RaumKey), out var raum) || raum;

        Zumischrate = Field(new("zumischrate", "Zumischrate in %", MinAmount, 50m, "Von 0,1 bis 50 % möglich.", "3"));
        Verschaeumungszahl = Field(new("verschaeumungszahl", "Verschäumungszahl", 1m, 1000m, "Von 1 bis 1.000 möglich."));
        SchaummittelVorrat = Field(new("schaummittel", "Schaummittel in l", MinAmount, MaxSupplyLiter, SupplyError));
        WasserVorrat = Field(new("wasser", "Wasser in l (optional)", MinAmount, MaxSupplyLiter, SupplyError));
        Laenge = Field(new("laenge", "Länge in m", MinAmount, MaxMeter, MeterError));
        Breite = Field(new("breite", "Breite in m", MinAmount, MaxMeter, MeterError));
        Hoehe = Field(new("hoehe", "Höhe in m", MinAmount, MaxMeter, MeterError));
        Zuschlag = Field(new("zuschlag", "Zuschlag für Verluste in %", 0m, 500m, "Von 0 bis 500 % möglich.", "0"));
        Recalculate();
    }

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    public NumberField Zumischrate { get; }

    public NumberField Verschaeumungszahl { get; }

    public NumberField SchaummittelVorrat { get; }

    public NumberField WasserVorrat { get; }

    public NumberField Laenge { get; }

    public NumberField Breite { get; }

    public NumberField Hoehe { get; }

    public NumberField Zuschlag { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVorrat))]
    private bool _isRaum;

    public bool IsVorrat
    {
        get => !IsRaum;
        set => IsRaum = !value;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    private IReadOnlyList<ResultLine> _results = [];

    [ObservableProperty]
    private string _resultNote = string.Empty;

    public bool HasResults => Results.Count > 0;

    /// <summary>How the results are calculated, one step per line, with the values entered so far (#103).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    partial void OnIsRaumChanged(bool value)
    {
        _settings.Set(RaumKey, value.ToString(CultureInfo.InvariantCulture));
        Recalculate();
    }

    [RelayCommand]
    private void SetZumischrate(string percent) => Zumischrate.Text = percent;

    [RelayCommand]
    private void SetVerschaeumungszahl(string zahl) => Verschaeumungszahl.Text = zahl;

    /// <summary>The next job starts here: the amounts go, the foam in use stays.</summary>
    [RelayCommand]
    private void Reset() => Undo.Reset([SchaummittelVorrat, WasserVorrat, Laenge, Breite, Hoehe, Zuschlag], () =>
    {
        SchaummittelVorrat.Text = string.Empty;
        WasserVorrat.Text = string.Empty;
        Laenge.Text = string.Empty;
        Breite.Text = string.Empty;
        Hoehe.Text = string.Empty;
        Zuschlag.Text = "0";
    });

    private static string Liter(decimal value) => $"{Formatting.Number(value, 0)} l";

    private static string Kubikmeter(decimal value) => $"{Formatting.Number(value, 1)} m³";

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    private static string Key(string name) => $"{SchaummittelModule.HelperId}.{name}";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    // The fields of the page that is open: an error in a field of the other one is not on screen.
    private NumberField[] Fields => IsRaum
        ? [Zumischrate, Verschaeumungszahl, Laenge, Breite, Hoehe, Zuschlag]
        : [Zumischrate, Verschaeumungszahl, SchaummittelVorrat, WasserVorrat];

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();
        _screenReader.AnnounceRechner(Fields, Results.Select(r => $"{r.Label} {r.Value}"));
    }

    private void Recalculate()
    {
        if (IsRaum)
        {
            ShowRaum();
        }
        else
        {
            ShowVorrat();
        }
    }

    private void ShowVorrat()
    {
        Rechenweg = SchaumRechenweg.Vorrat(
            SchaummittelVorrat.Value, WasserVorrat.Value, Zumischrate.Value, Verschaeumungszahl.Value);
        if (!WasserVorrat.IsValid
            || Zumischrate.Value is not { } zumisch
            || Verschaeumungszahl.Value is not { } zahl
            || SchaummittelVorrat.Value is not { } schaummittel)
        {
            Clear();
            return;
        }

        var ergebnis = SchaumRechner.Vorrat(schaummittel, WasserVorrat.Value, zumisch, zahl);
        ResultNote = ergebnis.Limit == Limit.Wasser
            ? "Reicht bis das Wasser leer ist."
            : "Reicht bis das Schaummittel leer ist.";
        Results =
        [
            new("Schaum", Kubikmeter(ergebnis.SchaumKubikmeter)),
            new("Gemisch", Liter(ergebnis.GemischLiter)),
            new("Schaummittel", Liter(ergebnis.SchaummittelLiter)),
            new("Wasser", Liter(ergebnis.WasserLiter)),
        ];
    }

    private void ShowRaum()
    {
        // An empty Zuschlag counts as none, as in the result; a bad one is not known.
        Rechenweg = SchaumRechenweg.Raum(
            Laenge.Value,
            Breite.Value,
            Hoehe.Value,
            Zuschlag.IsValid ? Zuschlag.Value ?? 0m : null,
            Zumischrate.Value,
            Verschaeumungszahl.Value);
        if (!Zuschlag.IsValid
            || Zumischrate.Value is not { } zumisch
            || Verschaeumungszahl.Value is not { } zahl
            || Laenge.Value is not { } laenge
            || Breite.Value is not { } breite
            || Hoehe.Value is not { } hoehe)
        {
            Clear();
            return;
        }

        var zuschlag = Zuschlag.Value ?? 0m;
        var ergebnis = SchaumRechner.Raum(laenge, breite, hoehe, zuschlag, zumisch, zahl);
        ResultNote = $"Mit {Formatting.Number(zuschlag, zuschlag.Scale)} % Zuschlag für Verluste.";
        Results =
        [
            new("Raum", Kubikmeter(ergebnis.VolumenKubikmeter)),
            new("Schaum", Kubikmeter(ergebnis.SchaumKubikmeter)),
            new("Gemisch", Liter(ergebnis.GemischLiter)),
            new("Schaummittel", Liter(ergebnis.SchaummittelLiter)),
            new("Wasser", Liter(ergebnis.WasserLiter)),
        ];
    }

    private void Clear()
    {
        ResultNote = string.Empty;
        Results = [];
    }
}

/// <summary>One line of the result: what, and how much, already formatted.</summary>
public sealed record ResultLine(string Label, string Value);
