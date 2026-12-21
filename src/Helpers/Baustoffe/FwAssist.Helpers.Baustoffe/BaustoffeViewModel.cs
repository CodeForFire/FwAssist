using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Helpers.Baustoffe;

/// <summary>
/// Baustoffe im Brand (#16): the HOLZ tab works out what the fire has left of a timber member, the
/// STAHL, BETON and MAUERWERK tabs say what to look for. The tab, the wood, the sides in the fire
/// and every field are kept in <see cref="IHelperSettings"/> as they are chosen or typed: an Einsatz
/// does not wait for a phone that was killed in the background.
/// What is measured at an Einsatz goes to the device-only settings, never into a backup (#226).
/// </summary>
public sealed partial class BaustoffeViewModel : ObservableObject
{
    /// <summary>The banner over the results. It names what the figures leave out.</summary>
    public const string Richtwert =
        "Richtwert. Sagt nicht, ob das Bauteil trägt: Auslastung, Auflager und Last sind unbekannt.";

    /// <summary>What the Rechner covers, under the banner.</summary>
    public const string Geltung =
        "Gilt für ungeschütztes Holz im Vollbrand. Nicht für Brettsperrholz und nicht für Holz hinter einer Bekleidung.";

    /// <summary>The hint under the time field, short enough for one or two lines.</summary>
    public const string ZeitHinweis = "Vollbrand an diesem Bauteil. Unbekannt? Ab Alarm zählen.";

    /// <summary>The note once nothing that carries is left.</summary>
    public const string Durchgebrannt = "Kein tragendes Holz mehr im Querschnitt.";

    /// <summary>The note for a column, which gets no Rest-Biegewiderstand.</summary>
    public const string Stuetze =
        "Stütze: kein Rest-Biegewiderstand. Ihre Knicklast sinkt schneller als ihre Fläche.";

    private const string SeiteKey = BaustoffeModule.HelperId + ".seite";
    private const string HolzKey = BaustoffeModule.HelperId + ".holz";
    private const string SeitenKey = BaustoffeModule.HelperId + ".brandseiten";
    private const string MassError = "Von 1 bis 300 cm möglich.";
    private const decimal MinMass = 1m;
    private const decimal MaxMass = 300m;

    // What is measured at an Einsatz stays on the phone (#226); the rest is the crew's own equipment
    // or a choice, and may go into the backup.
    private static readonly string[] Messungen = ["breite", "hoehe", "brenndauer"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">The choices and the equipment, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    public BaustoffeViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        Undo = new(screenReader);
        _seite = Stored(settings, SeiteKey, BaustoffeSeite.Holz);
        _holzart = Stored(settings, HolzKey, Holzart.Vollholz);
        _brandseiten = Stored(settings, SeitenKey, Brandseiten.UntenUndSeiten);

        Breite = Field(new("breite", "Breite in cm", MinMass, MaxMass, MassError));
        Hoehe = Field(new("hoehe", "Höhe in cm", MinMass, MaxMass, MassError));
        Brenndauer = Field(new("brenndauer", "Brennt seit in min", 1m, 240m, "Von 1 bis 240 min möglich."));
        Recalculate();
    }

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    public NumberField Breite { get; }

    public NumberField Hoehe { get; }

