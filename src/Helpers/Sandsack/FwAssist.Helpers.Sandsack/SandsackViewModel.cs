using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Core;

namespace FwAssist.Helpers.Sandsack;

/// <summary>
/// What a Sandsackdamm of a given length and height takes: sacks, sand, and with the Helfer at hand,
/// the time, on the RECHNER tab; the rest of the Taschenkarte on the DEICHVERTEIDIGUNG tab (#83).
/// The inputs and the tab are kept in <see cref="IHelperSettings"/> as they change: an Einsatz does
/// not wait for a phone that was killed in the background. The sections of DEICHVERTEIDIGUNG start
/// folded every time the helper is created, and that is not stored.
/// What is measured at an Einsatz goes to the device-only settings, never into a backup (#226).
/// </summary>
public sealed partial class SandsackViewModel : ObservableObject
{
    private const string Ratschlag =
        "Dichter Verbund, Folie nur wasserseitig. Fachberater Deichverteidigung hinzuziehen.";

    private const string SeiteKey = SandsackModule.HelperId + ".seite";

    private static readonly string MaxHoeheText = Formatting.Number(SandsackRechner.MaxHoeheMeter, 1);

    // What is measured at an Einsatz stays on the phone (#226); the rest is the crew's own equipment
    // or a choice, and may go into the backup.
    private static readonly string[] Messungen = ["laenge", "hoehe", "helfer"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">The choices and the equipment, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    public SandsackViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        Undo = new(screenReader);
        _seite = Enum.TryParse<SandsackSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : SandsackSeite.Rechner;

        Laenge = Field(new("laenge", "Länge des Damms in m", 1m, 10000m, "Von 1 bis 10.000 m möglich."));
        Hoehe = Field(new("hoehe", "Höhe des Damms in m", 0.1m, SandsackRechner.MaxHoeheMeter, $"Von 0,1 bis {MaxHoeheText} m möglich."));
        Helfer = Field(new("helfer", "Anzahl Helfer", 1m, 1000m, "Von 1 bis 1.000 möglich."));
        Recalculate();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRechner))]
    [NotifyPropertyChangedFor(nameof(IsDeichverteidigung))]
    private SandsackSeite _seite;

    [ObservableProperty]
    private bool _sandsackOffen;

    [ObservableProperty]
    private bool _dammOffen;

    [ObservableProperty]
    private bool _quellkadeOffen;

    [ObservableProperty]
    private bool _deichfussOffen;

    [ObservableProperty]
    private bool _amDeichOffen;

    [ObservableProperty]
    private bool _materialOffen;

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsRechner
    {
        get => Seite == SandsackSeite.Rechner;
        set => Choose(value, SandsackSeite.Rechner);
    }

    public bool IsDeichverteidigung
    {
        get => Seite == SandsackSeite.Deichverteidigung;
        set => Choose(value, SandsackSeite.Deichverteidigung);
    }

    public NumberField Laenge { get; }

    public NumberField Hoehe { get; }

    public NumberField Helfer { get; }

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    public static string Quellen => Sandsackvorgaben.Quellen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    private IReadOnlyList<ResultLine> _results = [];

    public bool HasResults => Results.Count > 0;

    /// <summary>Which row of the table was used, how wide the dam has to be, and how to build it.</summary>
    [ObservableProperty]
    private string _hinweis = string.Empty;

    /// <summary>How the results are calculated, one step per line, with the values entered so far (#87).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    [RelayCommand]
    private void Reset() => Undo.Reset(Fields, () =>
    {
        Laenge.Text = string.Empty;
        Hoehe.Text = string.Empty;
        Helfer.Text = string.Empty;
    });

    partial void OnSeiteChanged(SandsackSeite value) => _settings.Set(SeiteKey, value.ToString());

    private void Choose(bool isChosen, SandsackSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    private static string Key(string name) => $"{SandsackModule.HelperId}.{name}";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    private NumberField[] Fields => [Laenge, Hoehe, Helfer];

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();
        _screenReader.AnnounceRechner(Fields, Results.Select(r => $"{r.Label} {r.Value}"));
    }

    private void Recalculate()
    {
        Rechenweg = SandsackRechenweg.Zeilen(Laenge.Value, Hoehe.Value, Helfer.Value);
        if (Hoehe.Value is not { } hoehe)
        {
            Hinweis = Ratschlag;
            Results = [];
            return;
        }

        var stufe = SandsackRechner.Stufe(hoehe);
        Hinweis = $"Gerechnet für {Formatting.Number(stufe.HoeheMeter, 1)} m Höhe. "
            + $"Basisbreite mindestens {Formatting.Number(SandsackRechner.Basisbreite(hoehe), 1)} m. "
            + Ratschlag;

        if (Laenge.Value is not { } laenge)
        {
            Results = [];
            return;
        }

        var saecke = SandsackRechner.Saecke(laenge, stufe);
        var sand = SandsackRechner.SandKubikmeter(laenge, stufe);
        List<ResultLine> lines =
        [
            new("Sandsäcke", Formatting.Number(saecke, 0)),
            new("Sand", $"{Formatting.Number(sand, 1)} m³"),
            new("Sand, nass", $"{Formatting.Number(SandsackRechner.SandTonnen(sand), 1)} t"),
        ];

        if (Helfer.Value is { } helfer)
        {
            lines.Add(new("Arbeitszeit", SandsackRechenweg.Dauer(SandsackRechner.Arbeitszeit(saecke, helfer))));
        }

        Results = lines;
    }
}

/// <summary>One line of the result: what, and how much, already formatted.</summary>
public sealed record ResultLine(string Label, string Value);
