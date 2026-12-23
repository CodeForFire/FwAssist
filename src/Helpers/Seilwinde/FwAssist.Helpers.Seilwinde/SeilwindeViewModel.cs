using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Helpers.Seilwinde;

/// <summary>
/// The Seilwinde (#17): on ZUGKRAFT, the Zugkraft a load needs, whether the device pulls it
/// directly or with one lose Rolle, and what each Anschlagmittel carries; on UMLENKUNGEN, the
/// common setups. A Feuerwehr normally carries one Rolle, so the Zugkraft turns yellow when it is
/// needed and red when it is not enough, with a hint when 2 Rollen would do. The inputs, the
/// choices and the tab are kept in <see cref="IHelperSettings"/> as they change: an Einsatz does
/// not wait for a phone that was killed in the background.
/// What is measured at an Einsatz goes to the device-only settings, never into a backup (#226).
/// </summary>
public sealed partial class SeilwindeViewModel : ObservableObject, IMitAbkuerzungen
{
    /// <summary>Under the choice of Last, while a Schlamm class is chosen.</summary>
    public const string SchlammText = "Im Schlamm gilt derselbe Faktor, ob die Last rollt oder rutscht.";

    /// <summary>When even 2 Rollen are not enough.</summary>
    public const string RatText = "Stärkeres Gerät wählen oder ein zweites Gerät dazunehmen.";

    private const string SeiteKey = SeilwindeModule.HelperId + ".seite";
    private const string UntergrundKey = SeilwindeModule.HelperId + ".untergrund";
    private const string LastKey = SeilwindeModule.HelperId + ".last";

    // What is measured at an Einsatz stays on the phone (#226); the rest is the crew's own equipment
    // or a choice, and may go into the backup.
    private static readonly string[] Messungen = ["gewicht", "neigung"];

    private readonly IHelperSettings _settings;
    private readonly IHelperSettings _deviceOnly;
    private readonly IScreenReader? _screenReader;

    /// <param name="settings">The choices and the equipment, which Android may back up.</param>
    /// <param name="deviceOnly">The fields measured at an Einsatz, which never leave the phone.</param>
    /// <param name="screenReader">Announces the results; none in a test that does not ask.</param>
    public SeilwindeViewModel(IHelperSettings settings, IHelperSettings deviceOnly, IScreenReader? screenReader = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(deviceOnly);
        _settings = settings;
        _deviceOnly = deviceOnly;
        _screenReader = screenReader;
        Undo = new(screenReader);

        _seite = Read(settings, SeiteKey, SeilwindeSeite.Zugkraft);
        _untergrund = Read(settings, UntergrundKey, Untergrund.Wiese);
        _last = Read(settings, LastKey, Lastart.Rollt);

        Gewicht = Field(new("gewicht", "Gewicht der Last in t", 0.1m, 100m, "Von 0,1 bis 100 t möglich."));
        Neigung = Field(new("neigung", "Neigung bergauf in Grad", 0m, 90m, "Von 0 bis 90° möglich."));
        Nennzugkraft = Field(new("nennzugkraft", "Nennzugkraft des Geräts in kN", 1m, 500m, "Von 1 bis 500 kN möglich."));

        Untergruende = Seilwindevorgaben.Untergruende
            .Select(u => new Auswahl(u.Id, u.Label, u.Untertitel, u.Name, Choose))
            .ToList();
        Gewichte = Seilwindevorgaben.Gewichte.Select(v => new Schnellwahl(v, w => Fill(Gewicht, w))).ToList();
        Geraete = Seilwindevorgaben.Geraete.Select(v => new Schnellwahl(v, w => Fill(Nennzugkraft, w))).ToList();
        Lasten =
        [
            new(Lastart.Rollt, "ROLLT", "Räder drehen", "Last rollt, Räder drehen", Choose),
            new(Lastart.Rutscht, "RUTSCHT", "blockiert, auf der Seite", "Last rutscht, blockiert oder auf der Seite", Choose),
        ];
        Mark();
        Recalculate();
    }

    public static IReadOnlyList<string> AnschlagRegeln => Seilwindevorgaben.AnschlagRegeln;