    public NumberField Brenndauer { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHolz))]
    [NotifyPropertyChangedFor(nameof(IsStahl))]
    [NotifyPropertyChangedFor(nameof(IsBeton))]
    [NotifyPropertyChangedFor(nameof(IsMauerwerk))]
    [NotifyPropertyChangedFor(nameof(Abschnitte))]
    private BaustoffeSeite _seite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HolzartText))]
    [NotifyPropertyChangedFor(nameof(IsVollholz))]
    [NotifyPropertyChangedFor(nameof(IsBrettschichtholz))]
    [NotifyPropertyChangedFor(nameof(IsLaubholz))]
    private Holzart _holzart;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BrandseitenText))]
    [NotifyPropertyChangedFor(nameof(IsUntenUndSeiten))]
    [NotifyPropertyChangedFor(nameof(IsAlleSeiten))]
    [NotifyPropertyChangedFor(nameof(IsEineSeite))]
    private Brandseiten _brandseiten;

    // A RadioButton also writes false when another one is chosen, and that must not change anything.
    public bool IsHolz
    {
        get => Seite == BaustoffeSeite.Holz;
        set => Choose(value, () => Seite = BaustoffeSeite.Holz);
    }

    public bool IsStahl
    {
        get => Seite == BaustoffeSeite.Stahl;
        set => Choose(value, () => Seite = BaustoffeSeite.Stahl);
    }

    public bool IsBeton
    {
        get => Seite == BaustoffeSeite.Beton;
        set => Choose(value, () => Seite = BaustoffeSeite.Beton);
    }

    public bool IsMauerwerk
    {
        get => Seite == BaustoffeSeite.Mauerwerk;
        set => Choose(value, () => Seite = BaustoffeSeite.Mauerwerk);
    }

    public bool IsVollholz
    {
        get => Holzart == Holzart.Vollholz;
        set => Choose(value, () => Holzart = Holzart.Vollholz);
    }

    public bool IsBrettschichtholz
    {
        get => Holzart == Holzart.Brettschichtholz;
        set => Choose(value, () => Holzart = Holzart.Brettschichtholz);
    }

    public bool IsLaubholz
    {
        get => Holzart == Holzart.Laubholz;
        set => Choose(value, () => Holzart = Holzart.Laubholz);
    }

    public bool IsUntenUndSeiten
    {
        get => Brandseiten == Brandseiten.UntenUndSeiten;
        set => Choose(value, () => Brandseiten = Brandseiten.UntenUndSeiten);
    }

    public bool IsAlleSeiten
    {
        get => Brandseiten == Brandseiten.AlleSeiten;
        set => Choose(value, () => Brandseiten = Brandseiten.AlleSeiten);
    }

    public bool IsEineSeite
    {
        get => Brandseiten == Brandseiten.EineSeite;
        set => Choose(value, () => Brandseiten = Brandseiten.EineSeite);
    }

    /// <summary>The chosen wood in full, under its short buttons: "Brettschichtholz aus Nadelholz".</summary>
    public string HolzartText => BaustoffeRechenweg.Name(Holzart);

    /// <summary>The chosen sides in full, under their short buttons.</summary>
    public string BrandseitenText => BaustoffeRechenweg.Name(Brandseiten);

    /// <summary>The sections of the chosen tab; on HOLZ, those under the Rechner.</summary>
    public IReadOnlyList<ReferenzAbschnitt> Abschnitte => Baustoffinhalte.Of(Seite);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    private IReadOnlyList<ResultLine> _results = [];

    public bool HasResults => Results.Count > 0;

    /// <summary>The time the results hold for, over them: "NACH 30 MINUTEN BRAND".</summary>
    [ObservableProperty]
    private string _resultHeading = string.Empty;

    /// <summary>A column, or a member burnt through; empty otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResultNote))]
    private string _resultNote = string.Empty;

    public bool HasResultNote => ResultNote.Length > 0;

    /// <summary>The cross-section to scale, or <see langword="null"/> without a result.</summary>
    [ObservableProperty]
    private Querschnittbild? _zeichnung;

    /// <summary>What the drawing shows, for a screen reader.</summary>
    [ObservableProperty]
    private string _zeichnungName = string.Empty;

    /// <summary>The legend: the charred depth.</summary>
    [ObservableProperty]
    private string _legendeVerkohlt = string.Empty;

    /// <summary>The legend: the heated layer.</summary>
    [ObservableProperty]
    private string _legendeDurchwaermt = string.Empty;

    /// <summary>How the results are calculated, one step per line, with the values entered so far (#103).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    partial void OnSeiteChanged(BaustoffeSeite value) => _settings.Set(SeiteKey, value.ToString());

    partial void OnHolzartChanged(Holzart value)
    {
        _settings.Set(HolzKey, value.ToString());
        Changed();
    }

    partial void OnBrandseitenChanged(Brandseiten value)
    {
        _settings.Set(SeitenKey, value.ToString());
        Changed();
    }

    /// <summary>The next member starts here: the numbers go, the wood and the sides stay.</summary>
    [RelayCommand]
    private void Reset() => Undo.Reset([Breite, Hoehe, Brenndauer], () =>
    {
        Breite.Text = string.Empty;
        Hoehe.Text = string.Empty;
        Brenndauer.Text = string.Empty;
    });

    private static T Stored<T>(IHelperSettings settings, string key, T fallback)
        where T : struct, Enum =>
        Enum.TryParse<T>(settings.Get(key), out var value) && Enum.IsDefined(value) ? value : fallback;

    private static void Choose(bool isChosen, Action choose)
    {
        if (isChosen)
        {
            choose();
        }
    }

    private static string Prozent(decimal value) => $"{BaustoffeRechenweg.Zahl(value)} %";

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    private static string Key(string name) => $"{BaustoffeModule.HelperId}.{name}";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();
        _screenReader.AnnounceRechner(
            [Breite, Hoehe, Brenndauer],
            Results.Select(r => $"{r.Label} {r.Value}").Prepend(ResultHeading).Where(s => s.Length > 0));
    }

    private void Recalculate()
    {
        Rechenweg = BaustoffeRechenweg.Holz(Holzart, Brandseiten, Breite.Value, Hoehe.Value, Brenndauer.Value);
        if (Breite.Value is not { } breite || Hoehe.Value is not { } hoehe || Brenndauer.Value is not { } minuten)
        {
            ResultHeading = string.Empty;
            ResultNote = string.Empty;
            Results = [];
            Zeichnung = null;
            ZeichnungName = string.Empty;
            LegendeVerkohlt = string.Empty;
            LegendeDurchwaermt = string.Empty;
            return;
        }

        var ergebnis = HolzRechner.Rechne(Holzart, Brandseiten, breite, hoehe, minuten);
        var zeit = BaustoffeRechenweg.Zahl(minuten);
        ResultHeading = minuten == 1m ? "NACH 1 MINUTE BRAND" : $"NACH {zeit} MINUTEN BRAND";
        var querschnitt = ergebnis.IstDurchgebrannt
            ? "keiner"
            : $"{BaustoffeRechenweg.Rest(ergebnis.RestBreiteCm)} × {BaustoffeRechenweg.Rest(ergebnis.RestHoeheCm)} cm";
        var lines = new List<ResultLine>
        {
            new("Abbrandtiefe", BaustoffeRechenweg.Cm(ergebnis.AbbrandMm)),
            new("Mit durchwärmter Schicht", BaustoffeRechenweg.Cm(ergebnis.WirksamMm)),
            new("Restquerschnitt", querschnitt),
            new("Restfläche", Prozent(ergebnis.RestflaecheProzent)),
        };
        if (ergebnis.Biegung is { } biegung)
        {
            lines.Add(new("Rest-Biegewiderstand", Prozent(biegung.Prozent)));
        }

        Results = lines;
        ResultNote = ergebnis.IstDurchgebrannt ? Durchgebrannt : ergebnis.Biegung is null ? Stuetze : string.Empty;
        Zeichnung = Querschnittbild.Of(Brandseiten, breite, hoehe, ergebnis);
        LegendeVerkohlt = $"verkohlt, {BaustoffeRechenweg.Cm(ergebnis.AbbrandMm)}";
        LegendeDurchwaermt = $"durchwärmt, {BaustoffeRechenweg.Cm(ergebnis.WirksamMm - ergebnis.AbbrandMm)}";
        ZeichnungName = $"Querschnitt {BaustoffeRechenweg.Zahl(breite)} × {BaustoffeRechenweg.Zahl(hoehe)} cm, "
            + (ergebnis.IstDurchgebrannt ? "nichts trägt mehr" : $"davon trägt noch {querschnitt}");
    }
}
