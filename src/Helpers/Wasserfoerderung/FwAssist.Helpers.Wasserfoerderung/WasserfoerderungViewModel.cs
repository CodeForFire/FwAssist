using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Core;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// Wasserförderung über lange Schlauchstrecken (#14): the Druckverlust of a B-Leitung, the number
/// of pumps and the distance between them, before a Schlauch is laid. Everything is kept in
/// <see cref="IHelperSettings"/> as it is typed: an Einsatz does not wait for a phone that was
/// killed in the background. What is measured at an Einsatz goes to the device-only settings, never
/// into a backup (#226).
/// </summary>
public sealed partial class WasserfoerderungViewModel : ObservableObject
{
    /// <summary>Under the results, always: what they hold for.</summary>
    public const string Richtwerte =
        "Richtwerte für gummierte B-Druckschläuche, wenn die Höhe gleichmäßig über die Förderstrecke verteilt ist.";

    /// <summary>Above 1.000 l/min the source splits the water over two lines.</summary>
    public const string ZweiLeitungen =
        "Über 1.000 l/min auf zwei B-Leitungen verteilen. Dann mit dem Förderstrom einer Leitung rechnen.";

    /// <summary>What stands ready beside the Förderstrecke.</summary>
    public const string Ersatz = "Ersatz bereithalten: je Pumpe zwei B-Schläuche, je drei Pumpen eine Reservepumpe.";

    /// <summary>In place of the pumps, where not even one Schlauch per pump is covered.</summary>
    public const string ZuSteil = "Zu steil: Der verfügbare Druck reicht nicht für einen B-Schlauch je Pumpe.";

    /// <summary>The Reserve is not from the source, and the page says so.</summary>
    public const string ReserveHinweis =
        "Die Reserve ist eine Annahme dieser App und steht nicht in der Quelle. Ohne Reserve: 0 eingeben.";

    /// <summary>The source, as the page names it.</summary>
    public const string Quelle = "Quelle: " + WasserfoerderungRechner.Quelle + ".";

    private const string HoeheError = "Von 0 bis 2.000 m möglich.";
    private const decimal MaxHoeheMeter = 2000m;

    // What is measured at an Einsatz stays on the phone (#226); the rest is the crew's own equipment
    // or a choice, and may go into the backup.
    private static readonly string[] Messungen = ["strecke", "steigung", "gefaelle"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">The choices and the equipment, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    public WasserfoerderungViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        Undo = new(screenReader);

        Strecke = Field(new("strecke", "Förderstrecke in m", 20m, 20000m, "Von 20 bis 20.000 m möglich."));
        Steigung = Field(new("steigung", "Steigung in m", 0m, MaxHoeheMeter, HoeheError));
        Gefaelle = Field(new("gefaelle", "Gefälle in m", 0m, MaxHoeheMeter, HoeheError));
        Foerderstrom = Field(new(
            "foerderstrom",
            "Förderstrom in l/min",
            1m,
            WasserfoerderungRechner.MaxFoerderstrom,
            "Von 1 bis 1.200 l/min je B-Leitung möglich.",
            "800"));

        // 8 bar is the smaller of the source's two Ausgangsdrücke and gives the shorter Pumpenabstand.
        Ausgangsdruck = Field(new("ausgangsdruck", "Ausgangsdruck in bar", 4m, 10m, "Von 4 bis 10 bar möglich.", "8"));

        // At most 2 bar, so that the smallest Ausgangsdruck still leaves pressure for the way.
        Reserve = Field(new(
            "reserve",
            "Reserve je Pumpe in bar",
            0m,
            2m,
            "Von 0 bis 2 bar möglich.",
            Formatting.Number(WasserfoerderungRechner.ReserveBar, 1)));
        Recalculate();
    }

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    public NumberField Strecke { get; }

    public NumberField Steigung { get; }

    public NumberField Gefaelle { get; }

    public NumberField Foerderstrom { get; }

    public NumberField Ausgangsdruck { get; }

    public NumberField Reserve { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    private IReadOnlyList<ResultLine> _results = [];

    [ObservableProperty]
    private string _resultNote = string.Empty;

    public bool HasResults => Results.Count > 0;

    /// <summary>How the results are calculated, one step per line, with the values entered so far (#103).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    [RelayCommand]
    private void SetFoerderstrom(string literJeMinute) => Foerderstrom.Text = literJeMinute;

    [RelayCommand]
    private void SetAusgangsdruck(string bar) => Ausgangsdruck.Text = bar;

    /// <summary>The next Förderstrecke starts here: what was measured goes, the pumps, the Förderstrom and the Reserve stay.</summary>
    [RelayCommand]
    private void Reset() => Undo.Reset([Strecke, Steigung, Gefaelle], () =>
    {
        Strecke.Text = string.Empty;
        Steigung.Text = string.Empty;
        Gefaelle.Text = string.Empty;
    });

    private static string Key(string name) => $"{WasserfoerderungModule.HelperId}.{name}";

    // An empty height or Reserve counts as none; a bad one is not known.
    private static decimal? OderNull(NumberField field) => field.IsValid ? field.Value ?? 0m : null;

    private static string Note(int pumpen) => pumpen == 1
        ? "Eine Pumpe an der Wasserentnahme reicht. Die Pumpe an der Einsatzstelle kommt dazu."
        : $"Eine Pumpe an der Wasserentnahme, {Formatting.Number(pumpen - 1)} als Verstärkerpumpe im Pumpenabstand. "
            + "Die Pumpe an der Einsatzstelle kommt dazu.";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();
        _screenReader.AnnounceRechner(
            [Strecke, Steigung, Gefaelle, Foerderstrom, Ausgangsdruck, Reserve],
            Results.Select(r => $"{r.Label} {r.Value}"));
    }

    private void Recalculate()
    {
        var steigung = OderNull(Steigung);
        var gefaelle = OderNull(Gefaelle);
        var reserve = OderNull(Reserve);
        Rechenweg = WasserfoerderungRechenweg.Foerderstrecke(
            Strecke.Value, steigung, gefaelle, Foerderstrom.Value, Ausgangsdruck.Value, reserve);
        if (Strecke.Value is not { } strecke
            || steigung is not { } auf
            || gefaelle is not { } ab
            || Foerderstrom.Value is not { } foerderstrom
            || Ausgangsdruck.Value is not { } ausgangsdruck
            || reserve is not { } zurueck
            || WasserfoerderungRechner.Foerderstrecke(strecke, auf, ab, foerderstrom, ausgangsdruck, zurueck) is not { } ergebnis)
        {
            ResultNote = string.Empty;
            Results = [];
            return;
        }

        var druckverlust = new ResultLine("Druckverlust", WasserfoerderungRechenweg.Bar(ergebnis.DruckverlustBar));
        if (ergebnis.AbstandMeter is not { } abstand || ergebnis.Pumpen is not { } pumpen)
        {
            ResultNote = ZuSteil;
            Results = [druckverlust];
            return;
        }

        ResultNote = Note(pumpen);
        Results =
        [
            druckverlust,
            new("Pumpen", Formatting.Number(pumpen)),
            new("Pumpenabstand", WasserfoerderungRechenweg.Meter(abstand)),
        ];
    }
}

/// <summary>One line of the result: what, and how much, already formatted.</summary>
public sealed record ResultLine(string Label, string Value);