    public static string NurEinHinweis => Seilwindevorgaben.NurEinHinweis;

    public static string Richtwerte => Seilwindevorgaben.Richtwerte;

    public static string Quellen => Seilwindevorgaben.Quellen;

    public static string Sicherheitsabstand => Seilwindevorgaben.Sicherheitsabstand;

    /// <summary>The Festpunkte on UMLENKUNGEN and what each holds.</summary>
    public static IReadOnlyList<ErgebnisZeile> Festpunkte { get; } = Seilwindevorgaben.Festpunkte
        .Select(f => new ErgebnisZeile(f.Label, f.Untertitel, $"{SeilwindeRechenweg.Wie(f.Kilonewton)} kN"))
        .ToList();

    public static string FestpunkteHinweis => Seilwindevorgaben.FestpunkteHinweis;

    /// <summary>The Umlenkrolle's card on UMLENKUNGEN.</summary>
    public static string UmlenkrolleText => "Ändert die Richtung, nicht die Kraft. " + Seilwindevorgaben.Umlenkrolle;

    /// <summary>Under the Rundschlingen on ZUGKRAFT.</summary>
    public static string Kanten => Seilwindevorgaben.Kanten;

    /// <summary>Under the Rundschlingen on ZUGKRAFT: U-förmig × 2 only with parallel strands.</summary>
    public static string UFoermigHinweis => Seilwindevorgaben.UFoermigHinweis;

    public NumberField Gewicht { get; }

    public NumberField Neigung { get; }

    public NumberField Nennzugkraft { get; }

    /// <summary>The Fahrzeuggewichte of the Bergetabelle, as filter chips under the Gewicht.</summary>
    public IReadOnlyList<Schnellwahl> Gewichte { get; }

    /// <summary>MZ 16, MZ 32 and WINDE 50, as filter chips under the Nennzugkraft.</summary>
    public IReadOnlyList<Schnellwahl> Geraete { get; }

    public IReadOnlyList<Auswahl> Untergruende { get; }

    public IReadOnlyList<Auswahl> Lasten { get; }

    /// <summary>RÜCKGÄNGIG after ZURÜCKSETZEN.</summary>
    public ResetUndo Undo { get; }

    /// <inheritdoc />
    public IReadOnlyList<Abkuerzung> Abkuerzungen => SeilwindeAbkuerzungen.Alle;

