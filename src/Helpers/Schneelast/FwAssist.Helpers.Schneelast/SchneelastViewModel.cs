using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Helpers.Schneelast;

/// <summary>
/// Schneelast (#18): the WIEGEN tab works out the load on a roof from weighed samples, the ZONE tab
/// estimates what today's norm requires the roof to carry, the EINSATZ tab says what to look out for. Every field is kept as it is typed: an Einsatz does not wait for
/// a phone that was killed in the background. What is measured at an Einsatz goes to the
/// device-only settings, never into a backup; the pipe and the zone are the crew's own and may (#226).
/// </summary>
public sealed partial class SchneelastViewModel : ObservableObject, IMitAbkuerzungen
{
    /// <summary>What to do on the roof, over the fields.</summary>
    public const string Anleitung =
        "Rohr senkrecht zur Dachfläche bis zur Dachhaut einstechen, nur den Schnee wiegen. An 3 Stellen, auch in Verwehungen. Eis nur eintragen, wenn es nicht mitgewogen ist.";

    /// <summary>The notice under the results. It names who measures and judges, and is there before them.</summary>
    public const string Richtwert =
        "Richtwert. Sagt nicht, ob das Dach hält. Messen und beurteilen: Tragwerksplaner oder Fachberater Bau des THW.";

    /// <summary>What the ZONE tab is for, over its fields.</summary>
    public const string ZoneAnleitung =
        "Statik nicht zur Hand? Zone, Höhe und Dachneigung ergeben die Schneelast, die die heutige Norm für das Dach verlangt.";

    /// <summary>Where a crew finds its zone. It is asked for once, so before an Einsatz.</summary>
    public const string ZoneFinden =
        "Das DIBt führt die Zone jeder Gemeinde in der Liste „Zuordnung der Schneelastzonen nach Verwaltungsgrenzen“. Einmal wählen, sie bleibt gespeichert.";

    /// <summary>The DIBt's page with the current list and its date, one tap from the file itself.</summary>
    public const string ZonenlisteAdresse =
        "https://www.dibt.de/de/aktuelles/meldungen/nachricht-detail/meldung/aktualisiert-zuordnung-der-windlast-und-schneelastzonen-nach-verwaltungsgrenzen";

    /// <summary>What stands under the link when nothing opened it.</summary>
    public const string LinkFehler = "Link konnte nicht geöffnet werden. Im Browser suchen: DIBt Schneelastzonen.";

    /// <summary>The notice on the ZONE tab: an estimate, and who to ask.</summary>
    public const string ZoneRichtwert =
        "Geschätzt. Kein Nachweis für dieses Gebäude. Immer mit einem Statiker prüfen, was das Dach trägt.";

    /// <summary>The same beside the measured load on WIEGEN.</summary>
    public const string NormHinweis = "Norm heute: Schätzung aus der Zone. Mit einem Statiker prüfen, was das Dach trägt.";

    /// <summary>Why there is no value for a roof this steep.</summary>
    public const string ZuSteil = "Ab 60° rechnet die Norm ohne Schnee auf dem Dach. Statiker fragen.";

    private const string SeiteKey = SchneelastModule.HelperId + ".seite";
    private const string ZoneKey = SchneelastModule.HelperId + ".zone";
    private const string ProbeError = "Von 0,01 bis 50 kg möglich.";

    private static readonly string[] Messungen = ["probe1", "probe2", "probe3", "eis", "neigung", "grundflaeche", "statik", "hoehe"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;
    private readonly IExternalLinks? _links;

    /// <param name="settings">The tab, the pipe and the zone, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    /// <param name="links">Opens the DIBt's page; without it the page offers no link.</param>
    public SchneelastViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null, IExternalLinks? links = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        _links = links;
        Undo = new(screenReader);
        _seite = Enum.TryParse<SchneelastSeite>(settings.Get(SeiteKey), out var seite) && Enum.IsDefined(seite)
            ? seite
            : SchneelastSeite.Wiegen;

        Probe1 = Field(new("probe1", "Probe 1 in kg", 0.01m, 50m, ProbeError));
        Probe2 = Field(new("probe2", "Probe 2 in kg", 0.01m, 50m, ProbeError));
        Probe3 = Field(new("probe3", "Probe 3 in kg", 0.01m, 50m, ProbeError));
        Durchmesser = Field(new("durchmesser", "Rohr innen in cm", 5m, 50m, "Von 5 bis 50 cm möglich."));
        Eis = Field(new("eis", "Eisschicht in cm", 0m, 100m, "Von 0 bis 100 cm möglich."));
        Neigung = Field(new("neigung", "Dachneigung in °", 0m, SchneelastRechner.MaxNeigung, "Von 0 bis 60° möglich."));
        Grundflaeche = Field(new("grundflaeche", "Grundfläche in m²", 1m, 100000m, "Von 1 bis 100.000 m² möglich."));
        Statik = Field(new("statik", "Schneelast laut Statik in kN/m²", 0.1m, 50m, "Von 0,1 bis 50 kN/m² möglich."));
        Hoehe = Field(new("hoehe", "Höhe über dem Meer in m", 0m, Normlast.MaxHoehe, "Von 0 bis 1.500 m möglich."));
        _zone = Schneelastzone.Finde(settings.Get(ZoneKey));
        Zonen = [.. Schneelastzone.Alle.Select(z => new ZoneWahl(z, z == _zone, Choose))];
        Recalculate();
    }

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    public NumberField Probe1 { get; }