    /// <inheritdoc />
    public string? AktuelleSeite => Seite.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsZugkraft))]
    [NotifyPropertyChangedFor(nameof(IsUmlenkungen))]
    private SeilwindeSeite _seite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSchlamm))]
    private Untergrund _untergrund;

    [ObservableProperty]
    private Lastart _last;

    // A RadioButton also writes false when another one is chosen, and that must not change the tab.
    public bool IsZugkraft
    {
        get => Seite == SeilwindeSeite.Zugkraft;
        set => Show(value, SeilwindeSeite.Zugkraft);
    }

    public bool IsUmlenkungen
    {
        get => Seite == SeilwindeSeite.Umlenkungen;
        set => Show(value, SeilwindeSeite.Umlenkungen);
    }

    public bool IsSchlamm => Klasse.IsSchlamm;

    /// <summary>The benötigte Zugkraft, "16,6 kN", or empty before the Gewicht is typed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasZugkraft))]
    [NotifyPropertyChangedFor(nameof(LeisteName))]
    private string _zugkraft = string.Empty;

    public bool HasZugkraft => Zugkraft.Length > 0;

    /// <summary>
    /// What a screen reader says for the result bar at the bottom, which keeps the Zugkraft and the
    /// mark in sight while the inputs above are changed.
    /// </summary>
    public string LeisteName => Marke.Length == 0
        ? $"Benötigte Zugkraft {Zugkraft}. Zum Ergebnis."
        : $"Benötigte Zugkraft {Zugkraft}, {Marke}. Zum Ergebnis.";

    /// <summary>The setup named, once the device is known too; <see langword="null"/> before.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUmlenkung))]
    [NotifyPropertyChangedFor(nameof(IsGelb))]
    [NotifyPropertyChangedFor(nameof(IsRot))]
    [NotifyPropertyChangedFor(nameof(IsZweiRollen))]
    [NotifyPropertyChangedFor(nameof(IsReichtNicht))]
    [NotifyPropertyChangedFor(nameof(IsDirektGezeichnet))]
    [NotifyPropertyChangedFor(nameof(IsLoseRolleGezeichnet))]
    [NotifyPropertyChangedFor(nameof(IsZweiRollenGezeichnet))]
    [NotifyPropertyChangedFor(nameof(HasZeichnung))]
    private Umlenkung? _umlenkung;

    public bool HasUmlenkung => Umlenkung is not null;

    /// <summary>One lose Rolle is needed: the Zugkraft is yellow.</summary>
    public bool IsGelb => Umlenkung == Seilwinde.Umlenkung.LoseRolle;

    /// <summary>One lose Rolle is not enough: the Zugkraft is red.</summary>
    public bool IsRot => Umlenkung is Seilwinde.Umlenkung.ZweiRollen or Seilwinde.Umlenkung.ReichtNicht;

    public bool IsZweiRollen => Umlenkung == Seilwinde.Umlenkung.ZweiRollen;

    public bool IsReichtNicht => Umlenkung == Seilwinde.Umlenkung.ReichtNicht;

    public bool IsDirektGezeichnet => Umlenkung == Seilwinde.Umlenkung.Direkt;

    public bool IsLoseRolleGezeichnet => Umlenkung == Seilwinde.Umlenkung.LoseRolle;

    public bool IsZweiRollenGezeichnet => Umlenkung == Seilwinde.Umlenkung.ZweiRollen;

    public bool HasZeichnung => Umlenkung is not null and not Seilwinde.Umlenkung.ReichtNicht;

    /// <summary>The mark beside the Zugkraft, in words: DIREKT, 1 LOSE ROLLE, REICHT NICHT.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LeisteName))]
    private string _marke = string.Empty;

    /// <summary>Why: "Direkt: 16 kN, zu wenig. Mit 1 loser Rolle: 28,8 kN an der Last."</summary>
    [ObservableProperty]
    private string _satz = string.Empty;

    /// <summary>MIT 2 ROLLEN WÜRDE ES REICHEN, while that is so.</summary>
    [ObservableProperty]
    private string _zweiRollenText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<ErgebnisZeile> _results = [];

    /// <summary>The smallest Rundschlinge for each Anschlagmittel of the result, by Anschlagart.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRundschlingen))]
    private IReadOnlyList<RundschlingenZeile> _rundschlingen = [];

    public bool HasRundschlingen => Rundschlingen.Count > 0;

    /// <summary>The hints that apply to this case only: Heben, Fahrzeug als Festpunkt.</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _hinweise = [];

    /// <summary>The force on each strand of the drawing, "9,3 kN".</summary>
    [ObservableProperty]
    private string _strangKraft = string.Empty;

    /// <summary>The force at the Last in the drawing.</summary>
    [ObservableProperty]
    private string _lastKraft = string.Empty;

    /// <summary>The force at the feste Rolle in the drawing of 2 Rollen.</summary>
    [ObservableProperty]
    private string _festeRolleKraft = string.Empty;

    /// <summary>What a screen reader says for the drawing under SO UMGELENKT.</summary>
    [ObservableProperty]
    private string _zeichnungName = string.Empty;

    /// <summary>What one Festpunkt carries when the device and the Seilende or Rolle share it.</summary>
    [ObservableProperty]
    private string _gemeinsamText = string.Empty;

    /// <summary>How the results are calculated, one step per line, with the values entered so far (#103).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _rechenweg = [];

    private Untergrundklasse Klasse => Seilwindevorgaben.Untergruende.First(u => u.Id == Untergrund);

    private NumberField[] Fields => [Gewicht, Neigung, Nennzugkraft];

    /// <summary>The next load starts here: Gewicht and Neigung go, the device in use stays.</summary>
    [RelayCommand]
    private void Reset() => Undo.Reset([Gewicht, Neigung], () =>
    {
        Gewicht.Text = string.Empty;
        Neigung.Text = string.Empty;
    });

    partial void OnSeiteChanged(SeilwindeSeite value) => _settings.Set(SeiteKey, value.ToString());

    partial void OnUntergrundChanged(Untergrund value)
    {
        _settings.Set(UntergrundKey, value.ToString());
        Mark();
        Changed();
    }

    partial void OnLastChanged(Lastart value)
    {
        _settings.Set(LastKey, value.ToString());
        Mark();
        Changed();
    }

    // A chip was tapped. One that only follows a typed value leaves the text as it was typed: "1,50"
    // stays "1,50".
    private static void Fill(NumberField field, Schnellwahl wahl)
    {
        if (field.Value != wahl.Vorgabe.Wert)
        {
            field.Text = wahl.Vorgabe.Eingabe;
        }
    }

    // A chip is selected while its field holds its value, whichever way the value got there.
    private static void Follow(NumberField field, IReadOnlyList<Schnellwahl> chips)
    {
        foreach (var chip in chips)
        {
            chip.IsSelected = field.Value == chip.Vorgabe.Wert;
        }
    }

    private static T Read<T>(IHelperSettings settings, string key, T fallback)
        where T : struct, Enum =>
        Enum.TryParse<T>(settings.Get(key), out var value) && Enum.IsDefined(value) ? value : fallback;

    private void Show(bool isChosen, SeilwindeSeite seite)
    {
        if (isChosen)
        {
            Seite = seite;
        }
    }

    private void Choose(Auswahl auswahl)
    {
        switch (auswahl.Wert)
        {
            case Untergrund untergrund:
                Untergrund = untergrund;
                break;
            case Lastart last:
                Last = last;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(auswahl));
        }
    }

    // Checks the buttons of the stored choices, so the screen opens as it was left.
    private void Mark()
    {
        foreach (var auswahl in Untergruende)
        {
            auswahl.IsSelected = Equals(auswahl.Wert, Untergrund);
        }

        foreach (var auswahl in Lasten)
        {
            auswahl.IsSelected = Equals(auswahl.Wert, Last);
        }
    }

    /// <summary>The keys of the fields measured at an Einsatz, as kept in the device-only settings.</summary>
    public static IReadOnlyList<string> DeviceOnlyKeys { get; } = [.. Messungen.Select(Key)];

    private static string Key(string name) => $"{SeilwindeModule.HelperId}.{name}";

    private NumberField Field(NumberFieldRule rule) =>
        new(Messungen.Contains(rule.Key) ? _deviceOnly : _settings, rule with { Key = Key(rule.Key) }, Changed);

    // An input changed: unlike the first calculation, a screen reader is told where that leaves it.
    private void Changed()
    {
        Undo.Touched();
        Recalculate();
        List<string> gesagt = HasZugkraft ? [$"Benötigte Zugkraft {Zugkraft}"] : [];
        if (HasUmlenkung)
        {
            // AnnounceRechner ends each part with a full stop of its own.
            gesagt.Add($"{Marke}. {Satz.TrimEnd('.')}");
            if (IsZweiRollen)
            {
                gesagt.Add(ZweiRollenText.TrimEnd('.'));
            }
        }

        _screenReader.AnnounceRechner(Fields, gesagt.Concat(Results.Select(r => $"{r.Label} {r.Value}")));
    }

    private void Recalculate()
    {
        Follow(Gewicht, Gewichte);
        Follow(Nennzugkraft, Geraete);
        var klasse = Klasse;
        var grad = Neigung.IsValid ? Neigung.Value ?? 0m : (decimal?)null;
        Rechenweg = SeilwindeRechenweg.Zeilen(Gewicht.Value, klasse, Last, grad, Nennzugkraft.Value);
        if (Gewicht.Value is not { } tonnen || grad is not { } neigung)
        {
            Clear();
            return;
        }

        if (Nennzugkraft.Value is not { } nenn)
        {
            var gewichtskraft = SeilwindeRechner.Gewichtskraft(tonnen);
            var zugkraft = SeilwindeRechner.Widerstand(gewichtskraft, klasse.Faktor(Last))
                + SeilwindeRechner.Neigung(gewichtskraft, neigung);
            Clear();
            Zugkraft = SeilwindeRechenweg.Kraft(zugkraft);
            Results =
            [
                new("Anschlagmittel an der Last", string.Empty, Zugkraft),
                Aufrichten(SeilwindeRechner.Aufrichten(gewichtskraft)),
            ];
            Rundschlingen = [Schlinge("An der Last", string.Empty, zugkraft)];
            Hinweise = neigung > Seilwindevorgaben.HebenAbGrad ? [Seilwindevorgaben.HebenHinweis] : [];
            return;
        }

        Show(SeilwindeRechner.Rechne(tonnen, klasse, Last, neigung, nenn), neigung);
    }

    private void Show(Seilwindeergebnis e, decimal neigung)
    {
        var nenn = $"{SeilwindeRechenweg.Wie(e.Nennzugkraft)} kN";
        var lose = SeilwindeRechenweg.Kraft(e.Leistungen[1]);
        var zwei = SeilwindeRechenweg.Kraft(e.Leistungen[2]);
        var fehlt = SeilwindeRechenweg.Kraft(e.Fehlt);
        var last = SeilwindeRechenweg.Kraft(e.Zugkraft);
        Zugkraft = last;
        (Marke, Satz) = e.Umlenkung switch
        {
            Seilwinde.Umlenkung.Direkt => ("DIREKT", $"Direkt: {nenn} an der Last."),
            Seilwinde.Umlenkung.LoseRolle => ("1 LOSE ROLLE", $"Direkt: {nenn}, zu wenig. Mit 1 loser Rolle: {lose} an der Last."),
            Seilwinde.Umlenkung.ZweiRollen => ("REICHT NICHT", $"Mit 1 loser Rolle höchstens {lose} an der Last. Es fehlen {fehlt}."),
            _ => ("REICHT NICHT", $"Mit 1 loser Rolle höchstens {lose} an der Last, auch mit 2 Rollen nur {zwei}. Es fehlen {fehlt}."),
        };
        ZweiRollenText = e.Umlenkung == Seilwinde.Umlenkung.ZweiRollen
            ? $"2 Rollen, 3 Stränge: höchstens {zwei} an der Last. Dafür wird eine zweite Rolle gebraucht."
            : string.Empty;

        List<ErgebnisZeile> zeilen = [];
        List<RundschlingenZeile> schlingen = [Schlinge("An der Last", string.Empty, e.Zugkraft)];
        List<string> hinweise = [];
        if (e.Seilkraft is { } s)
        {
            var seil = SeilwindeRechenweg.Kraft(s);
            var von = e.Umlenkung == Seilwinde.Umlenkung.ZweiRollen ? $"mit 2 Rollen, von {nenn}" : $"von {nenn} Nennzugkraft";
            zeilen.Add(new("Seilkraft am Gerät", von, seil));
            zeilen.Add(new("Anschlagmittel an der Last", string.Empty, last));
            if (e.Umlenkung == Seilwinde.Umlenkung.LoseRolle)
            {
                zeilen.Add(new("Anschlagmittel am Festpunkt", "Seilende", seil));
                schlingen.Add(Schlinge("Am Festpunkt", "Seilende", s));
            }
            else if (e.Festpunkt is { } feste)
            {
                zeilen.Add(new("Anschlagmittel an der festen Rolle", string.Empty, SeilwindeRechenweg.Kraft(feste)));
                schlingen.Add(Schlinge("An der festen Rolle", string.Empty, feste));
            }

            zeilen.Add(new("Anschlagmittel am Gerät", string.Empty, seil));
            schlingen.Add(Schlinge("Am Gerät", string.Empty, s));
            StrangKraft = seil;
            LastKraft = last;
            FesteRolleKraft = e.Festpunkt is { } f ? SeilwindeRechenweg.Kraft(f) : string.Empty;
            ZeichnungName = e.Umlenkung switch
            {
                Seilwinde.Umlenkung.Direkt => $"Direkt: ein Strang mit {seil} vom Gerät zur Last.",
                Seilwinde.Umlenkung.LoseRolle => $"1 lose Rolle an der Last: zwei Stränge mit je {seil}, das Seilende am Festpunkt, an der Last {last}.",
                _ => $"2 Rollen: drei Stränge mit je {seil}, die feste Rolle am Festpunkt mit {FesteRolleKraft}, das Seilende an der Last, an der Last {last}.",
            };
            GemeinsamText = e.Umlenkung switch
            {
                Seilwinde.Umlenkung.LoseRolle => $"Liegen Gerät und Seilende am selben Festpunkt, trägt er {SeilwindeRechenweg.Kraft(2m * s)}.",
                Seilwinde.Umlenkung.ZweiRollen => $"Liegen Gerät und feste Rolle am selben Festpunkt, trägt er {SeilwindeRechenweg.Kraft(3m * s)}.",
                _ => string.Empty,
            };
            if (s > Seilwindevorgaben.FahrzeugHaeltSeitlichKilonewton)
            {
                hinweise.Add(Seilwindevorgaben.FahrzeugHinweis);
            }
        }
        else
        {
            zeilen.Add(new("Anschlagmittel an der Last", string.Empty, last));
            StrangKraft = LastKraft = FesteRolleKraft = GemeinsamText = ZeichnungName = string.Empty;
        }

        zeilen.Add(Aufrichten(e.Aufrichten));
        if (neigung > Seilwindevorgaben.HebenAbGrad)
        {
            hinweise.Insert(0, Seilwindevorgaben.HebenHinweis);
        }

        Results = zeilen;
        Rundschlingen = schlingen;
        Hinweise = hinweise;
        Umlenkung = e.Umlenkung;
    }

    private static ErgebnisZeile Aufrichten(decimal kraft) =>
        new("Aufrichten aus der Seitenlage", "halbe Gewichtskraft, Faustwert", SeilwindeRechenweg.Kraft(kraft));

    private static RundschlingenZeile Schlinge(string label, string untertitel, decimal kilonewton)
    {
        var tonnen = SeilwindeRechner.Tragfaehigkeit(kilonewton);
        var felder = SeilwindeRechner.Rundschlingen(tonnen).Select(w => w.Schlinge is { } s
                ? new RundschlingenFeld(w.Art.Name, s.Farbe, s.Name.ToUpperInvariant(), $"{w.Art.Name} {s.Name}")
                : new RundschlingenFeld(w.Art.Name, null, "KEINE", $"{w.Art.Name} reicht keine Rundschlinge"))
            .ToList();
        return new(label, untertitel, $"{SeilwindeRechenweg.Kraft(kilonewton)} = {SeilwindeRechenweg.Tonnen(tonnen)}", felder);
    }

    private void Clear()
    {
        Zugkraft = Marke = Satz = ZweiRollenText = string.Empty;
        StrangKraft = LastKraft = FesteRolleKraft = GemeinsamText = ZeichnungName = string.Empty;
        Results = [];
        Rundschlingen = [];
        Hinweise = [];
        Umlenkung = null;
    }
}

/// <summary>One line of the result: what, a smaller second line or empty, and how much, formatted.</summary>
public sealed record ErgebnisZeile(string Label, string Untertitel, string Value)
{
    public bool HasUntertitel => Untertitel.Length > 0;
}

/// <summary>
/// One Anschlagmittel of the result: where, a smaller second line or empty, its force and
/// Tragfähigkeit ("16,6 kN = 1,7 t"), and the smallest Rundschlinge for each Anschlagart.
/// </summary>
public sealed record RundschlingenZeile(string Label, string Untertitel, string Wert, IReadOnlyList<RundschlingenFeld> Felder)
{
    public bool HasUntertitel => Untertitel.Length > 0;

    /// <summary>What a screen reader says for the row.</summary>
    public string Name => $"{Label}{(HasUntertitel ? $", {Untertitel}" : string.Empty)}, {Wert}: "
        + string.Join(", ", Felder.Select(f => f.Name));
}

/// <summary>
/// One Anschlagart's Rundschlinge: the Anschlagart, the colour or <see langword="null"/> when none
/// is enough, the colour's name in capitals, and what a screen reader says.
/// </summary>
public sealed record RundschlingenFeld(string Art, Rundschlingenfarbe? Farbe, string Text, string Name)
{
    public bool HasFarbe => Farbe is not null;
}