    public NumberField Probe2 { get; }

    public NumberField Probe3 { get; }

    /// <summary>The pipe's inner diameter. The crew's own pipe, so ZURÜCKSETZEN leaves it.</summary>
    public NumberField Durchmesser { get; }

    public NumberField Eis { get; }

    public NumberField Neigung { get; }

    public NumberField Grundflaeche { get; }

    public NumberField Statik { get; }

    /// <summary>The height of the building's site, for the ZONE tab.</summary>
    public NumberField Hoehe { get; }

    /// <summary>The zones to choose from. The crew's own Gemeinde, so ZURÜCKSETZEN leaves the choice.</summary>
    public IReadOnlyList<ZoneWahl> Zonen { get; }

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    public IReadOnlyList<Abkuerzung> Abkuerzungen => SchneelastAbkuerzungen.Alle;

    public string? AktuelleSeite => Seite.ToString();

    /// <summary>Whether the DIBt's list can be opened from here.</summary>
    public bool HasLink => _links is not null;

    /// <summary>Why the list did not open; <see langword="null"/> when it did.</summary>
    [ObservableProperty]
    private string? _linkError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWiegen))]
    [NotifyPropertyChangedFor(nameof(IsZone))]
    [NotifyPropertyChangedFor(nameof(IsEinsatz))]
    [NotifyPropertyChangedFor(nameof(IsRechner))]
    [NotifyPropertyChangedFor(nameof(AktuelleSeite))]
    private SchneelastSeite _seite;

    // A RadioButton also writes false when another one is chosen, and that must not change anything.
    public bool IsWiegen
    {
        get => Seite == SchneelastSeite.Wiegen;
        set => Seite = value ? SchneelastSeite.Wiegen : Seite;
    }

    public bool IsZone
    {
        get => Seite == SchneelastSeite.Zone;
        set => Seite = value ? SchneelastSeite.Zone : Seite;
    }

    /// <summary>Whether the tab has fields, and so ZURÜCKSETZEN.</summary>
    public bool IsRechner => Seite != SchneelastSeite.Einsatz;

    public bool IsEinsatz
    {
        get => Seite == SchneelastSeite.Einsatz;
        set => Seite = value ? SchneelastSeite.Einsatz : Seite;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    private IReadOnlyList<ResultLine> _results = [];

    public bool HasResults => Results.Count > 0;

    /// <summary>That more samples are needed; empty with three of them, or without a result.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResultNote))]
    private string _resultNote = string.Empty;

    public bool HasResultNote => ResultNote.Length > 0;

    /// <summary>How the results are calculated, one step per line, with the values entered so far (#103).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    /// <summary>What today's norm requires of the roof, on the ZONE tab.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNormResults))]
    private IReadOnlyList<ResultLine> _normResults = [];

    public bool HasNormResults => NormResults.Count > 0;

    /// <summary>Whether the roof is too steep for the norm to count snow on it.</summary>
    [ObservableProperty]
    private bool _isZuSteil;

    /// <summary>Whether the norm's estimate stands beside the measured load.</summary>
    [ObservableProperty]
    private bool _hasNormHinweis;

    /// <summary>How the ZONE tab gets to its result.</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _normRechenweg = [];

    private Schneelastzone? _zone;

    private NumberField[] Felder => [Probe1, Probe2, Probe3, Durchmesser, Eis, Neigung, Grundflaeche, Statik, Hoehe];

    partial void OnSeiteChanged(SchneelastSeite value)
    {
        LinkError = null;
        _settings.Set(SeiteKey, value.ToString());
    }

    /// <summary>Opens the DIBt's page with the zone of every Gemeinde in the browser.</summary>
    [RelayCommand]
    private void OpenZonenliste()
    {
        LinkError = HttpUrlValidator.TryGetHttpUri(ZonenlisteAdresse, out var uri) && _links?.TryOpen(uri) == true
            ? null
            : LinkFehler;
        if (LinkError is { } error)
        {
            _screenReader?.Announce(error);
        }
    }

    /// <summary>The next roof starts here: what was measured goes, the pipe stays.</summary>
    [RelayCommand]
    private void Reset()
    {
        NumberField[] gemessen = [.. Felder.Where(f => f != Durchmesser)];
        Undo.Reset(gemessen, () =>
        {
            foreach (var feld in gemessen)
            {
                feld.Text = string.Empty;
            }
        });
    }

    private static string Key(string name) => $"{SchneelastModule.HelperId}.{name}";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    private void Choose(Schneelastzone zone)
    {
        _zone = zone;
        _settings.Set(ZoneKey, zone.Name);
        Changed();
    }

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();

        // Only the fields on screen: an error on the other tab must not silence this one's result.
        _screenReader.AnnounceRechner(IsZone ? [Hoehe, Neigung] : Felder.Where(f => f != Hoehe), Gesprochen());
    }

    // The results of the open tab with the advice beside them: a load heard without it could be
    // taken for what the roof carries.
    private IEnumerable<string> Gesprochen()
    {
        var results = IsZone ? NormResults : Results;
        if (results.Count == 0)
        {
            return [];
        }

        string[] rat = IsZone ? [ZoneRichtwert] : HasNormHinweis ? [NormHinweis, Richtwert] : [Richtwert];
        return results.Select(r => $"{r.Label} {r.Value.Replace("\n", ", ", StringComparison.Ordinal)}").Concat(rat.Select(r => r.TrimEnd('.')));
    }

    private void Recalculate()
    {
        var norm = RecalculateNorm();
        var eingabe = new SchneelastEingabe(
            [.. new[] { Probe1, Probe2, Probe3 }.Select(p => p.Value).OfType<decimal>()],
            Durchmesser.Value,
            Eis.Value,
            Neigung.Value,
            Grundflaeche.Value,
            Statik.Value);

        // A sample or an ice layer that cannot be read must not drop out silently: the load would
        // come out too low.
        var lesbar = Probe1.IsValid && Probe2.IsValid && Probe3.IsValid && Eis.IsValid;
        Rechenweg = SchneelastRechenweg.Schritte(lesbar ? eingabe : eingabe with { ProbenKg = [] }, norm);
        if (!lesbar || eingabe.Rechne() is not { } ergebnis)
        {
            Results = [];
            HasNormHinweis = false;
            ResultNote = string.Empty;
            return;
        }

        var proben = eingabe.ProbenKg.Count;
        Results = [.. Lines(ergebnis, eingabe, proben), .. NormLine("Norm heute, geschätzt", norm)];
        HasNormHinweis = norm is not null;
        ResultNote = proben < SchneelastRechner.EmpfohleneProben
            ? $"Erst {(proben == 1 ? "1 Probe" : $"{proben} Proben")}. An {SchneelastRechner.EmpfohleneProben} Stellen messen."
            : string.Empty;
    }

    // The estimate for the ZONE tab; null while something is missing or the roof is too steep for one.
    private Normlast? RecalculateNorm()
    {
        NormRechenweg = NormlastRechenweg.Schritte(_zone, Hoehe.Value, Neigung.Value);
        IsZuSteil = Neigung.Value >= Normlast.SteilAb;
        var norm = !IsZuSteil && _zone is { } zone && Hoehe.Value is { } hoehe && Neigung.Value is { } neigung
            ? Normlast.Rechne(zone, hoehe, neigung)
            : null;
        NormResults = [.. NormLine("Auf dem Dach", norm)];
        return norm;
    }

    private static IEnumerable<ResultLine> NormLine(string label, Normlast? norm) =>
        norm is null ? [] : [new(label, $"{SchneelastRechenweg.KgJeQm(norm.Kg)}\n{SchneelastRechenweg.KilonewtonJeQm(norm.Dach)}")];

    private static IEnumerable<ResultLine> Lines(SchneelastErgebnis ergebnis, SchneelastEingabe eingabe, int proben)
    {
        yield return new(proben == 1 ? "Aus 1 Probe" : $"Mittel aus {proben} Proben", Last(ergebnis.Mittel));
        if (proben > 1)
        {
            yield return new("Schwerste Probe", Last(ergebnis.Schwerste));
        }

        if (eingabe.GrundflaecheQm is { } qm)
        {
            yield return new("Ganzes Dach", SchneelastRechenweg.Tonnen(SchneelastRechner.GesamtKg(ergebnis.Mittel.JeGrundriss, qm)));
        }

        if (eingabe.StatikKilonewton is { } statik)
        {
            yield return new(proben == 1 ? "Anteil an der Statik" : "Mittel, Anteil an der Statik", Anteil(ergebnis.Mittel, statik));
            if (proben > 1)
            {
                yield return new("Schwerste, Anteil an der Statik", Anteil(ergebnis.Schwerste, statik));
            }
        }
    }

    // Both units: the crew thinks in kg, the Statik is in kN.
    private static string Last(Dachlast last) =>
        $"{SchneelastRechenweg.KgJeQm(last.JeGrundriss)}\n{SchneelastRechenweg.KilonewtonJeQm(last.Kilonewton)}";

    private static string Anteil(Dachlast last, decimal statik) =>
        SchneelastRechenweg.Prozent(SchneelastRechner.AnteilProzent(last.Kilonewton, statik));
}
